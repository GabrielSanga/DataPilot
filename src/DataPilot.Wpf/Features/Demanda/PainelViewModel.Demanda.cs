using CommunityToolkit.Mvvm.Input;
using DataPilot.Core.Models;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.Demanda;
using DataPilot.Wpf.Features.Painel.Itens;

// Parte do PainelViewModel: o namespace é o do painel, mesmo o arquivo ficando na pasta da funcionalidade.
namespace DataPilot.Wpf.Features.Painel;

public sealed partial class PainelViewModel
{
    private DemandaService ServicoDeDemanda => new(_dados);

    [RelayCommand]
    private void NovaDemanda()
    {
        if (!DadosDisponiveis) return;
        var viewModel = new DemandaViewModel(ServicoDeDemanda, _relogio);
        if (!Dialogos.Mostrar(new DemandaWindow(viewModel))) return;
        Recarregar();
        SelecionarPorChave(Chave(viewModel.IdCriado!));
    }

    internal void EditarDemanda(DemandaItem item)
    {
        if (!DadosDisponiveis || item.Demanda is not { } demanda || !RegrasDemanda.PodeEditar(demanda)) return;
        if (Dialogos.Mostrar(new DemandaWindow(new DemandaViewModel(ServicoDeDemanda, _relogio, demanda))))
            Recarregar();
    }

    internal void ArquivarDemanda(DemandaItem item)
    {
        if (!DadosDisponiveis || item.Demanda is not { } demanda) return;
        if (item.TemSessaoEmAndamento
            && !Dialogos.Confirmar("Arquivar o trabalho?", "Este trabalho tem sessões em andamento.", "Arquivar"))
            return;
        Concluir(ServicoDeDemanda.Arquivar(demanda.Id));
    }

    internal void DesarquivarDemanda(DemandaItem item)
    {
        if (!DadosDisponiveis || item.Demanda is not { } demanda) return;
        Concluir(ServicoDeDemanda.Desarquivar(demanda.Id));
    }
}
