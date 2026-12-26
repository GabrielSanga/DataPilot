using System.Globalization;
using System.Text.Json.Nodes;
using DataPilot.Core;
using DataPilot.Wpf.Compartilhado;
using static DataPilot.Wpf.Compartilhado.ArquivoDeDados.Edicao;

namespace DataPilot.Wpf.Features.AbrirSessao;

public sealed class AbrirSessaoService(ArquivoDeDados arquivo, IProcessos processos, IAbasDeTerminal abas, TimeProvider relogio, Func<Guid>? gerarGuid = null)
{
    #region "Variáveis"

    private readonly ContainerDoAgente _container = new(processos);
    private readonly Func<Guid> _gerarGuid = gerarGuid ?? Guid.NewGuid;

    #endregion

    #region "Métodos (Public)"

    public Resultado NovaSessao(string demandaId, string pasta, Agente agente, string? rotulo) => RegistrarEAbrir(demandaId, pasta, agente, rotulo, emSessoes: false);

    /// <summary>Sem trabalho: a sessão fica na seção Sessões.</summary>
    public Resultado NovaSessao(string pasta, Agente agente, string? rotulo) => RegistrarEAbrir(RegrasDemanda.IdDemandaImplicita, pasta, agente, rotulo, emSessoes: true);

    public Resultado Retomar(SessaoRegistrada sessao)
    {
        var formato = ConferirFormato(sessao.Pasta, sessao.Rotulo, sessao.SessionId);
        return formato.Ok ? Abrir(ComandoTerminal.Retomar(sessao)) : formato;
    }

    public Resultado RetomarNaoRegistrada(PedidoVinculo pedido, string pasta)
    {
        var formato = ConferirFormato(pasta, null, pedido.SessionId);
        if (!formato.Ok) return formato;
        var agora = relogio.GetUtcNow();
        ComandoTerminal comando;

        using (var edicao = arquivo.Editar())
        {
            if (!edicao.Ok) return Resultado.Falha(edicao.Erro);
            var demanda = edicao.DemandaOuImplicita(RegrasDemanda.IdDemandaImplicita)!;
            if (EstaArquivada(demanda))
                return Resultado.Falha($"O trabalho {RegrasDemanda.IdDemandaImplicita} está arquivado.");
            if (edicao.SessoesComId(pedido.SessionId).Any()) return Resultado.Falha("Esta sessão já está registrada.");
            var repo = ArquivoDeDados.Edicao.Repositorio(demanda, pasta) ?? NovoRepositorio(demanda, pasta);

            comando = ComandoTerminal.Retomar(new SessaoRegistrada(pedido.Agente, pedido.SessionId, pasta, null, agora, RegrasDemanda.IdDemandaImplicita, RegrasDemanda.TituloDemandaImplicita));
            AdicionarSessao(repo, pedido.Agente, pedido.SessionId, null, agora, agora);

            var gravou = edicao.Gravar();
            if (!gravou.Ok) return gravou;
        }

        return AbrirOuDesfazer(comando, e => e.RetirarSessoes(pedido.SessionId));
    }

    public Resultado ReabrirLancamento(string lancamentoId)
    {
        var agora = relogio.GetUtcNow();
        LancamentoPendente anterior;
        ComandoTerminal comando;

        using (var edicao = arquivo.Editar())
        {
            if (!edicao.Ok) return Resultado.Falha(edicao.Erro);
            var estado = edicao.Estado();
            var achado = estado.Demandas.SelectMany(d => d.Repositorios.SelectMany(r => r.Lancamentos.Select(l => (Demanda: d, Repo: r, Lancamento: l)))).FirstOrDefault(x => string.Equals(x.Lancamento.Id, lancamentoId, StringComparison.OrdinalIgnoreCase));
            if (achado.Lancamento is null) return Resultado.Sucesso;

            var (demanda, repo, lancamento) = achado;
            if (!RegrasDemanda.LancamentoValido(demanda, lancamento, agora))
                return Resultado.Falha("Este lançamento não existe mais.");
            // Um agente que aceita o identificador do painel não gera lançamento; este vem de edição à mão do arquivo.
            if (Agentes.AceitaId(lancamento.Agente))
                return Resultado.Falha($"O {Agentes.Nome(lancamento.Agente)} não usa lançamento pendente. Abra uma sessão nova.");
            var formato = ConferirFormato(repo.Pasta, lancamento.Rotulo);
            if (!formato.Ok) return formato;

            anterior = lancamento;
            comando = ComandoTerminal.Novo(demanda.Id, demanda.Titulo, repo, lancamento.Agente, lancamento.Id, lancamento.Rotulo);
            Datar(edicao, lancamento.Id, agora);

            var gravou = edicao.Gravar();
            if (!gravou.Ok) return gravou;
        }

        return AbrirOuDesfazer(comando, e => Datar(e, anterior.Id, anterior.CriadoEm));
    }

    #endregion

    #region "Métodos (Private)"

