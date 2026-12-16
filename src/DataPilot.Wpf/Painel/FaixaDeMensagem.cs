using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DataPilot.Wpf.Painel;

/// <summary>O erro à mostra no topo da área.</summary>
public sealed partial class FaixaDeMensagem : ObservableObject
{
    [ObservableProperty] private string _mensagem = "";
    [ObservableProperty] private bool _temMensagem;

    public void MostrarErro(string mensagem)
    {
        Mensagem = mensagem;
        TemMensagem = true;
    }

    [RelayCommand]
    private void Fechar()
    {
        TemMensagem = false;
        Mensagem = "";
    }
}
