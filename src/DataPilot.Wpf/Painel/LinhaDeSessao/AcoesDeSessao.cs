using System.Windows.Threading;
using DataPilot.Core;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.AbrirSessao;
using DataPilot.Wpf.Features.RemoverSessao;
using DataPilot.Wpf.Features.Terminais;

namespace DataPilot.Wpf.Painel.LinhaDeSessao;

/// <summary>O que se faz com uma sessão, em Sessões ou nos cards de um trabalho.</summary>
public sealed class AcoesDeSessao : ITerminais
{
    #region "Variáveis"

    private readonly DadosDoPainel _dados;
    private readonly IProcessos _processos;
    private readonly AbasDeTerminal _abas;
    private readonly string _raiz;
    private readonly Dispatcher _dispatcher;
    private AbrirSessaoService Servico => new(_dados.Arquivo, _processos, this, TimeProvider.System);
    private RemoverSessaoService Remocao => new(_dados.Arquivo);

    #endregion

    #region "Construtor"

    public AcoesDeSessao(DadosDoPainel dados, IProcessos processos, AbasDeTerminal abas, string raiz, Dispatcher dispatcher)
    {
        _dados = dados;
        _processos = processos;
        _abas = abas;
        _raiz = raiz;
        _dispatcher = dispatcher;
    }

    #endregion

    #region "Métodos (Public)"

    public async Task NovaNoRepositorio(Demanda demanda, string pasta)
    {
        if (!_dados.Disponivel || !RegrasDemanda.PodeAbrirNovaSessao(demanda)) return;
        if (PedirNovaSessao() is not { } escolha) return;

        _dados.Concluir(await Task.Run(() => Servico.Nova(demanda.Id, pasta, escolha.Agente, escolha.RotuloEscolhido)));
    }

    public async Task NovaEmSessoes()
    {
        if (!_dados.Disponivel) return;
        if (EscolherPasta() is not { } pasta) return;
        if (PedirNovaSessao() is not { } escolha) return;

        _dados.Concluir(await Task.Run(() => Servico.NovaEmSessoes(pasta, escolha.Agente, escolha.RotuloEscolhido)));
    }

    public async Task Retomar(SessaoItem item)
    {
        if (!_dados.Disponivel) return;
        // Com o terminal aberto, o botão vira "Fechar": encerra o terminal e tira a aba.
        if ((item.Registrada?.SessionId ?? item.Lida?.SessionId) is { } id && _abas.EmExecucaoDaSessao(id) is { } aberta)
        {
            _abas.FecharAbaCommand.Execute(aberta);
            return;
        }

        if (item.Registrada is { } registrada)
            _dados.Concluir(await Task.Run(() => Servico.Retomar(registrada)));
        else if (item.Lida is { } lida)
            await RetomarNaoRegistrada(lida);
    }

    public async Task AbrirLancamento(LancamentoItem item)
    {
        if (!_dados.Disponivel) return;
        if (_abas.EmExecucaoDaSessao(item.Id) is { } aberta)
        {
            _abas.Selecionar(aberta);
            return;
        }
        _dados.Concluir(await Task.Run(() => Servico.ReabrirLancamento(item.Id)));
    }

    public void Excluir(SessaoItem item)
    {
        if (!_dados.Disponivel) return;
        if (!Dialogos.Confirmar("Excluir esta sessão?", "A conversa não é apagada, mas a sessão some do painel e não volta a aparecer.", "Excluir sessão"))
            return;

        _dados.Concluir(Remocao.Excluir(item.AgenteDaSessao, item.SessionId, DateTimeOffset.UtcNow));
    }

    public void CancelarLancamento(LancamentoItem item)
    {
        if (!_dados.Disponivel) return;
        _dados.Concluir(Remocao.CancelarLancamento(item.Id));
    }

    /// <summary>A pasta de repositório escolhida no Windows; nulo se cancelada ou recusada, com o erro nos avisos.</summary>
    internal string? EscolherPasta()
    {
        if (Dialogos.EscolherPasta(_raiz) is not { } caminho) return null;
        var pasta = EscolhaDePasta.Validar(_raiz, caminho);
        if (pasta.Ok) return pasta.Valor;
        _dados.MostrarErro(pasta.Erro);
        return null;
    }

    #endregion

    #region "Métodos (Private)"

    // O serviço de abertura roda fora da thread da interface; o Invoke é síncrono para a falha voltar a ele.
    void ITerminais.Abrir(ComandoTerminal comando) => _dispatcher.Invoke(() => _abas.Abrir(comando));

    private async Task RetomarNaoRegistrada(Sessao lida)
    {
        var pedido = PedidoVinculo.Criar(lida);
        if (!pedido.Ok)
        {
            _dados.MostrarErro(pedido.Erro);
            return;
        }

        var pastas = EscolhaDePasta.PastasDaRaiz(_raiz);
        if (pastas.Count == 0)
        {
            _dados.MostrarErro($"Nenhuma pasta encontrada em {TextoExibicao.Limpar(_raiz)}.");
            return;
        }
        var sugerida = pastas.FirstOrDefault(p => RegrasVinculo.PastaCoincide(lida.Cwd, p));
        var janela = new EscolherRepositorioWindow(pastas, sugerida);
        if (!Dialogos.Mostrar(janela) || janela.Escolhido is not { } escolhida) return;

        if (RegrasVinculo.AvisarPastaDivergente(lida.Cwd, escolhida) && !Dialogos.Confirmar("Retomar mesmo assim?", $"A pasta de trabalho desta sessão termina em \"{TextoExibicao.NomePasta(lida.Cwd)}\", mas o repositório escolhido é \"{escolhida}\". " + "A retomada pode não encontrar a conversa.", "Retomar"))
            return;

        _dados.Concluir(await Task.Run(() => Servico.RetomarNaoRegistrada(pedido.Valor, escolhida)));
    }

    private static NovaSessaoViewModel? PedirNovaSessao()
    {
        var viewModel = new NovaSessaoViewModel();
        return Dialogos.Mostrar(new NovaSessaoWindow(viewModel)) ? viewModel : null;
    }

    #endregion
}
