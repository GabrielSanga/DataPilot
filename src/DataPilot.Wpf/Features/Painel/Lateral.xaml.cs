using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.Painel.Itens;

namespace DataPilot.Wpf.Features.Painel;

public partial class Lateral : UserControl
{
    private PainelViewModel _ViewModel => (PainelViewModel)DataContext;

    private bool _sincronizandoSelecao;

    public Lateral()
    {
        InitializeComponent();
        DataContextChanged += (_, e) =>
        {
            if (e.OldValue is INotifyPropertyChanged antigo) antigo.PropertyChanged -= ViewModelPropertyChanged;
            if (e.NewValue is INotifyPropertyChanged novo) novo.PropertyChanged += ViewModelPropertyChanged;
        };
    }

    public void FocarFiltro()
    {
        CampoFiltro.Focus();
        CampoFiltro.SelectAll();
    }

    private void ViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PainelViewModel.DemandaSelecionada)) SincronizarSelecaoDaLista();
    }

    private void SincronizarSelecaoDaLista()
    {
        _sincronizandoSelecao = true;
        try
        {
            // "Sessões" não está na lista: com ela selecionada, nenhum item fica marcado.
            var atual = _ViewModel.DemandaSelecionada is { EhSessoes: false } demanda ? demanda : null;
            if (!ReferenceEquals(ListaDemandas.SelectedItem, atual))
                ListaDemandas.SelectedItem = atual;
        }
        finally { _sincronizandoSelecao = false; }
    }

    private void CampoFiltro_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        e.Handled = true;
        _ViewModel.FiltroTexto = "";
    }

    // No clique e na tecla, e não só na mudança de seleção: o item já selecionado também volta para "Trabalho".
    private void ListaDemandas_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject origem && ItemsControl.ContainerFromElement(ListaDemandas, origem) is ListBoxItem)
            _ViewModel.Abas.MostrarTrabalho();
    }

    private void ListaDemandas_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Up or Key.Down or Key.Home or Key.End or Key.PageUp or Key.PageDown or Key.Enter or Key.Space)
            _ViewModel.Abas.MostrarTrabalho();
    }

    private void ListaDemandas_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_sincronizandoSelecao) return;
        if (e.AddedItems.Count > 0 && e.AddedItems[0] is DemandaItem item)
            _ViewModel.DemandaSelecionada = item;
    }

    private void MaisAcoes_Click(object sender, RoutedEventArgs e) => MaisAcoes.Abrir(sender, e);
}
