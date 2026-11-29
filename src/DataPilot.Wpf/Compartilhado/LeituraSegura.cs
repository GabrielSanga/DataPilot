using System.Text;
using Microsoft.Win32.SafeHandles;
using System.IO;

namespace DataPilot.Wpf.Compartilhado;

public static class LeituraSegura
{
    private static readonly UTF8Encoding Utf8Estrito = new(false, true);

    public enum TipoEntrada { Inexistente, Normal, Atalho }

    public static TipoEntrada Tipo(string caminho)
    {
        try
        {
            var atributos = File.GetAttributes(caminho);
            return (atributos & FileAttributes.ReparsePoint) != 0 ? TipoEntrada.Atalho : TipoEntrada.Normal;
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return TipoEntrada.Inexistente;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return TipoEntrada.Atalho; // inacessível: tratado como recusado
        }
    }

    public static string? LerTexto(string caminho, int limite, Func<SafeFileHandle, bool>? conferirAberto = null)
    {
        var buffer = new byte[limite + 1];
        int total = 0;
        using (var fs = new FileStream(caminho, new FileStreamOptions
        {
            Mode = FileMode.Open,
            Access = FileAccess.Read,
            Share = FileShare.ReadWrite | FileShare.Delete,
        }))
        {
            if (conferirAberto is not null && !conferirAberto(fs.SafeFileHandle)) return null;
            int n;
            while (total < buffer.Length && (n = fs.Read(buffer, total, buffer.Length - total)) > 0)
                total += n;
        }
        if (total > limite) return null;

        var inicio = total >= 3 && buffer[0] == 0xEF && buffer[1] == 0xBB && buffer[2] == 0xBF ? 3 : 0;
        try { return Utf8Estrito.GetString(buffer, inicio, total - inicio); }
        catch (DecoderFallbackException) { return null; }
    }

    public static IEnumerable<string> Subpastas(string pasta) => new DirectoryInfo(pasta).EnumerateDirectories().Where(d => (d.Attributes & FileAttributes.ReparsePoint) == 0).Select(d => d.Name);
}
