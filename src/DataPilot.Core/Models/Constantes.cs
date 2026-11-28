namespace DataPilot.Core.Models;

public static class Constantes
{
    public const string PastaStatusPadrao = @"C:\ProgramData\Painel\sessoes";
    public const string RaizFontesPadrao = @"C:\Fontes";
    public const string PastaOpenspec = @"C:\openspec\ERP";
    public const string ContainerPadrao = "datapilot-agente";
    public static readonly TimeSpan InatividadeAtiva = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan InatividadeEspera = TimeSpan.FromHours(8);
    public static readonly TimeSpan IdadeSessaoAntiga = TimeSpan.FromDays(3);
    public const int MaximoTexto = 260;
}
