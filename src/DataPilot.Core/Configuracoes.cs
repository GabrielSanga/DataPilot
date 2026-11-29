namespace DataPilot.Core;

public sealed record Configuracoes(string Container)
{
    public static Configuracoes Padrao { get; } = new(Constantes.ContainerPadrao);
}
