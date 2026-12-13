using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using DataPilot.Wpf.Features.AbrirSessao;
using DataPilot.Wpf.Features.Painel.Visao;

namespace DataPilot.Wpf.Features.Terminais;

/// <summary>Regras da faixa de abas: a aba fixa "Trabalho" (nenhum terminal selecionado) e uma por terminal. Roda na thread da interface.</summary>
public sealed partial class AbasDeTerminal : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MostrandoTrabalho))]
    private TerminalAberto? _selecionado;

    public ObservableCollection<TerminalAberto> Terminais { get; } = [];

    public bool MostrandoTrabalho => Selecionado is null;

    public int QuantidadeEmExecucao => Terminais.Count(t => t.Ativo);

    public string TextoContagem => RegrasExibicao.Quantidade(QuantidadeEmExecucao, "terminal aberto", "terminais abertos", "Nenhum");

    /// <summary>Um terminal entrou, saiu ou mudou de estado.</summary>
    public event EventHandler? Mudou;

    public AbasDeTerminal() => Terminais.CollectionChanged += (_, e) =>
    {
        foreach (TerminalAberto t in e.OldItems ?? Array.Empty<TerminalAberto>()) t.PropertyChanged -= AoMudarTerminal;
        foreach (TerminalAberto t in e.NewItems ?? Array.Empty<TerminalAberto>()) t.PropertyChanged += AoMudarTerminal;
        AvisarMudanca();
    };

    public IReadOnlySet<string> SessoesEmExecucao() => Terminais.Where(t => t.Ativo && t.SessaoId is not null).Select(t => t.SessaoId!).ToHashSet(StringComparer.OrdinalIgnoreCase);

    public void TrocarSessao(string anterior, string nova)
    {
        foreach (var t in Terminais.Where(t => MesmaSessao(t, anterior))) t.SessaoId = nova;
    }

    public void Abrir(ComandoTerminal comando)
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

    public TerminalAberto? EmExecucaoDaSessao(string sessaoId) => Terminais.FirstOrDefault(t => t.Ativo && MesmaSessao(t, sessaoId));

    public void Selecionar(TerminalAberto terminal)
    {
        if (Terminais.Contains(terminal)) Selecionado = terminal;
    }

    public void MostrarTrabalho() => Selecionado = null;

    public void Seguinte() => Avancar(1);

    public void Anterior() => Avancar(-1);

    public void Fechar(TerminalAberto terminal)
    {
        var posicao = Terminais.IndexOf(terminal);
        if (posicao < 0) return;
        // A seleção muda antes de a aba sair, para a tela nunca apontar para um terminal fora da faixa.
        if (Selecionado == terminal) Selecionado = posicao == 0 ? null : Terminais[posicao - 1];
        terminal.Encerrar();
        Terminais.RemoveAt(posicao);
    }

    public void EncerrarTodos()
    {
        foreach (var terminal in Terminais) terminal.Encerrar();
    }

    private void Avancar(int passo)
    {
        // A posição 0 é "Trabalho"; os terminais vêm depois dela.
        var total = Terminais.Count + 1;
        var atual = Selecionado is null ? 0 : Terminais.IndexOf(Selecionado) + 1;
        var destino = (atual + passo + total) % total;
        Selecionado = destino == 0 ? null : Terminais[destino - 1];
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

    partial void OnSelecionadoChanged(TerminalAberto? oldValue, TerminalAberto? newValue)
    {
        if (oldValue is not null) oldValue.Selecionado = false;
        if (newValue is not null) newValue.Selecionado = true;
    }
}
