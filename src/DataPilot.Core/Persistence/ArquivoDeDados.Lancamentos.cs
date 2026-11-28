using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json;
using System.Text;
using DataPilot.Core.Linking;
using DataPilot.Core.Models;
using DataPilot.Core.Validation;
using static DataPilot.Core.Persistence.ArquivoDeDados.Edicao;

namespace DataPilot.Core.Persistence;

public sealed partial class ArquivoDeDados
{
    /// <summary>
    /// Registra o lançamento pendente de uma sessão nova do Codex no repositório do card. O identificador do
    /// lançamento é gerado por quem chama. Lançamentos do repositório com mais de <see cref="RegrasDemanda.ValidadeLancamento"/>
    /// são removidos na mesma gravação.
    /// </summary>
    public Resultado RegistrarLancamento(string demandaId, string pasta, Agente agente, string lancamentoId,
        string? rotulo, DateTimeOffset criadoEm)
    {
        if (!ValidadorEntrada.RepositorioValido(pasta)) return Resultado.Falha(ValidadorEntrada.MensagemRepositorio);
        if (!ValidadorEntrada.IdentificadorValido(lancamentoId)) return Resultado.Falha("Identificador de lançamento inválido.");
        if (rotulo is not null && !ValidadorEntrada.RotuloValido(rotulo)) return Resultado.Falha(ValidadorEntrada.MensagemRotulo);

        using var edicao = Editar();
        if (!edicao.Ok) return Resultado.Falha(edicao.Erro);

        var demanda = edicao.Demanda(demandaId);
        if (demanda is null) return Resultado.Falha($"O trabalho {demandaId} não existe.");
        var repo = Repositorio(demanda, pasta);
        if (repo is null) return Resultado.Falha($"O repositório {pasta} não está vinculado a este trabalho.");
        if (edicao.LancamentosComId(lancamentoId).Any()) return Resultado.Falha("Este lançamento já está registrado.");

        var lista = repo["lancamentos"] as JsonArray;
        if (lista is null) repo["lancamentos"] = lista = new JsonArray();
        for (var i = lista.Count - 1; i >= 0; i--)
        {
            // Registros desconsiderados (do antigo modo Windows) ficam no arquivo, mesmo vencidos.
            if (lista[i] is JsonObject l && DoContainer(l) && LancamentoVencido(l, criadoEm)) lista.RemoveAt(i);
        }

        var novo = new JsonObject
        {
            ["id"] = lancamentoId,
            ["agente"] = Agentes.NoArquivo(agente),
            ["execucao"] = ExecucaoContainer,
        };
        if (rotulo is not null) novo["rotulo"] = rotulo;
        novo["criadoEm"] = criadoEm.ToString("o", CultureInfo.InvariantCulture);
        lista.Add(novo);
        return edicao.Gravar();
    }

    /// <summary>
    /// Troca a data de um lançamento pendente, quando o usuário abre o agente de novo pela linha dele: a validade
    /// recomeça e só uma sessão criada depois disso corresponde a ele. Se o lançamento não existir mais, nada é gravado.
    /// </summary>
    public Resultado RenovarLancamento(string lancamentoId, DateTimeOffset criadoEm)
    {
        using var edicao = Editar();
        if (!edicao.Ok) return Resultado.Falha(edicao.Erro);

        var lancamento = edicao.LancamentosComId(lancamentoId).FirstOrDefault();
        if (lancamento is null) return Resultado.Falha("O lançamento não existe mais.");
        lancamento["criadoEm"] = criadoEm.ToString("o", CultureInfo.InvariantCulture);
        return edicao.Gravar();
    }

    /// <summary>Desfaz o registro do lançamento quando o terminal não abre.</summary>
    public Resultado DesfazerLancamento(string lancamentoId)
    {
        using var edicao = Editar();
        if (!edicao.Ok) return Resultado.Falha(edicao.Erro);

        return edicao.RetirarLancamento(lancamentoId) ? edicao.Gravar() : Resultado.Falha("Lançamento não registrado.");
    }

    /// <summary>
    /// Aplica, numa única gravação, o vínculo de uma sessão a um lançamento pendente: confere que o lançamento ainda
    /// existe (com o mesmo agente) e que o identificador não está registrado, registra a sessão com o rótulo do
    /// lançamento e <c>vinculadaEm</c>, e remove o lançamento. Demanda arquivada não recebe vínculo.
    /// </summary>
    public Resultado VincularPorLancamento(PedidoVinculo pedido, string demandaId, string pasta,
        string lancamentoId, DateTimeOffset vinculadaEm)
    {
        if (!ValidadorEntrada.RepositorioValido(pasta)) return Resultado.Falha(ValidadorEntrada.MensagemRepositorio);
        if (!ValidadorEntrada.IdentificadorValido(pedido.SessionId)) return Resultado.Falha("Identificador de sessão inválido.");

        using var edicao = Editar();
        if (!edicao.Ok) return Resultado.Falha(edicao.Erro);

        var demanda = edicao.Demanda(demandaId);
        if (demanda is null) return Resultado.Falha($"O trabalho {demandaId} não existe.");
        if (EstaArquivada(demanda))
            return Resultado.Falha($"O trabalho {demandaId} está arquivado.");
        var repo = Repositorio(demanda, pasta);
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

    private static bool LancamentoVencido(JsonObject lancamento, DateTimeOffset agora)
        => DateTimeOffset.TryParse(Texto(lancamento, "criadoEm"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var criado)
           && agora - criado > RegrasDemanda.ValidadeLancamento;
}
