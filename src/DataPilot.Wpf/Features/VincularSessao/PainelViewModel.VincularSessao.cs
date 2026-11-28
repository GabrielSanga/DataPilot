using System.IO;
using DataPilot.Core.Display;
using DataPilot.Core.Linking;
using DataPilot.Core.Models;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.Painel.Itens;
using DataPilot.Wpf.Features.VincularSessao;

// Parte do PainelViewModel: o namespace é o do painel, mesmo o arquivo ficando na pasta da funcionalidade.
namespace DataPilot.Wpf.Features.Painel;

public sealed partial class PainelViewModel
{
    private VincularSessaoService ServicoDeVinculo => new(_dados);

    internal void VincularSessao(SessaoItem item)
    {
        if (!DadosDisponiveis) return;

        // Uma sessão já registrada em "Sessões" (sem arquivo de status) vincula pelos dados do registro: só o agente
        // e o identificador do arquivo de dados viram o pedido; a pasta serve só para sugerir o repositório.
        Agente agente;
        string sessionId, cwd;
        Resultado<PedidoVinculo> pedido;
        if (item.Lida is { } lida)
            (agente, sessionId, cwd, pedido) = (lida.Agente, lida.SessionId, lida.Cwd, PedidoVinculo.Criar(lida));
        else if (item.Registrada is { } registrada)
            (agente, sessionId, cwd, pedido) = (registrada.Agente, registrada.SessionId,
                Path.Combine(_leitorTasks.Raiz, registrada.Pasta), PedidoVinculo.Criar(registrada));
        else return;

        if (!pedido.Ok)
        {
            MostrarErro(pedido.Erro);
            return;
        }

        var opcoes = ServicoDeVinculo.Opcoes(cwd);
        if (opcoes.Count == 0)
        {
            MostrarInformacao("Não há trabalho para receber a sessão. Crie um trabalho primeiro.");
            return;
        }

        var descricao = $"{Agentes.Nome(agente)}, pasta {TextoExibicao.NomePasta(cwd)}, sessão {TextoExibicao.Limpar(sessionId)}";
        var viewModel = new VincularSessaoViewModel(ServicoDeVinculo, _relogio, pedido.Valor, cwd, descricao, opcoes);
        if (Dialogos.Mostrar(new VincularSessaoWindow(viewModel))) Recarregar();
    }
}
