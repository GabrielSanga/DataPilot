using DataPilot.Core;

namespace DataPilot.Wpf.Features.AbrirSessao;

using Configuracoes = Core.Configuracoes;

public sealed record ComandoTerminal(string Titulo, IReadOnlyList<string> Argumentos, string Container, string? SessaoId)
{
    public const string ExecutavelDocker = "docker";
    public const string ScriptAbrirContainer = "/opt/painel/abrir.sh";

    public IReadOnlyList<string> Argumentos { get; } = SemEspacoNemAspas(Argumentos);

    public string Executavel => ExecutavelDocker;

    // Juntar com espaço só é seguro porque nenhum argumento tem espaço nem aspas.
    public string LinhaDeComando => string.Join(' ', [Executavel, .. Argumentos]);

    public static ComandoTerminal Novo(string demandaId, string? tituloDemanda, RepositorioCadastrado repo, Agente agente, string? sessionId, string? rotulo, Configuracoes? opcoes = null)
    {
        if (agente == Agente.Claude && sessionId is null)
            throw new ArgumentException("A sessão nova do Claude precisa de um identificador.");
        if (agente == Agente.Codex && sessionId is not null)
            throw new ArgumentException("A sessão nova do Codex não recebe identificador.");
        return Montar(demandaId, tituloDemanda, agente, repo.Pasta, sessionId, "novo", rotulo, opcoes);
    }

    public static ComandoTerminal Retomar(SessaoRegistrada sessao, Configuracoes? opcoes = null) => Montar(sessao.DemandaId, sessao.DemandaTitulo, sessao.Agente, sessao.Pasta, sessao.SessionId, "retomar", sessao.Rotulo, opcoes);

    public static string ComporTitulo(Agente agente, string? rotulo) => rotulo is null ? Agentes.Nome(agente) : $"{Agentes.Nome(agente)} - {rotulo}";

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
            "exec", "--interactive", "--tty", opcoes.Container, ScriptAbrirContainer,
            "--agente", Agentes.NoArquivo(agente),
        };
        if (ValidadorEntrada.PastaValida(pasta)) args.AddRange(["--repo", pasta]);
        else
        {
            var destino = LocaisContainer.Traduzir(pasta) ?? throw new ArgumentException(LocaisContainer.MensagemFora);
            // Em Base64 porque é o contrato do abrir.sh para --caminho.
            args.AddRange(["--caminho", Base64(destino)]);
        }
        if (sessionId is not null) args.AddRange(["--sessao", sessionId]);
        args.AddRange(["--modo", modo]);
        return new ComandoTerminal(ComporTitulo(agente, rotulo), args, opcoes.Container, sessionId);
    }

    private static IReadOnlyList<string> SemEspacoNemAspas(IReadOnlyList<string> argumentos)
    {
        if (argumentos.FirstOrDefault(a => a.Any(c => char.IsWhiteSpace(c) || c == '"')) is { } recusado)
            throw new ArgumentException($"Argumento do terminal com espaço ou aspas: {TextoExibicao.Limpar(recusado)}");
        return argumentos;
    }

    private static string Base64(string texto) => Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(texto));
}
