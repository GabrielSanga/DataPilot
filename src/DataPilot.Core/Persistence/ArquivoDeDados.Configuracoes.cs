using System.Text.Json.Nodes;
using DataPilot.Core.Models;
using DataPilot.Core.Validation;
using static DataPilot.Core.Persistence.ArquivoDeDados.Edicao;

namespace DataPilot.Core.Persistence;

public sealed partial class ArquivoDeDados
{
    /// <summary>Grava a seção <c>configuracoes</c> só com o container, preservando o resto do arquivo.</summary>
    public Resultado SalvarConfiguracoes(Configuracoes configuracoes)
    {
        if (!ValidadorEntrada.ContainerValido(configuracoes.Container))
            return Resultado.Falha(ValidadorEntrada.MensagemContainer);

        using var edicao = Editar();
        if (!edicao.Ok) return Resultado.Falha(edicao.Erro);

        edicao.Raiz["configuracoes"] = new JsonObject { ["container"] = configuracoes.Container };
        return edicao.Gravar();
    }

    /// <summary>Container ausente ou inválido vale o padrão.</summary>
    private static Configuracoes ExtrairConfiguracoes(JsonObject raiz)
    {
        var container = raiz["configuracoes"] is JsonObject c ? Texto(c, "container") : null;
        return ValidadorEntrada.ContainerValido(container) ? new Configuracoes(container!) : Configuracoes.Padrao;
    }
}
