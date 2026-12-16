using System.Text;

namespace DataPilot.Core;

public static class TextoExibicao
{
    private const int MaximoTexto = 260;

    public static string Limpar(string? texto)
    {
        if (string.IsNullOrEmpty(texto)) return "";
        var sb = new StringBuilder(Math.Min(texto.Length, MaximoTexto + 1));
        foreach (var rune in texto.EnumerateRunes())
        {
            if (Rune.IsControl(rune) || IsFormatoOuSeparador(rune)) continue;
            sb.Append(rune.ToString());
        }
        var limpo = sb.ToString();
        if (limpo.Length <= MaximoTexto) return limpo;
        var corte = MaximoTexto;
        if (char.IsHighSurrogate(limpo[corte - 1])) corte--;
        return limpo[..corte] + "…";
    }

    private static bool IsFormatoOuSeparador(Rune r)
    {
        var cat = Rune.GetUnicodeCategory(r);
        return cat is System.Globalization.UnicodeCategory.Format or System.Globalization.UnicodeCategory.LineSeparator or System.Globalization.UnicodeCategory.ParagraphSeparator;
    }

    public static string NomePasta(string? cwd)
    {
        var limpo = Limpar(cwd);
        var aparado = limpo.TrimEnd('\\', '/');
        if (aparado.Length == 0) return limpo;
        var i = aparado.LastIndexOfAny(['\\', '/']);
        return i < 0 ? aparado : aparado[(i + 1)..];
    }

    public static string Quantidade(int n, string singular, string plural, string nenhum) => n switch { 0 => $"{nenhum} {singular}", 1 => $"1 {singular}", _ => $"{n} {plural}" };
}
