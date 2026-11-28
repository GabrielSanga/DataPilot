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
    /// <summary>Cancela o lançamento pendente.</summary>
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
}
