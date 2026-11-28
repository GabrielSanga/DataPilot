using DataPilot.Core.Models;
using DataPilot.Core.Persistence;

namespace DataPilot.Core.Linking;

/// <summary>
/// Um vínculo a aplicar: o pedido (só agente e identificador, vindos do arquivo de status) e o lançamento pendente
/// que o autoriza. Demanda, repositório e rótulo vêm do lançamento, que está no arquivo de dados.
/// </summary>
public sealed record VinculoPorLancamento(PedidoVinculo Pedido, string DemandaId, string Pasta, LancamentoPendente Lancamento);

/// <summary>
/// Correspondência entre sessões não registradas e lançamentos pendentes, como função pura. Compara o agente, o
/// último segmento da pasta de trabalho e a data de criação do arquivo de status com o lançamento; nunca acessa
/// a pasta indicada nem grava nada.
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
                if (dados.VincularPorLancamento(v.Pedido, v.DemandaId, v.Pasta, v.Lancamento.Id, relogio.GetUtcNow()).Ok)
                    gravados++;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // Ignorada: a próxima leitura tenta de novo.
            }
        }
        return gravados;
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
