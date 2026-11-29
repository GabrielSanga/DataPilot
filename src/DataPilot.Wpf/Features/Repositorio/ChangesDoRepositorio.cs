using System.IO;
using DataPilot.Core;
using DataPilot.Wpf.Compartilhado;

namespace DataPilot.Wpf.Features.Repositorio;

public static class ChangesDoRepositorio
{
    public const int Maximo = 200;

    public static IReadOnlyList<string> Listar(string raiz, string pasta)
    {
        if (!ValidadorEntrada.RepositorioValido(pasta)) return [];
        var repo = Path.Combine(raiz, pasta);
        var changes = Path.Combine(repo, "openspec", "changes");
        foreach (var caminho in new[] { repo, Path.Combine(repo, "openspec"), changes })
            if (LeituraSegura.Tipo(caminho) != LeituraSegura.TipoEntrada.Normal) return [];

        try
        {
            return LeituraSegura.Subpastas(changes).Where(n => !string.Equals(n, "archive", StringComparison.OrdinalIgnoreCase) && ValidadorEntrada.OpenspecChangeValido(n)).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ThenBy(n => n, StringComparer.Ordinal).Take(Maximo).ToList();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}
