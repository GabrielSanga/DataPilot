using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Core;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.AbrirSessao;

namespace DataPilot.Wpf.Features.Terminais;

/// <summary>Regras da faixa de abas: a aba fixa do painel (nenhum terminal selecionado) e uma por terminal. Roda na thread da interface.</summary>
public sealed partial class AbasDeTerminal : ObservableObject, IAbasDeTerminal
{
    #region "Variáveis"

    private static readonly TimeSpan LimiteDeEncerramento = TimeSpan.FromSeconds(5);

    private readonly IProcessos _processos;
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;

    public ObservableCollection<TerminalAberto> Terminais { get; } = [];

    /// <summary>Um terminal entrou, saiu ou mudou de estado.</summary>
    public event EventHandler? Mudou;

    #endregion

    #region "Construtor"

    public AbasDeTerminal(IProcessos processos)
    {
        _processos = processos;
        Terminais.CollectionChanged += (_, e) =>
        {
            foreach (TerminalAberto t in e.OldItems ?? Array.Empty<TerminalAberto>()) t.PropertyChanged -= AoMudarTerminal;
            foreach (TerminalAberto t in e.NewItems ?? Array.Empty<TerminalAberto>()) t.PropertyChanged += AoMudarTerminal;
            AvisarMudanca();
        };
    }

    #endregion

    #region "Estado da tela"

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MostrandoPainel))]
    private TerminalAberto? _selecionado;
    public bool MostrandoPainel => Selecionado is null;

    public int QuantidadeEmExecucao => Terminais.Count(t => t.Ativo);
    public string TextoContagem => TextoExibicao.Quantidade(QuantidadeEmExecucao, "terminal aberto", "terminais abertos", "Nenhum");

    #endregion

    #region "Métodos (Public)"

    // O serviço de abertura roda fora da thread da interface; o Invoke é síncrono para a falha voltar a ele.
    public void Abrir(ComandoTerminal comando) => _dispatcher.Invoke(() => AbrirAba(comando));

    public void Fechar(TerminalAberto terminal)
    {
        var posicao = Terminais.IndexOf(terminal);
        if (posicao < 0) return;
        // A seleção muda antes de a aba sair, para a tela nunca apontar para um terminal fora da faixa.
        if (Selecionado == terminal) Selecionado = posicao == 0 ? null : Terminais[posicao - 1];
        _ = EncerrarNoContainer([terminal]);
        terminal.Encerrar();
        Terminais.RemoveAt(posicao);
    }

    public void Seguinte() => Avancar(1);

    public void Anterior() => Avancar(-1);

    /// <summary>Pede a confirmação quando há terminal em execução e, confirmada, encerra todos.</summary>
    public bool ConfirmarFechamento()
    {
        var quantidade = QuantidadeEmExecucao;
        if (quantidade == 0) return true;

        var mensagem = quantidade == 1 ? "1 terminal em execução será encerrado." : $"{quantidade} terminais em execução serão encerrados.";
        if (!Dialogos.Confirmar("Fechar o painel?", mensagem, "Fechar o painel")) return false;
        EncerrarTodos();
        return true;
    }

    public void EncerrarTodos()
    {
        var noContainer = EncerrarNoContainer(Terminais);
        foreach (var terminal in Terminais) terminal.Encerrar();
        // O painel está fechando: sem esperar, ele sairia antes de avisar o container.
        noContainer.Wait();
    }

    public void TrocarSessao(string anterior, string nova)
    {
        foreach (var t in Terminais.Where(t => MesmaSessao(t, anterior))) t.SessaoId = nova;
    }

    public TerminalAberto? EmExecucaoDaSessao(string sessaoId) => Terminais.FirstOrDefault(t => t.Ativo && MesmaSessao(t, sessaoId));

    public IReadOnlySet<string> SessoesEmExecucao() => Terminais.Where(t => t.Ativo && t.SessaoId is not null).Select(t => t.SessaoId!).ToHashSet(StringComparer.OrdinalIgnoreCase);

    #endregion

    #region "Comandos"

    [RelayCommand]
    public void Selecionar(TerminalAberto terminal)
    {
        if (Terminais.Contains(terminal)) Selecionado = terminal;
    }

    [RelayCommand]
    public void MostrarPainel() => Selecionado = null;

    /// <summary>Fechar pela tela: com o agente rodando, pergunta antes.</summary>
    [RelayCommand]
    private void FecharAba(TerminalAberto terminal)
    {
        if (terminal.Ativo && !Dialogos.Confirmar("Fechar o terminal?", "O agente desta aba será encerrado. A conversa pode ser retomada pelo painel.", "Fechar terminal"))
            return;
        Fechar(terminal);
    }

    #endregion

    #region "Métodos (Private)"

    private void AbrirAba(ComandoTerminal comando)
    {
        // Dois "Retomar" seguidos passam juntos pela conferência de quem chama; a regra de uma aba por sessão vale aqui também.
        if (comando.SessaoId is { } id && EmExecucaoDaSessao(id) is { } aberta)
        {
            Selecionado = aberta;
            return;
        }

        var novo = new TerminalAberto(comando);
        var parada = Terminais.FirstOrDefault(t => !t.Ativo && MesmaSessao(t, comando.SessaoId));
        if (parada is null) Terminais.Add(novo);
        else
        {
            parada.Encerrar();
            Terminais[Terminais.IndexOf(parada)] = novo;
        }
        Selecionado = novo;
    }

    // Encerrar o terminal só encerra o "docker exec": o agente continuaria no container, com a conversa aberta. Uma falha aqui não impede fechar, porque o abrir.sh repete o encerramento ao retomar.
    private Task EncerrarNoContainer(IEnumerable<TerminalAberto> terminais)
    {
        var ids = terminais.Where(t => t.Ativo).Select(t => t.IdDeAbertura).OfType<string>().ToList();
        if (ids.Count == 0) return Task.CompletedTask;

        return Task.Run(() =>
        {
            try { _processos.Executar(ComandoTerminal.ExecutavelDocker, ["exec", "--detach", Constantes.ContainerAgente, ComandoTerminal.ScriptEncerrarContainer, .. ids], LimiteDeEncerramento); }
            catch (Exception e) when (e is TimeoutException or Win32Exception or InvalidOperationException or IOException) { }
        });
    }

    private void Avancar(int passo)
    {
        // A posição 0 é a aba fixa; os terminais vêm depois dela.
        var total = Terminais.Count + 1;
        var atual = Selecionado is null ? 0 : Terminais.IndexOf(Selecionado) + 1;
        var destino = (atual + passo + total) % total;
        Selecionado = destino == 0 ? null : Terminais[destino - 1];
    }

    partial void OnSelecionadoChanged(TerminalAberto? oldValue, TerminalAberto? newValue)
    {
        if (oldValue is not null) oldValue.Selecionado = false;
        if (newValue is not null) newValue.Selecionado = true;
    }

    private void AoMudarTerminal(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TerminalAberto.Estado)) AvisarMudanca();
    }

    private void AvisarMudanca()
    {
        OnPropertyChanged(nameof(TextoContagem));
        Mudou?.Invoke(this, EventArgs.Empty);
    }

    private static bool MesmaSessao(TerminalAberto terminal, string? sessaoId) => sessaoId is not null && string.Equals(terminal.SessaoId, sessaoId, StringComparison.OrdinalIgnoreCase);

    #endregion
}
