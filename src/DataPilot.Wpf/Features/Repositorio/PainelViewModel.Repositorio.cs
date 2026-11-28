using DataPilot.Core.Models;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.Painel.Itens;
using DataPilot.Wpf.Features.Repositorio;

// Parte do PainelViewModel: o namespace é o do painel, mesmo o arquivo ficando na pasta da funcionalidade.
namespace DataPilot.Wpf.Features.Painel;

public sealed partial class PainelViewModel
{
    private RepositorioService ServicoDeRepositorio => new(_dados);

    internal void VincularRepositorio(DemandaItem item)
    {
        if (!DadosDisponiveis || item.Demanda is not { } demanda || !RegrasDemanda.PodeVincularRepositorio(demanda)) return;
        MostrarDialogoDeRepositorio(
            new VincularRepositorioViewModel(ServicoDeRepositorio, _leitorTasks.Raiz, demanda.Id));
    }

    internal void TrocarChange(CardItem card)
    {
        if (!DadosDisponiveis) return;
        var demanda = _estadoDados.Demandas.FirstOrDefault(d => string.Equals(d.Id, card.DemandaId, StringComparison.OrdinalIgnoreCase));
        var atual = demanda?.Repositorios.FirstOrDefault(r => string.Equals(r.Pasta, card.Pasta, StringComparison.OrdinalIgnoreCase))?.OpenspecChange;
        MostrarDialogoDeRepositorio(
            new VincularRepositorioViewModel(ServicoDeRepositorio, _leitorTasks.Raiz, card.DemandaId, card.Pasta, atual));
    }

    internal void RemoverRepositorio(CardItem card)
    {
        if (!DadosDisponiveis) return;
        if (card.Sessoes.Count > 0)
        {
            var n = card.Sessoes.Count;
            var msg = n == 1
                ? "A sessão registrada neste repositório deixará de poder ser retomada neste trabalho."
                : $"As {n} sessões registradas neste repositório deixarão de poder ser retomadas neste trabalho.";
            if (!Dialogos.Confirmar($"Remover o repositório {card.Pasta}?", msg, "Remover repositório")) return;
        }
        Concluir(ServicoDeRepositorio.Remover(card.DemandaId, card.Pasta));
    }

    private void MostrarDialogoDeRepositorio(VincularRepositorioViewModel viewModel)
    {
        if (Dialogos.Mostrar(new VincularRepositorioWindow(viewModel))) Recarregar();
    }
}
