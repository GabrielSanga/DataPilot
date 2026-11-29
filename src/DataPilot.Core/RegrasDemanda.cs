namespace DataPilot.Core;

public static class RegrasDemanda
{
    public const string IdDemandaImplicita = "sem-demanda";
    public const string TituloDemandaImplicita = "Sem demanda";

    public static readonly TimeSpan ValidadeLancamento = TimeSpan.FromHours(24);

    public static bool LancamentoValido(Demanda d, LancamentoPendente l, DateTimeOffset agora) => !d.Arquivada && agora - l.CriadoEm <= ValidadeLancamento;

    public static bool EhImplicita(string id) => string.Equals(id, IdDemandaImplicita, StringComparison.OrdinalIgnoreCase);

    public static bool PodeEditar(Demanda d) => !EhImplicita(d.Id);
    public static bool PodeArquivar(Demanda d) => !EhImplicita(d.Id) && !d.Arquivada;
    public static bool PodeDesarquivar(Demanda d) => d.Arquivada;
    public static bool PodeDeletar(Demanda d) => !EhImplicita(d.Id);
    public static bool PodeVincularRepositorio(Demanda d) => !d.Arquivada;
    public static bool PodeAbrirNovaSessao(Demanda d) => !d.Arquivada && d.Repositorios.Count > 0;
}
