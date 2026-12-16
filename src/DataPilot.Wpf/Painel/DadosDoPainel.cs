using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using DataPilot.Core;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.PastaDeStatus;
using DataPilot.Wpf.Features.Terminais;

namespace DataPilot.Wpf.Painel;

/// <summary>A leitura do arquivo de dados e da pasta de status, e o aviso de que algo mudou. Roda na thread da interface.</summary>
public sealed partial class DadosDoPainel : ObservableObject, IDisposable
{
    private readonly MonitorPasta _monitor;
    private readonly TimeProvider _relogio;
    private readonly ArquivoDeDados _arquivo;
    private readonly AbasDeTerminal _abas;
    private readonly FaixaDeMensagem _faixa;

    [ObservableProperty] private bool _disponivel = true;
    [ObservableProperty] private string _avisoDados = "";
    [ObservableProperty] private bool _pastaIndisponivel;

    public string Aviso { get; }

    public EstadoDados Estado { get; private set; } = EstadoDados.Vazio;

    /// <summary>Nulo até a primeira leitura da pasta de status.</summary>
    public RetratoPasta? Retrato { get; private set; }

    public event EventHandler? Mudou;

    public DadosDoPainel(string pasta, TimeProvider relogio, Dispatcher dispatcher, ArquivoDeDados arquivo, AbasDeTerminal abas, FaixaDeMensagem faixa)
    {
        _relogio = relogio;
        _arquivo = arquivo;
        _abas = abas;
        _faixa = faixa;
        _monitor = new MonitorPasta(pasta);
        _monitor.RetratoAtualizado += r => dispatcher.BeginInvoke(() => Receber(r));
        abas.Mudou += (_, _) => Avisar();
        Aviso = $"Pasta de status indisponível: {TextoExibicao.Limpar(pasta)}";
        Ler();
    }

    public void Iniciar() => _monitor.Iniciar();

    public void Recarregar()
    {
        Ler();
        Avisar();
    }

    public void Concluir(Resultado resultado)
    {
        Recarregar();
        if (!resultado.Ok) _faixa.MostrarErro(resultado.Erro);
    }

    public void Avisar() => Mudou?.Invoke(this, EventArgs.Empty);

    internal void Receber(RetratoPasta retrato)
    {
        // O retrato só é guardado no fim: até lá, a troca de sessão das abas avisaria com a tela pela metade.
        Retrato = null;
        Ler();
        // Sessões que correspondem a um lançamento pendente entram no card antes de a tela ser montada.
        if (retrato.Disponivel && VinculoAutomatico.Aplicar(_arquivo, Estado, retrato.Sessoes, _relogio) is { Count: > 0 } vinculos)
        {
            // A aba aberta pelo lançamento passa a ser a da sessão vinculada.
            foreach (var v in vinculos) _abas.TrocarSessao(v.Lancamento.Id, v.Pedido.SessionId);
            Ler();
        }
        Retrato = retrato;
        PastaIndisponivel = !retrato.Disponivel;
        Avisar();
    }

    private void Ler()
    {
        Estado = _arquivo.Carregar();
        Disponivel = Estado.Disponivel;
        AvisoDados = Estado.Disponivel ? "" : $"Dados do painel indisponíveis: {TextoExibicao.Limpar(_arquivo.Caminho)} ({TextoExibicao.Limpar(Estado.Erro ?? "")}). "
              + "O arquivo não foi alterado; criar e alterar trabalhos, abrir e retomar estão desabilitados.";
    }

    public void Dispose() => _monitor.Dispose();
}
