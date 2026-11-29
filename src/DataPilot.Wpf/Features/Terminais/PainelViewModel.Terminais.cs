using CommunityToolkit.Mvvm.Input;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.AbrirSessao;
using DataPilot.Wpf.Features.Terminais;

// Parte do PainelViewModel: o namespace é o do painel, mesmo o arquivo ficando na pasta da funcionalidade.
namespace DataPilot.Wpf.Features.Painel;

public sealed partial class PainelViewModel : ITerminais
{
    public AbasDeTerminal Abas { get; } = new();

    // O serviço de abertura roda fora da thread da interface; o Invoke é síncrono para a falha voltar a ele.
    void ITerminais.Abrir(ComandoTerminal comando) => _dispatcher.Invoke(() => Abas.Abrir(comando));

    [RelayCommand]
    private void MostrarTrabalho() => Abas.MostrarTrabalho();

    [RelayCommand]
    private void MostrarAba(TerminalAberto terminal) => Abas.Selecionar(terminal);

    [RelayCommand]
    private void FecharAba(TerminalAberto terminal)
    {
        if (terminal.Ativo && !Dialogos.Confirmar("Fechar o terminal?", "O agente desta aba será encerrado. A conversa pode ser retomada pelo painel.", "Fechar terminal"))
            return;
        Abas.Fechar(terminal);
    }

    /// <summary>Pede a confirmação quando há terminal em execução e, confirmada, encerra todos.</summary>
    internal bool ConfirmarFechamento()
    {
        var quantidade = Abas.QuantidadeEmExecucao;
        if (quantidade == 0) return true;

        var mensagem = quantidade == 1 ? "1 terminal em execução será encerrado." : $"{quantidade} terminais em execução serão encerrados.";
        if (!Dialogos.Confirmar("Fechar o painel?", mensagem, "Fechar o painel")) return false;
        Abas.EncerrarTodos();
        return true;
    }
}
