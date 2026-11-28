using CommunityToolkit.Mvvm.Input;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.Configuracoes;

// Parte do PainelViewModel: o namespace é o do painel, mesmo o arquivo ficando na pasta da funcionalidade.
namespace DataPilot.Wpf.Features.Painel;

public sealed partial class PainelViewModel
{
    private ConfiguracoesService ServicoDeConfiguracoes => new(_dados);

    [RelayCommand]
    private void AbrirConfiguracoes()
        => Dialogos.Mostrar(new ConfiguracoesWindow(
            new ConfiguracoesViewModel(ServicoDeConfiguracoes, _pastaStatus, _dados.Caminho, _dados.Carregar())));
}
