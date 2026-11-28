using System.Globalization;
using System.Text.Json.Nodes;
using DataPilot.Core.Linking;
using DataPilot.Core.Models;
using DataPilot.Core.Validation;
using DataPilot.Wpf.Compartilhado;
using static DataPilot.Wpf.Compartilhado.ArquivoDeDados.Edicao;

namespace DataPilot.Wpf.Features.AbrirSessao;

/// <summary>
/// Abrir e retomar sessões. Cada operação valida, confere as regras sobre o arquivo relido, monta o comando e grava
/// numa edição; abre o terminal já fora dela; se ele não abre, desfaz numa segunda edição. Registrar antes de abrir
/// garante que toda sessão aberta possa ser retomada.
/// </summary>
public sealed class AbrirSessaoService(ArquivoDeDados arquivo, IProcessos processos, TimeProvider relogio, Func<Guid>? gerarGuid = null)
{
    private readonly Terminal _terminal = new(processos);
    private readonly Func<Guid> _gerarGuid = gerarGuid ?? Guid.NewGuid;

    /// <summary>"Nova sessão" no card de um repositório.</summary>
    public Resultado Nova(string demandaId, string pasta, Agente agente, string? rotulo)
        => RegistrarEAbrir(demandaId, pasta, agente, rotulo, emSessoes: false);

    /// <summary>
    /// "Nova sessão" em "Sessões": vincula a pasta à <c>sem-demanda</c>, se ainda não estiver, na mesma gravação do
    /// registro.
    /// </summary>
    public Resultado NovaEmSessoes(string pasta, Agente agente, string? rotulo)
        => RegistrarEAbrir(RegrasDemanda.IdDemandaImplicita, pasta, agente, rotulo, emSessoes: true);

    public Resultado Retomar(SessaoRegistrada sessao)
    {
        var recusa = Recusa(sessao.Pasta, sessao.Rotulo, sessao.SessionId);
        if (recusa is not null) return Resultado.Falha(recusa);
        return _terminal.Abrir(ComandoTerminal.Retomar(sessao, arquivo.Carregar().Configuracoes));
    }

    /// <summary>
    /// "Retomar" numa sessão que o painel não registrou: registra-a em "Sessões", no repositório escolhido, com
    /// <c>vinculadaEm</c>, e abre a conversa. Só o <see cref="PedidoVinculo"/> (agente e GUID canônico) vem do arquivo
    /// de status.
    /// </summary>
    public Resultado RetomarNaoRegistrada(PedidoVinculo pedido, string pasta)
    {
        var recusa = Recusa(pasta, null, pedido.SessionId);
        if (recusa is not null) return Resultado.Falha(recusa);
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

            comando = ComandoTerminal.Retomar(
                new SessaoRegistrada(pedido.Agente, pedido.SessionId, pasta, null, agora,
                    RegrasDemanda.IdDemandaImplicita, RegrasDemanda.TituloDemandaImplicita),
                arquivo.Carregar().Configuracoes);
            AdicionarSessao(repo, pedido.Agente, pedido.SessionId, null, agora, agora);

            var gravou = edicao.Gravar();
            if (!gravou.Ok) return gravou;
        }

