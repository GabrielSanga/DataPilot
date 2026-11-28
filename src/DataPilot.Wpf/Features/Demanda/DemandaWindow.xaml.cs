using System.Windows;

namespace DataPilot.Wpf.Features.Demanda;

public partial class DemandaWindow : Window
{
    public DemandaWindow(DemandaViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.Concluido += () => DialogResult = true;
        Loaded += (_, _) => FocarTitulo();
        // Depois de uma recusa, o foco volta ao campo com o texto selecionado. O Click vem antes do command.
        Principal.Click += (_, _) => Dispatcher.BeginInvoke(() =>
        {
            if (viewModel.HasErrors || viewModel.ErroGeral.Length > 0) FocarTitulo();
        });
    }

    private void FocarTitulo()
    {
        CampoTitulo.Focus();
        CampoTitulo.SelectAll();
    }
}
