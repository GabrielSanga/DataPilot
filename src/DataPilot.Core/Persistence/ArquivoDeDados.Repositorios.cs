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
    /// <summary>Vincula o repositório à demanda; <paramref name="openspecChange"/> é a change escolhida (ou nenhuma).</summary>
    public Resultado VincularRepositorio(string demandaId, string pasta, string? openspecChange = null)
    {
        if (!ValidadorEntrada.RepositorioValido(pasta))
            return Resultado.Falha(ValidadorEntrada.MensagemRepositorio);
        if (!string.IsNullOrEmpty(openspecChange) && !ValidadorEntrada.OpenspecChangeValido(openspecChange))
            return Resultado.Falha(ValidadorEntrada.MensagemChange);

        using var edicao = Editar();
        if (!edicao.Ok) return Resultado.Falha(edicao.Erro);

        var demanda = edicao.DemandaOuImplicita(demandaId);
        if (demanda is null) return Resultado.Falha($"O trabalho {demandaId} não existe.");
        if (Repositorio(demanda, pasta) is not null)
            return Resultado.Falha($"O repositório {pasta} já está vinculado a este trabalho.");

        var novo = NovoRepositorio(demanda, pasta);
        if (!string.IsNullOrEmpty(openspecChange)) novo["openspecChange"] = openspecChange;
        return edicao.Gravar();
    }

    /// <summary>
    /// Grava a change do repositório (ou a remove, com <c>null</c>). Só o repositório é gravado: o campo antigo da
    /// demanda é preservado, mas o repositório passa a ter a própria change (vazia, quando "Nenhuma").
    /// </summary>
    public Resultado DefinirChange(string demandaId, string pasta, string? openspecChange)
    {
        if (!string.IsNullOrEmpty(openspecChange) && !ValidadorEntrada.OpenspecChangeValido(openspecChange))
            return Resultado.Falha(ValidadorEntrada.MensagemChange);

        using var edicao = Editar();
        if (!edicao.Ok) return Resultado.Falha(edicao.Erro);

        var demanda = edicao.Demanda(demandaId);
        if (demanda is null) return Resultado.Falha($"O trabalho {demandaId} não existe.");
        var repo = Repositorio(demanda, pasta);
        if (repo is null) return Resultado.Falha($"O repositório {pasta} não está vinculado a este trabalho.");

        if (string.IsNullOrEmpty(openspecChange))
        {
            repo.Remove("openspecChange");
            // "Nenhuma" precisa vencer a change herdada da demanda: o texto vazio no repositório vale como "nenhuma".
            if (demanda["openspecChange"] is not null) repo["openspecChange"] = "";
        }
        else repo["openspecChange"] = openspecChange;
        return edicao.Gravar();
    }

    /// <summary>Remove o repositório e as sessões registradas nele, só nessa demanda. A confirmação é de quem chama.</summary>
    public Resultado RemoverRepositorio(string demandaId, string pasta)
    {
        using var edicao = Editar();
        if (!edicao.Ok) return Resultado.Falha(edicao.Erro);

        var demanda = edicao.Demanda(demandaId);
        if (demanda is null) return Resultado.Falha($"O trabalho {demandaId} não existe.");

        var removido = false;
        while (Repositorio(demanda, pasta) is { } repo)
            removido = demanda["repositorios"]!.AsArray().Remove(repo);
        return removido ? edicao.Gravar()
            : Resultado.Falha($"O repositório {pasta} não está vinculado a este trabalho.");
    }
}
