using System.IO;
using System.Windows;
using DataPilot.Core.Models;
using DataPilot.Wpf.Views;

namespace DataPilot.Wpf.Compartilhado;

/// <summary>Perguntas e diálogos ao usuário. A dona de cada janela é a janela ativa.</summary>
public static class Dialogos
{
    /// <summary>A janela ativa (um diálogo aberto, se houver) ou a janela principal.</summary>
    private static Window? Dono => Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive) ?? Application.Current?.MainWindow;

    /// <summary>Mostra o diálogo e devolve true quando ele conclui a ação (false quando é cancelado).</summary>
    public static bool Mostrar(Window janela)
    {
        janela.Owner = Dono;
        return janela.ShowDialog() == true;
    }

    /// <summary>
    /// Confirmação do próprio painel: <paramref name="titulo"/> diz o que vai acontecer, <paramref name="mensagem"/>
    /// explica e o botão de confirmação leva o nome da ação. "Cancelar" é o botão padrão, então Enter não confirma.
    /// </summary>
    public static bool Confirmar(string titulo, string mensagem, string acao) => Mostrar(new ConfirmacaoWindow(titulo, mensagem, acao));

    /// <summary>
    /// A escolha de pasta do próprio Windows (diálogo do .NET), sempre começando na raiz dos fontes. Nulo quando o
    /// usuário cancela.
    /// </summary>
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

    /// <summary>Escolha do repositório entre as pastas diretas da raiz, pré-selecionando <paramref name="sugerida"/>. Nulo quando cancela.</summary>
    public static string? EscolherRepositorio(IReadOnlyList<string> pastas, string? sugerida)
    {
        var janela = new EscolherRepositorioWindow(pastas, sugerida);
        return Mostrar(janela) ? janela.Escolhido : null;
    }
}

public sealed record EscolhaVinculo(string DemandaId, string Repositorio, string? Rotulo);

public sealed record NovaSessaoEscolha(Agente Agente, string? Rotulo);

/// <summary>Trabalho oferecido no diálogo de vínculo, com os repositórios dele e o que coincide com a pasta da sessão (se houver).</summary>
public sealed record OpcaoDemandaVinculo(string Id, string Texto, IReadOnlyList<string> Repositorios, string? RepositorioSugerido);
