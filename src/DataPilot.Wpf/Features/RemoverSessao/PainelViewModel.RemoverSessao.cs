using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.Painel.Itens;
using DataPilot.Wpf.Features.RemoverSessao;

// Parte do PainelViewModel: o namespace é o do painel, mesmo o arquivo ficando na pasta da funcionalidade.
namespace DataPilot.Wpf.Features.Painel;

public sealed partial class PainelViewModel
{
    private RemoverSessaoService ServicoDeRemocao => new(_dados);

    internal void ExcluirSessao(SessaoItem item)
    {
        if (!DadosDisponiveis) return;
        if (!Dialogos.Confirmar("Excluir esta sessão?",
                "A conversa não é apagada, mas a sessão some do painel e não volta a aparecer.", "Excluir sessão"))
            return;

        Concluir(ServicoDeRemocao.Excluir(item.AgenteDaSessao, item.SessionId, _relogio.GetUtcNow()));
    }

    internal void CancelarLancamento(LancamentoItem item)
    {
        if (!DadosDisponiveis) return;
        Concluir(ServicoDeRemocao.CancelarLancamento(item.Id));
    }
}
