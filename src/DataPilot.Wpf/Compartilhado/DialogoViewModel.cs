using CommunityToolkit.Mvvm.ComponentModel;

namespace DataPilot.Wpf.Compartilhado;

/// <summary>
/// Base dos view models de diálogo: o erro de cada campo vem da validação dele; <see cref="ErroGeral"/> recebe a
/// recusa de quem grava e o erro inesperado.
/// </summary>
public abstract partial class DialogoViewModel : ObservableValidator
{
    [ObservableProperty] private string _erroGeral = "";

    /// <summary>A ação do diálogo deu certo: a janela fecha.</summary>
    public event Action? Concluido;

    protected void Concluir() => Concluido?.Invoke();
}
