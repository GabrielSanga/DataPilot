using System.Globalization;
using System.Text;
using DataPilot.Core;

namespace DataPilot.Wpf.Features.Painel.Visao;

using Demanda = Core.Demanda;

public static class FiltroDemandas
{
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrEmpty(texto)) return "";
        var sb = new StringBuilder(texto.Length);
        foreach (var c in texto.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(char.ToLowerInvariant(c));
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    public static bool Casa(Demanda demanda, string? filtro)
    {
        var f = Normalizar(filtro?.Trim());
        if (f.Length == 0) return true;
        return Contem(demanda.Titulo, f) || demanda.Repositorios.Any(r => Contem(r.Pasta, f) || Contem(r.OpenspecChange, f));
    }

    internal static bool Contem(string? texto, string filtroNormalizado) => Normalizar(texto).Contains(filtroNormalizado, StringComparison.Ordinal);
}
