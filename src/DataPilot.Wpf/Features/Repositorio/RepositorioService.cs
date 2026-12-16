using DataPilot.Core;
using DataPilot.Wpf.Compartilhado;

namespace DataPilot.Wpf.Features.Repositorio;

public sealed class RepositorioService(ArquivoDeDados arquivo)
{
    public Resultado Vincular(string demandaId, string pasta)
    {
        if (!ValidadorEntrada.RepositorioValido(pasta))
            return Resultado.Falha(ValidadorEntrada.MensagemRepositorio);

        using var edicao = arquivo.Editar();
        if (!edicao.Ok) return Resultado.Falha(edicao.Erro);

        var demanda = edicao.DemandaOuImplicita(demandaId);
        if (demanda is null) return Resultado.Falha($"O trabalho {demandaId} não existe.");
        // Qualificado porque, aqui, "Repositorio" sozinho é o namespace desta pasta.
        if (ArquivoDeDados.Edicao.Repositorio(demanda, pasta) is not null)
            return Resultado.Falha($"O repositório {pasta} já está vinculado a este trabalho.");

        ArquivoDeDados.Edicao.NovoRepositorio(demanda, pasta);
        return edicao.Gravar();
    }

    public Resultado Remover(string demandaId, string pasta)
    {
        using var edicao = arquivo.Editar();
        if (!edicao.Ok) return Resultado.Falha(edicao.Erro);

        var demanda = edicao.Demanda(demandaId);
        if (demanda is null) return Resultado.Falha($"O trabalho {demandaId} não existe.");

        var removido = false;
        while (ArquivoDeDados.Edicao.Repositorio(demanda, pasta) is { } repo)
            removido = demanda["repositorios"]!.AsArray().Remove(repo);
        return removido ? edicao.Gravar() : Resultado.Falha($"O repositório {pasta} não está vinculado a este trabalho.");
    }
}
