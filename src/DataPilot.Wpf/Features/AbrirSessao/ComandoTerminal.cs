using DataPilot.Core.Display;
using DataPilot.Core.Models;
using DataPilot.Core.Validation;

namespace DataPilot.Wpf.Features.AbrirSessao;

using Configuracoes = Core.Models.Configuracoes;

/// <summary>
/// Comando a iniciar: executável e lista de argumentos já separados, nunca por shell. <see cref="Container"/> é o
/// container que precisa estar de pé antes.
/// <para>
/// <see cref="Novo"/> e <see cref="Retomar"/> montam, como funções puras, <c>wt</c> + <c>docker exec</c> + <c>abrir.sh</c>.
/// Só aceitam tipos do arquivo de dados do painel (nunca <see cref="Sessao"/>, que vem da pasta de status) e guardam
/// cada valor: o <c>wt</c> trata <c>;</c> como separador de comandos. Quem chama já validou, então um valor fora do
/// padrão aqui é bug (<see cref="ArgumentException"/>).
/// </para>
/// </summary>
public sealed record ComandoTerminal(string Executavel, IReadOnlyList<string> Argumentos, string Container)
{
    public const string ExecutavelTerminal = "wt.exe";
    public const string JanelaTerminal = "painel";
    public const string ExecutavelDocker = "docker";
    public const string ScriptAbrirContainer = "/opt/painel/abrir.sh";
    public const int TamanhoMaximoTituloNaAba = 40;

    public static ComandoTerminal Novo(string demandaId, string? tituloDemanda, RepositorioCadastrado repo, Agente agente, string? sessionId, string? rotulo, Configuracoes? opcoes = null)
    {
        if (agente == Agente.Claude && sessionId is null)
            throw new ArgumentException("A sessão nova do Claude precisa de um identificador.");
        if (agente == Agente.Codex && sessionId is not null)
            throw new ArgumentException("A sessão nova do Codex não recebe identificador.");
        return Montar(demandaId, tituloDemanda, agente, repo.Pasta, sessionId, "novo", rotulo, opcoes);
    }

    public static ComandoTerminal Retomar(SessaoRegistrada sessao, Configuracoes? opcoes = null)
        => Montar(sessao.DemandaId, sessao.DemandaTitulo, sessao.Agente, sessao.Pasta, sessao.SessionId, "retomar", sessao.Rotulo, opcoes);

    /// <summary>
    /// <c>título · pasta [· rótulo]</c>. O título do trabalho entra com até 40 caracteres e cada <c>;</c> trocado por
    /// <c>,</c>; em "Sessões" (<c>sem-demanda</c>) o nome do agente ocupa o lugar do título.
    /// </summary>
    public static string Titulo(string demandaId, string? tituloDemanda, Agente agente, string pasta, string? rotulo)
    {
        var prefixo = RegrasDemanda.EhImplicita(demandaId)
            ? Agentes.Nome(agente)
            : TituloNaAba(tituloDemanda);
        var titulo = $"{prefixo} · {TextoExibicao.NomePasta(pasta).Replace(';', ',')}";
        return rotulo is null ? titulo : $"{titulo} · {rotulo}";
    }

    /// <summary>Título do trabalho como aparece na aba: até 40 caracteres, sem <c>;</c>.</summary>
    public static string TituloNaAba(string? titulo)
    {
        var texto = (titulo ?? "").Replace(';', ',');
        if (texto.Length <= TamanhoMaximoTituloNaAba) return texto;
        var corte = TamanhoMaximoTituloNaAba;
        if (char.IsHighSurrogate(texto[corte - 1])) corte--;
        return texto[..corte];
    }

    private static ComandoTerminal Montar(string demandaId, string? tituloDemanda, Agente agente, string pasta, string? sessionId, string modo, string? rotulo, Configuracoes? opcoes)
    {
        opcoes ??= Configuracoes.Padrao;
        if (!Enum.IsDefined(agente)) throw new ArgumentException("Agente inválido.");
        if (!ValidadorEntrada.IdDemandaValido(demandaId))
            throw new ArgumentException($"Identificador de trabalho inválido: {TextoExibicao.Limpar(demandaId)}");
        if (!RegrasDemanda.EhImplicita(demandaId) && !ValidadorEntrada.TituloValido(tituloDemanda))
            throw new ArgumentException("Título do trabalho inválido.");
        if (!ValidadorEntrada.RepositorioValido(pasta))
            throw new ArgumentException(ValidadorEntrada.MensagemRepositorio);
        if (sessionId is not null && !ValidadorEntrada.IdentificadorValido(sessionId))
            throw new ArgumentException("Identificador de sessão inválido.");
        if (rotulo is not null && !ValidadorEntrada.RotuloValido(rotulo))
            throw new ArgumentException(ValidadorEntrada.MensagemRotulo);
        if (!ValidadorEntrada.ContainerValido(opcoes.Container))
            throw new ArgumentException(ValidadorEntrada.MensagemContainer);

        var args = new List<string>
        {
            "-w", JanelaTerminal, "nt",
            "--title", Titulo(demandaId, tituloDemanda, agente, pasta, rotulo), "--suppressApplicationTitle",
            ExecutavelDocker, "exec", "--interactive", "--tty", opcoes.Container, ScriptAbrirContainer,
            "--agente", Agentes.NoArquivo(agente),
        };
        if (ValidadorEntrada.PastaValida(pasta)) args.AddRange(["--repo", pasta]);
        else
        {
            var destino = LocaisContainer.Traduzir(pasta) ?? throw new ArgumentException(LocaisContainer.MensagemFora);
            // Em Base64 porque o Windows Terminal reinterpreta a linha (";" separa comandos).
            args.AddRange(["--caminho", Base64(destino)]);
        }
        if (sessionId is not null) args.AddRange(["--sessao", sessionId]);
        args.AddRange(["--modo", modo]);
        return new ComandoTerminal(ExecutavelTerminal, args, opcoes.Container);
    }

    private static string Base64(string texto) => Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(texto));
}
