using System.Text;
using DataPilot.Core;

namespace DataPilot.Wpf.Features.AbrirSessao;

public sealed record ComandoTerminal(string Titulo, IReadOnlyList<string> Argumentos, string? SessaoId)
{
    public const string ExecutavelDocker = "docker";
    public const string ScriptAbrirContainer = "/opt/painel/abrir.sh";

    private const string ModoNovo = "novo";
    private const string ModoRetomar = "retomar";

    public IReadOnlyList<string> Argumentos { get; } = RecusarEspacoOuAspas(Argumentos);

    public string Executavel => ExecutavelDocker;

    // Juntar com espaço só é seguro porque nenhum argumento tem espaço nem aspas.
    public string LinhaDeComando => string.Join(' ', [Executavel, .. Argumentos]);

    public static ComandoTerminal Novo(string demandaId, string? tituloDemanda, RepositorioCadastrado repo, Agente agente, string? sessionId, string? rotulo)
    {
        // O Claude usa o identificador escolhido pelo painel; o Codex cria o dele.
        if (agente == Agente.Claude && sessionId is null) throw new ArgumentException("A sessão nova do Claude precisa de um identificador.");
        if (agente == Agente.Codex && sessionId is not null) throw new ArgumentException("A sessão nova do Codex não recebe identificador.");

        return Montar(demandaId, tituloDemanda, agente, repo.Pasta, sessionId, ModoNovo, rotulo);
    }

    public static ComandoTerminal Retomar(SessaoRegistrada sessao) => Montar(sessao.DemandaId, sessao.DemandaTitulo, sessao.Agente, sessao.Pasta, sessao.SessionId, ModoRetomar, sessao.Rotulo);

    public static string ComporTitulo(Agente agente, string? rotulo) => rotulo is null ? Agentes.Nome(agente) : $"{Agentes.Nome(agente)} - {rotulo}";

    private static ComandoTerminal Montar(string demandaId, string? tituloDemanda, Agente agente, string pasta, string? sessionId, string modo, string? rotulo)
    {
        ValidarAgente(agente);
        ValidarTrabalho(demandaId, tituloDemanda);
        ValidarSessao(pasta, sessionId, rotulo);

        return new ComandoTerminal(ComporTitulo(agente, rotulo), MontarArgumentos(agente, pasta, sessionId, modo), sessionId);
    }

    private static void ValidarAgente(Agente agente)
    {
        if (!Enum.IsDefined(agente)) throw new ArgumentException("Agente inválido.");
    }

    private static void ValidarTrabalho(string demandaId, string? titulo)
    {
        if (!ValidadorEntrada.IdDemandaValido(demandaId)) throw new ArgumentException($"Identificador de trabalho inválido: {TextoExibicao.Limpar(demandaId)}");

        var exigeTitulo = !RegrasDemanda.EhImplicita(demandaId);
        if (exigeTitulo && !ValidadorEntrada.TituloValido(titulo)) throw new ArgumentException("Título do trabalho inválido.");
    }

    private static void ValidarSessao(string pasta, string? sessionId, string? rotulo)
    {
        if (!ValidadorEntrada.RepositorioValido(pasta)) throw new ArgumentException(ValidadorEntrada.MensagemRepositorio);
        if (sessionId is not null && !ValidadorEntrada.IdentificadorValido(sessionId)) throw new ArgumentException("Identificador de sessão inválido.");
        if (rotulo is not null && !ValidadorEntrada.RotuloValido(rotulo)) throw new ArgumentException(ValidadorEntrada.MensagemRotulo);
    }

    private static IReadOnlyList<string> MontarArgumentos(Agente agente, string pasta, string? sessionId, string modo)
    {
        string[] entrarNoContainer = ["exec", "--interactive", "--tty", Constantes.ContainerAgente];
        string[] sessao = sessionId is null ? [] : ["--sessao", sessionId];

        return [.. entrarNoContainer, ScriptAbrirContainer, "--agente", Agentes.NoArquivo(agente), .. ArgumentosDoRepositorio(pasta), .. sessao, "--modo", modo];
    }

    private static string[] ArgumentosDoRepositorio(string pasta)
    {
        // Só o nome da pasta: fica na raiz dos fontes
        if (ValidadorEntrada.PastaValida(pasta)) return ["--repo", pasta];

        // Caminho completo: o abrir.sh o recebe em Base64, porque pode ter espaço
        var caminhoNoContainer = LocaisContainer.Traduzir(pasta) ?? throw new ArgumentException(LocaisContainer.MensagemFora);
        return ["--caminho", Convert.ToBase64String(Encoding.UTF8.GetBytes(caminhoNoContainer))];
    }

    private static IReadOnlyList<string> RecusarEspacoOuAspas(IReadOnlyList<string> argumentos)
    {
        var recusado = argumentos.FirstOrDefault(argumento => argumento.Any(c => char.IsWhiteSpace(c) || c == '"'));
        if (recusado is not null) throw new ArgumentException($"Argumento do terminal com espaço ou aspas: {TextoExibicao.Limpar(recusado)}");

        return argumentos;
    }
}
