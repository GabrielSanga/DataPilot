using System.Windows;

namespace DataPilot.Wpf.Features.Repositorio;

public partial class VincularRepositorioWindow : Window
{
    public VincularRepositorioWindow(VincularRepositorioViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.Concluido += () => DialogResult = true;
        viewModel.PastaEscolhida += Focar;
        Loaded += (_, _) =>
        {
            if (!viewModel.PodeEscolher) Focar();
            // A escolha de pasta do Windows abre junto; cancelá-la fecha o diálogo sem vincular nada.
            else if (!viewModel.EscolherPasta(this)) DialogResult = false;
        };

        // Pasta recusada: o foco fica em "Escolher pasta…"; aceita: vai para a lista de changes.
        void Focar() => ((UIElement)(viewModel.ErroPasta.Length > 0 ? BotaoEscolher : ListaChanges)).Focus();
    }
}