    private Resultado RegistrarEAbrir(string demandaId, string pasta, Agente agente, string? rotulo, bool emSessoes)
    {
        rotulo = string.IsNullOrWhiteSpace(rotulo) ? null : rotulo.Trim();
        var formato = ConferirFormato(pasta, rotulo);
        if (!formato.Ok) return formato;

        var aceitaId = Agentes.AceitaId(agente);
        var id = _gerarGuid().ToString("D");
        var agora = relogio.GetUtcNow();
        ComandoTerminal comando;

        using (var edicao = arquivo.Editar())
        {
            if (!edicao.Ok) return Resultado.Falha(edicao.Erro);
            var demanda = emSessoes ? edicao.DemandaOuImplicita(demandaId) : edicao.Demanda(demandaId);
            if (demanda is null) return Resultado.Falha("Trabalho não encontrado.");
            if (EstaArquivada(demanda)) return Resultado.Falha("O trabalho está arquivado.");
            var repo = ArquivoDeDados.Edicao.Repositorio(demanda, pasta) ?? (emSessoes ? NovoRepositorio(demanda, pasta) : null);
            if (repo is null) return Resultado.Falha("Repositório não vinculado a este trabalho.");
            if ((aceitaId ? edicao.SessoesComId(id) : edicao.LancamentosComId(id)).Any())
                return Resultado.Falha(aceitaId ? "Esta sessão já está registrada." : "Este lançamento já está registrado.");

            comando = ComandoTerminal.Novo(Texto(demanda, "id")!, Texto(demanda, "titulo"), new RepositorioCadastrado(Texto(repo, "pasta")!, []), agente, id, rotulo);
            if (aceitaId) AdicionarSessao(repo, agente, id, rotulo, agora, vinculadaEm: null);
            else AdicionarLancamento(repo, agente, id, rotulo, agora);

            var gravou = edicao.Gravar();
            if (!gravou.Ok) return gravou;
        }

        return AbrirOuDesfazer(comando, e => aceitaId ? e.RetirarSessoes(id) : e.RetirarLancamento(id));
    }

    private Resultado AbrirOuDesfazer(ComandoTerminal comando, Func<ArquivoDeDados.Edicao, bool> desfazer)
    {
        var abriu = Abrir(comando);
        if (!abriu.Ok)
        {
            using var edicao = arquivo.Editar();
            if (edicao.Ok && desfazer(edicao)) edicao.Gravar();
        }
        return abriu;
    }

    private Resultado Abrir(ComandoTerminal comando)
    {
        var preparado = _container.Preparar();
        if (!preparado.Ok) return preparado;

        try
        {
            abas.Abrir(comando);
            return Resultado.Sucesso;
        }
        catch (Exception e) // qualquer falha aqui precisa virar resultado, para o registro ser desfeito
        {
            return Resultado.Falha($"Não foi possível abrir o terminal no painel. ({e.Message})");
        }
    }

    private static Resultado ConferirFormato(string pasta, string? rotulo, string? sessionId = null)
    {
        if (!ValidadorEntrada.RepositorioValido(pasta)) return Resultado.Falha(ValidadorEntrada.MensagemRepositorio);
        if (sessionId is not null && !ValidadorEntrada.IdentificadorValido(sessionId)) return Resultado.Falha("Identificador de sessão inválido.");
        if (rotulo is not null && !ValidadorEntrada.RotuloValido(rotulo)) return Resultado.Falha(ValidadorEntrada.MensagemRotulo);
        if (!ValidadorEntrada.PastaValida(pasta) && LocaisContainer.Traduzir(pasta) is null) return Resultado.Falha(LocaisContainer.MensagemFora);
        return Resultado.Sucesso;
    }

    private static void AdicionarLancamento(JsonObject repo, Agente agente, string id, string? rotulo, DateTimeOffset criadoEm)
    {
        var lista = repo["lancamentos"] as JsonArray;
        if (lista is null) repo["lancamentos"] = lista = new JsonArray();
        for (var i = lista.Count - 1; i >= 0; i--)
        {
            // Registros desconsiderados (do antigo modo Windows) ficam no arquivo, mesmo vencidos.
            if (lista[i] is JsonObject l && DoContainer(l) && Vencido(l, criadoEm)) lista.RemoveAt(i);
        }

        var novo = new JsonObject
        {
            ["id"] = id,
            ["agente"] = Agentes.NoArquivo(agente),
            ["execucao"] = ExecucaoContainer,
        };
        if (rotulo is not null) novo["rotulo"] = rotulo;
        novo["criadoEm"] = criadoEm.ToString("o", CultureInfo.InvariantCulture);
        lista.Add(novo);
    }

    private static bool Vencido(JsonObject lancamento, DateTimeOffset agora) => DateTimeOffset.TryParse(Texto(lancamento, "criadoEm"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var criado) && agora - criado > RegrasDemanda.ValidadeLancamento;

    private static bool Datar(ArquivoDeDados.Edicao edicao, string lancamentoId, DateTimeOffset criadoEm)
    {
        var lancamento = edicao.LancamentosComId(lancamentoId).FirstOrDefault();
        if (lancamento is null) return false;
        lancamento["criadoEm"] = criadoEm.ToString("o", CultureInfo.InvariantCulture);
        return true;
    }

    #endregion
}
