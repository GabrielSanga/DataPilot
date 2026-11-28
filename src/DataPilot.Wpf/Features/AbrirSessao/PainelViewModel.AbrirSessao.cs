using DataPilot.Core.Display;
using DataPilot.Core.Linking;
using DataPilot.Core.Models;
using DataPilot.Core.OpenSpec;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.AbrirSessao;
using DataPilot.Wpf.Features.Painel.Itens;
using DataPilot.Wpf.Features.Painel.Visao;

// Parte do PainelViewModel: o namespace é o do painel, mesmo o arquivo ficando na pasta da funcionalidade.
namespace DataPilot.Wpf.Features.Painel;

// A verificação do container pode levar segundos: a abertura roda fora da thread de interface (Task.Run), e o comando
// assíncrono do item mantém o botão desabilitado até ela terminar.
public sealed partial class PainelViewModel
{
    private AbrirSessaoService ServicoDeAbertura => new(_dados, _processos, _relogio);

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

        if (RegrasExibicao.ExigeConfirmacao(item.Status)
            && !Dialogos.Confirmar("Abrir outra aba desta sessão?",
                $"Esta sessão aparece como \"{item.StatusTexto}\" e pode já estar aberta no terminal.", "Abrir outra aba"))
            return;

        if (item.Registrada is { } registrada)
        {
            var r = await Task.Run(() => ServicoDeAbertura.Retomar(registrada));
            if (!r.Ok) MostrarErro(r.Erro);
            return;
        }
        if (item.Lida is { } lida) await RetomarNaoRegistrada(lida);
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
        var escolhida = Dialogos.EscolherRepositorio(pastas, sugerida);
        if (escolhida is null) return;

        if (RegrasVinculo.AvisarPastaDivergente(lida.Cwd, escolhida)
            && !Dialogos.Confirmar("Retomar mesmo assim?",
                $"A pasta de trabalho desta sessão termina em \"{TextoExibicao.NomePasta(lida.Cwd)}\", mas o repositório escolhido é \"{escolhida}\". "
                + "A retomada pode não encontrar a conversa.", "Retomar"))
            return;

        Concluir(await Task.Run(() => ServicoDeAbertura.RetomarNaoRegistrada(pedido.Valor, escolhida)));
    }

    internal async Task AbrirLancamento(LancamentoItem item)
    {
        if (!DadosDisponiveis) return;
        Concluir(await Task.Run(() => ServicoDeAbertura.ReabrirLancamento(item.Id)));
    }

    private static NovaSessaoViewModel? PedirNovaSessao()
    {
        var viewModel = new NovaSessaoViewModel();
        return Dialogos.Mostrar(new NovaSessaoWindow(viewModel)) ? viewModel : null;
    }
}
