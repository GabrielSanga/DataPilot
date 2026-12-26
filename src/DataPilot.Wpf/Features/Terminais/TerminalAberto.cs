using CommunityToolkit.Mvvm.ComponentModel;
using DataPilot.Wpf.Features.AbrirSessao;

namespace DataPilot.Wpf.Features.Terminais;

public enum EstadoTerminal { Iniciando, EmExecucao, Encerrado, NaoIniciou }

public sealed partial class TerminalAberto(ComandoTerminal comando) : ObservableObject
{
    public string Titulo => comando.Titulo;
    public string LinhaDeComando => comando.LinhaDeComando;

    /// <summary>O identificador com que o agente foi aberto no container; não muda no vínculo.</summary>
    public string? IdDeAbertura => comando.SessaoId;

    /// <summary>A tela, que é quem conhece o processo, encerra ao ouvir.</summary>
    public event EventHandler? EncerramentoPedido;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Encerrada), nameof(Ativo))]
    private EstadoTerminal _estado;

    [ObservableProperty] private bool _selecionado;

    /// <summary>Sessão da aba; a do Codex novo nasce com o id do lançamento e passa ao da sessão no vínculo.</summary>
    [ObservableProperty] private string? _sessaoId = comando.SessaoId;

    /// <summary>Há (ou está para haver) um processo que fechar a aba encerraria.</summary>
    public bool Ativo => Estado is EstadoTerminal.Iniciando or EstadoTerminal.EmExecucao;

    public bool Encerrada => Estado == EstadoTerminal.Encerrado;

    public void Encerrar() => EncerramentoPedido?.Invoke(this, EventArgs.Empty);
}
