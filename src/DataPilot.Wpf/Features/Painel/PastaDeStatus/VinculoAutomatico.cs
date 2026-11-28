using System.IO;
using System.Text.Json.Nodes;
using DataPilot.Core.Linking;
using DataPilot.Core.Models;
using DataPilot.Core.Validation;
using DataPilot.Wpf.Features.Painel.Visao;
using DataPilot.Wpf.Compartilhado;
using static DataPilot.Wpf.Compartilhado.ArquivoDeDados.Edicao;

namespace DataPilot.Wpf.Features.Painel.PastaDeStatus;

using Demanda = Core.Models.Demanda;

/// <summary>
/// Um vínculo a aplicar: o pedido (só agente e identificador, vindos do arquivo de status) e o lançamento pendente
/// que o autoriza. Demanda, repositório e rótulo vêm do lançamento, que está no arquivo de dados.
/// </summary>
public sealed record VinculoPorLancamento(PedidoVinculo Pedido, string DemandaId, string Pasta, LancamentoPendente Lancamento);

/// <summary>
/// Correspondência entre sessões não registradas e lançamentos pendentes, como função pura. Compara o agente, o
/// último segmento da pasta de trabalho e a data de criação do arquivo de status com o lançamento; nunca acessa
/// a pasta indicada; só <see cref="VincularPorLancamento"/> grava, no arquivo de dados.
/// </summary>
public static class VinculoAutomatico
{
    /// <summary>
    /// Calcula e aplica os vínculos de um retrato da pasta de status. Cada vínculo é uma gravação própria, conferida
    /// dentro dela: se outra instância do painel já o aplicou, a gravação é recusada. Falhas são ignoradas, e a sessão
    /// continua em "Sessões" até a leitura seguinte. Devolve quantos vínculos foram gravados.
    /// </summary>
    public static int Aplicar(ArquivoDeDados dados, EstadoDados estado, IReadOnlyList<Sessao> sessoes, TimeProvider relogio)
    {
        if (!estado.Disponivel) return 0;
        var gravados = 0;
        foreach (var v in Calcular(estado.Demandas, sessoes, relogio.GetUtcNow(), estado.Excluidas))
        {
            try
            {
                if (VincularPorLancamento(dados, v.Pedido, v.DemandaId, v.Pasta, v.Lancamento.Id, relogio.GetUtcNow()).Ok)
                    gravados++;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // Ignorada: a próxima leitura tenta de novo.
            }
        }
        return gravados;
    }

    /// <summary>
    /// Aplica, numa única gravação, o vínculo de uma sessão a um lançamento pendente: confere que o lançamento ainda
    /// existe (com o mesmo agente) e que o identificador não está registrado, registra a sessão com o rótulo do
    /// lançamento e <c>vinculadaEm</c>, e remove o lançamento. Demanda arquivada não recebe vínculo.
    /// </summary>
    public static Resultado VincularPorLancamento(ArquivoDeDados arquivo, PedidoVinculo pedido, string demandaId,
        string pasta, string lancamentoId, DateTimeOffset vinculadaEm)
    {
        if (!ValidadorEntrada.RepositorioValido(pasta)) return Resultado.Falha(ValidadorEntrada.MensagemRepositorio);
        if (!ValidadorEntrada.IdentificadorValido(pedido.SessionId)) return Resultado.Falha("Identificador de sessão inválido.");

        using var edicao = arquivo.Editar();
        if (!edicao.Ok) return Resultado.Falha(edicao.Erro);

        var demanda = edicao.Demanda(demandaId);
        if (demanda is null) return Resultado.Falha($"O trabalho {demandaId} não existe.");
        if (EstaArquivada(demanda))
            return Resultado.Falha($"O trabalho {demandaId} está arquivado.");
        var repo = ArquivoDeDados.Edicao.Repositorio(demanda, pasta);
        if (repo is null) return Resultado.Falha($"O repositório {pasta} não está vinculado a este trabalho.");

        if (repo["lancamentos"] is not JsonArray lista
            || lista.OfType<JsonObject>().FirstOrDefault(l => LancamentoIgual(l, lancamentoId)) is not { } lancamento)
            return Resultado.Falha("O lançamento não existe mais.");
        if (Texto(lancamento, "agente") != Agentes.NoArquivo(pedido.Agente))
            return Resultado.Falha("O agente da sessão não é o do lançamento.");
        if (edicao.SessoesComId(pedido.SessionId).Any())
            return Resultado.Falha("Esta sessão já está registrada.");

        if (!DoContainer(lancamento))
            return Resultado.Falha("Ambiente de execução do lançamento inválido.");

        var rotulo = Texto(lancamento, "rotulo");
        if (!ValidadorEntrada.RotuloValido(rotulo)) rotulo = null;

        AdicionarSessao(repo, pedido.Agente, pedido.SessionId, rotulo, vinculadaEm, vinculadaEm);
        lista.Remove(lancamento);
        return edicao.Gravar();
    }

    public static IReadOnlyList<VinculoPorLancamento> Calcular(
        IReadOnlyList<Demanda> demandas, IReadOnlyList<Sessao> sessoes, DateTimeOffset agora,
        IReadOnlyList<SessaoExcluida>? excluidas = null)
    {
        var registradas = demandas.SelectMany(d => d.Repositorios).SelectMany(r => r.Sessoes)
            .Select(s => ChaveSessao.De(s.Agente, s.SessionId)).ToHashSet();

        // Lançamentos de demandas arquivadas ou vencidos não vinculam.
        var disponiveis = demandas
            .SelectMany(d => d.Repositorios.SelectMany(r => r.Lancamentos.Where(l => RegrasDemanda.LancamentoValido(d, l, agora)).Select(l => (Demanda: d.Id, r.Pasta, Lancamento: l))))
            .ToList();
        if (disponiveis.Count == 0) return [];

        var excluidasSet = new HashSet<(Agente, string)>(
            (excluidas ?? []).Select(e => ChaveSessao.De(e.Agente, e.SessionId)));

        var candidatas = sessoes
            .Where(s => s.ArquivoCriadoEm is not null && !registradas.Contains(ChaveSessao.De(s.Agente, s.SessionId)))
            .Where(s => !excluidasSet.Contains(ChaveSessao.De(s.Agente, s.SessionId)))
            .OrderBy(s => s.ArquivoCriadoEm)
            .ThenBy(s => s.SessionId, StringComparer.Ordinal);

        var resultado = new List<VinculoPorLancamento>();
        foreach (var sessao in candidatas)
        {
            var pedido = PedidoVinculo.Criar(sessao);
            if (!pedido.Ok) continue;

            var escolhido = disponiveis
                .Where(x => x.Lancamento.Agente == sessao.Agente
                    && RegrasVinculo.PastaCoincide(sessao.Cwd, x.Pasta)
                    && x.Lancamento.CriadoEm <= sessao.ArquivoCriadoEm)
                .OrderByDescending(x => x.Lancamento.CriadoEm)
                .ThenBy(x => x.Lancamento.Id, StringComparer.Ordinal)
                .Select(x => ((string Demanda, string Pasta, LancamentoPendente Lancamento)?)x)
                .FirstOrDefault();
            if (escolhido is null) continue;

            var (demanda, pasta, lancamento) = escolhido.Value;
            disponiveis.RemoveAll(x => x.Lancamento.Id == lancamento.Id);
            resultado.Add(new VinculoPorLancamento(pedido.Valor, demanda, pasta, lancamento));
        }
        return resultado;
    }
}