        var abriu = _terminal.Abrir(comando);
        if (!abriu.Ok)
        {
            using var edicao = arquivo.Editar();
            if (edicao.Ok && edicao.RetirarSessoes(pedido.SessionId)) edicao.Gravar();
        }
        return abriu;
    }

    /// <summary>
    /// Abre de novo o agente de um lançamento pendente (aba fechada antes da primeira mensagem). Como ainda não existe
    /// conversa, é o mesmo comando de uma sessão nova. Reaproveita o lançamento: a data passa a ser a deste clique, e
    /// volta à anterior se o terminal não abrir. Se o lançamento não existe mais, porque o vínculo automático o
    /// consumiu, não há o que fazer.
    /// </summary>
    public Resultado ReabrirLancamento(string lancamentoId)
    {
        var agora = relogio.GetUtcNow();
        LancamentoPendente anterior;
        ComandoTerminal comando;

        using (var edicao = arquivo.Editar())
        {
            if (!edicao.Ok) return Resultado.Falha(edicao.Erro);
            var estado = arquivo.Carregar();
            var achado = estado.Demandas
                .SelectMany(d => d.Repositorios.SelectMany(r => r.Lancamentos.Select(l => (Demanda: d, Repo: r, Lancamento: l))))
                .FirstOrDefault(x => string.Equals(x.Lancamento.Id, lancamentoId, StringComparison.OrdinalIgnoreCase));
            if (achado.Lancamento is null) return Resultado.Sucesso;

            var (demanda, repo, lancamento) = achado;
            if (!RegrasDemanda.LancamentoValido(demanda, lancamento, agora))
                return Resultado.Falha("Este lançamento não existe mais.");
            // Só o Codex gera lançamento; um do Claude vem de edição à mão do arquivo.
            if (lancamento.Agente == Agente.Claude)
                return Resultado.Falha("A sessão nova do Claude precisa de um identificador.");
            var recusa = Recusa(repo.Pasta, lancamento.Rotulo);
            if (recusa is not null) return Resultado.Falha(recusa);

            anterior = lancamento;
            comando = ComandoTerminal.Novo(demanda.Id, demanda.Titulo, repo, lancamento.Agente, null, lancamento.Rotulo,
                estado.Configuracoes);
            Datar(edicao, lancamento.Id, agora);

            var gravou = edicao.Gravar();
            if (!gravou.Ok) return gravou;
        }

        var abriu = _terminal.Abrir(comando);
        if (!abriu.Ok)
        {
            using var edicao = arquivo.Editar();
            if (edicao.Ok && Datar(edicao, anterior.Id, anterior.CriadoEm)) edicao.Gravar();
        }
        return abriu;
    }

    private Resultado RegistrarEAbrir(string demandaId, string pasta, Agente agente, string? rotulo, bool emSessoes)
    {
        rotulo = string.IsNullOrWhiteSpace(rotulo) ? null : rotulo.Trim();
        var recusa = Recusa(pasta, rotulo);
        if (recusa is not null) return Resultado.Falha(recusa);

        // O GUID da sessão só existe para o Claude; o do Codex aparece depois, pelo hook. Para o Codex, o painel
        // registra um lançamento pendente, que vincula a sessão quando ela surgir na pasta de status.
        var claude = agente == Agente.Claude;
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
            if ((claude ? edicao.SessoesComId(id) : edicao.LancamentosComId(id)).Any())
                return Resultado.Falha(claude ? "Esta sessão já está registrada." : "Este lançamento já está registrado.");

            comando = ComandoTerminal.Novo(Texto(demanda, "id")!, Texto(demanda, "titulo"),
                new RepositorioCadastrado(Texto(repo, "pasta")!, []), agente, claude ? id : null, rotulo,
                arquivo.Carregar().Configuracoes);
            if (claude) AdicionarSessao(repo, agente, id, rotulo, agora, vinculadaEm: null);
            else AdicionarLancamento(repo, agente, id, rotulo, agora);

            var gravou = edicao.Gravar();
            if (!gravou.Ok) return gravou;
        }

        var abriu = _terminal.Abrir(comando);
        if (!abriu.Ok)
        {
            using var edicao = arquivo.Editar();
            if (edicao.Ok && (claude ? edicao.RetirarSessoes(id) : edicao.RetirarLancamento(id))) edicao.Gravar();
        }
        return abriu;
    }

    /// <summary>Os formatos que vão para o arquivo ou para o comando, e os locais que o container enxerga.</summary>
    private static string? Recusa(string pasta, string? rotulo, string? sessionId = null)
    {
        if (!ValidadorEntrada.RepositorioValido(pasta)) return ValidadorEntrada.MensagemRepositorio;
        if (sessionId is not null && !ValidadorEntrada.IdentificadorValido(sessionId)) return "Identificador de sessão inválido.";
        if (rotulo is not null && !ValidadorEntrada.RotuloValido(rotulo)) return ValidadorEntrada.MensagemRotulo;
        if (!ValidadorEntrada.PastaValida(pasta) && LocaisContainer.Traduzir(pasta) is null) return LocaisContainer.MensagemFora;
        return null;
    }

    /// <summary>
    /// Acrescenta o lançamento pendente ao repositório, tirando na mesma gravação os que passaram de
    /// <see cref="RegrasDemanda.ValidadeLancamento"/>.
    /// </summary>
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

    private static bool Vencido(JsonObject lancamento, DateTimeOffset agora)
        => DateTimeOffset.TryParse(Texto(lancamento, "criadoEm"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var criado)
           && agora - criado > RegrasDemanda.ValidadeLancamento;

    /// <summary>Troca a data do lançamento: a validade recomeça e só uma sessão criada depois disso corresponde a ele.</summary>
    private static bool Datar(ArquivoDeDados.Edicao edicao, string lancamentoId, DateTimeOffset criadoEm)
    {
        var lancamento = edicao.LancamentosComId(lancamentoId).FirstOrDefault();
        if (lancamento is null) return false;
        lancamento["criadoEm"] = criadoEm.ToString("o", CultureInfo.InvariantCulture);
        return true;
    }
}
