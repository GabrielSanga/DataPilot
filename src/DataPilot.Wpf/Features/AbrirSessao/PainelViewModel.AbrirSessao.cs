using DataPilot.Core;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.AbrirSessao;
using DataPilot.Wpf.Features.Painel.Itens;
using DataPilot.Wpf.Features.Painel.Visao;

// Parte do PainelViewModel: o namespace é o do painel, mesmo o arquivo ficando na pasta da funcionalidade.
namespace DataPilot.Wpf.Features.Painel;

public sealed partial class PainelViewModel
{
    private AbrirSessaoService ServicoDeAbertura => new(_dados, _processos, this, _relogio);

    internal async Task NovaSessao(CardItem card)
    {
        if (!DadosDisponiveis) return;
        var demanda = DemandaSelecionada?.Demanda;
        if (demanda is null || !RegrasDemanda.PodeAbrirNovaSessao(demanda)) return;
        if (PedirNovaSessao() is not { } escolha) return;

        Concluir(await Task.Run(() => ServicoDeAbertura.Nova(card.DemandaId, card.Pasta, escolha.Agente, escolha.RotuloEscolhido)));
    }

    internal async Task NovaSessaoEmSessoes(DemandaItem item)
    {
        if (!DadosDisponiveis) return;
        var caminho = Dialogos.EscolherPasta(_leitorTasks.Raiz);
        if (caminho is null) return;
        var pasta = EscolhaDePasta.Validar(_leitorTasks.Raiz, caminho);
        if (!pasta.Ok)
        {
            MostrarErro(pasta.Erro);
            return;
        }
        if (PedirNovaSessao() is not { } escolha) return;

        Concluir(await Task.Run(() => ServicoDeAbertura.NovaEmSessoes(pasta.Valor, escolha.Agente, escolha.RotuloEscolhido)));
    }

    internal async Task Retomar(SessaoItem item)
    {
        if (!DadosDisponiveis) return;
        // Uma aba por sessão: com o terminal aberto, não há o que verificar nem iniciar.
        if ((item.Registrada?.SessionId ?? item.Lida?.SessionId) is { } id && Abas.EmExecucaoDaSessao(id) is { } aberta)
        {
            Abas.Selecionar(aberta);
            return;
        }

        if (item.Registrada is { } registrada)
            Concluir(await Task.Run(() => ServicoDeAbertura.Retomar(registrada)));
        else if (item.Lida is { } lida)
            await RetomarNaoRegistrada(lida);
    }

    private async Task RetomarNaoRegistrada(Sessao lida)
    {
        var pedido = PedidoVinculo.Criar(lida);
        if (!pedido.Ok)
        {
            MostrarErro(pedido.Erro);
            return;
        }

        var pastas = EscolhaDePasta.PastasDaRaiz(_leitorTasks.Raiz);
        if (pastas.Count == 0)
        {
            MostrarErro($"Nenhuma pasta encontrada em {TextoExibicao.Limpar(_leitorTasks.Raiz)}.");
            return;
        }
        var sugerida = pastas.FirstOrDefault(p => RegrasVinculo.PastaCoincide(lida.Cwd, p));
        var janela = new EscolherRepositorioWindow(pastas, sugerida);
        if (!Dialogos.Mostrar(janela) || janela.Escolhido is not { } escolhida) return;

        if (RegrasVinculo.AvisarPastaDivergente(lida.Cwd, escolhida) && !Dialogos.Confirmar("Retomar mesmo assim?", $"A pasta de trabalho desta sessão termina em \"{TextoExibicao.NomePasta(lida.Cwd)}\", mas o repositório escolhido é \"{escolhida}\". " + "A retomada pode não encontrar a conversa.", "Retomar"))
            return;

        Concluir(await Task.Run(() => ServicoDeAbertura.RetomarNaoRegistrada(pedido.Valor, escolhida)));
    }

    internal async Task AbrirLancamento(LancamentoItem item)
    {
        if (!DadosDisponiveis) return;
        if (Abas.EmExecucaoDaSessao(item.Id) is { } aberta)
        {
            Abas.Selecionar(aberta);
            return;
        }
        Concluir(await Task.Run(() => ServicoDeAbertura.ReabrirLancamento(item.Id)));
    }

    private static NovaSessaoViewModel? PedirNovaSessao()
    {
        var viewModel = new NovaSessaoViewModel();
        return Dialogos.Mostrar(new NovaSessaoWindow(viewModel)) ? viewModel : null;
    }
}
