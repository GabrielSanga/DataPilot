namespace DataPilot.Core;

public static class LocaisContainer
{
    private static readonly (string Windows, string Container)[] Locais = [
        (Constantes.RaizFontesPadrao, "/workspace"),
        (Constantes.PastaOpenspec, "/openspec/ERP"),
    ];

    public const string MensagemFora = "O container só enxerga " + Constantes.RaizFontesPadrao + " e " + Constantes.PastaOpenspec + ". Use um repositório num desses locais.";

    public static string? Traduzir(string caminho)
    {
        foreach (var (windows, container) in Locais)
        {
            if (string.Equals(caminho, windows, StringComparison.OrdinalIgnoreCase)) return container;
            if (caminho.StartsWith(windows + @"\", StringComparison.OrdinalIgnoreCase))
                return container + caminho[windows.Length..].Replace('\\', '/');
        }
        return null;
    }
}
