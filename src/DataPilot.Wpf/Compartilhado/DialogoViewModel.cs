using CommunityToolkit.Mvvm.ComponentModel;

namespace DataPilot.Wpf.Compartilhado;

public abstract partial class DialogoViewModel : ObservableValidator
{
    [ObservableProperty] private string _erroGeral = "";

    public event Action? Concluido;

    protected void Concluir() => Concluido?.Invoke();
}
