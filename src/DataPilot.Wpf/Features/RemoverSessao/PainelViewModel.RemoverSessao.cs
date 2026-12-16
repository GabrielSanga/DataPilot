using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Painel.Itens;
using DataPilot.Wpf.Features.RemoverSessao;

// Parte do PainelViewModel: o namespace é o do painel, mesmo o arquivo ficando na pasta da funcionalidade.
namespace DataPilot.Wpf.Painel;

public sealed partial class PainelViewModel
{
    private RemoverSessaoService ServicoDeRemocao => new(_dados);

    internal void ExcluirSessao(SessaoItem item)
    {
        if (!Dados.Disponivel) return;
        if (!Dialogos.Confirmar("Excluir esta sessão?", "A conversa não é apagada, mas a sessão some do painel e não volta a aparecer.", "Excluir sessão"))
            return;

        Dados.Concluir(ServicoDeRemocao.Excluir(item.AgenteDaSessao, item.SessionId, _relogio.GetUtcNow()));
    }

    internal void CancelarLancamento(LancamentoItem item)
    {
        if (!Dados.Disponivel) return;
        Dados.Concluir(ServicoDeRemocao.CancelarLancamento(item.Id));
    }
}
