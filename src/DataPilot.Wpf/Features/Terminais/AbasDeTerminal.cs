using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using DataPilot.Wpf.Features.AbrirSessao;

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

    private static bool MesmaSessao(TerminalAberto terminal, string? sessaoId) => sessaoId is not null && string.Equals(terminal.SessaoId, sessaoId, StringComparison.OrdinalIgnoreCase);

    partial void OnSelecionadoChanged(TerminalAberto? oldValue, TerminalAberto? newValue)
    {
        if (oldValue is not null) oldValue.Selecionado = false;
        if (newValue is not null) newValue.Selecionado = true;
    }
}
