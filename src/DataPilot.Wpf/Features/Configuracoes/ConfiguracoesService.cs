using System.Text.Json.Nodes;
using DataPilot.Core.Models;
using DataPilot.Core.Validation;
using DataPilot.Wpf.Compartilhado;

namespace DataPilot.Wpf.Features.Configuracoes;

// O alias fica dentro do namespace: fora dele, o nome curto apontaria para o namespace desta pasta.
using Configuracoes = Core.Models.Configuracoes;

public sealed class ConfiguracoesService(ArquivoDeDados arquivo)
{
    /// <summary>Grava a seção <c>configuracoes</c> só com o container, preservando o resto do arquivo.</summary>
    public Resultado Salvar(Configuracoes configuracoes)
    {
        if (!ValidadorEntrada.ContainerValido(configuracoes.Container))
            return Resultado.Falha(ValidadorEntrada.MensagemContainer);

        using var edicao = arquivo.Editar();
        if (!edicao.Ok) return Resultado.Falha(edicao.Erro);

        edicao.Raiz["configuracoes"] = new JsonObject { ["container"] = configuracoes.Container };
        return edicao.Gravar();
    }
}
