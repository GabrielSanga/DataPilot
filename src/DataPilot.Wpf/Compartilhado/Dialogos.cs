using System.IO;
using System.Windows;

namespace DataPilot.Wpf.Compartilhado;

public static class Dialogos
{
    private static Window? Dono => Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive) ?? Application.Current?.MainWindow;

    public static bool Mostrar(Window janela)
    {
        janela.Owner = Dono;
        BarraDeTitulo.Escurecer(janela);
        return janela.ShowDialog() == true;
    }

    public static bool Confirmar(string titulo, string mensagem, string acao) => Mostrar(new ConfirmacaoWindow(titulo, mensagem, acao));

    public static string? EscolherPasta(string raiz, Window? dono = null)
    {
        dono ??= Dono;
        var dialogo = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "Escolha a pasta do repositório",
            Multiselect = false,
        };
        if (Directory.Exists(raiz)) dialogo.InitialDirectory = raiz;
        return (dono is null ? dialogo.ShowDialog() : dialogo.ShowDialog(dono)) == true ? dialogo.FolderName : null;
    }
}
