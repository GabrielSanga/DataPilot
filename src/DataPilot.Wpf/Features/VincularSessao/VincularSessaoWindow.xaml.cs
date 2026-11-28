using System.Windows;

namespace DataPilot.Wpf.Features.VincularSessao;

public partial class VincularSessaoWindow : Window
{
    public VincularSessaoWindow(VincularSessaoViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.Concluido += () => DialogResult = true;
        Loaded += (_, _) => CampoDemanda.Focus();
    }
}
