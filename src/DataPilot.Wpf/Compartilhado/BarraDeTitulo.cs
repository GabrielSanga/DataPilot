using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace DataPilot.Wpf.Compartilhado;

public static class BarraDeTitulo
{
    private const int ModoEscuro = 20;

    // Antes de a janela aparecer, para a barra não piscar clara. O retorno é ignorado: sem suporte, ela só continua clara.
    public static void Escurecer(Window janela) => janela.SourceInitialized += (_, _) =>
    {
        if (SystemParameters.HighContrast) return;
        var ligado = 1;
        _ = DwmSetWindowAttribute(new WindowInteropHelper(janela).Handle, ModoEscuro, ref ligado, sizeof(int));
    };

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr janela, int atributo, ref int valor, int tamanho);
}