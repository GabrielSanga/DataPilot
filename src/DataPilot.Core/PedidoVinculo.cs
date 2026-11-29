namespace DataPilot.Core;

public sealed class PedidoVinculo
{
    public Agente Agente { get; }
    public string SessionId { get; }

    private PedidoVinculo(Agente agente, string sessionId)
    {
        Agente = agente;
        SessionId = sessionId;
    }

    public static Resultado<PedidoVinculo> Criar(Sessao lida) => Criar(lida.Agente, lida.SessionId);

    public static Resultado<PedidoVinculo> Criar(SessaoRegistrada registrada) => Criar(registrada.Agente, registrada.SessionId);

    private static Resultado<PedidoVinculo> Criar(Agente agente, string sessionId) => ValidadorEntrada.IdentificadorValido(sessionId) ? Resultado<PedidoVinculo>.Sucesso(new PedidoVinculo(agente, sessionId)) : Resultado<PedidoVinculo>.Falha(RegrasVinculo.MotivoIdentificadorInvalido);
}

public static class RegrasVinculo
{
    public const string MotivoIdentificadorInvalido = "O identificador desta sessão não é um GUID; o painel não conseguiria retomá-la.";

    public static bool PastaCoincide(string pastaDeTrabalho, string repositorio)
    {
        if (!ValidadorEntrada.CaminhoValido(repositorio))
            return string.Equals(TextoExibicao.NomePasta(pastaDeTrabalho), repositorio, StringComparison.OrdinalIgnoreCase);
        return string.Equals(pastaDeTrabalho.TrimEnd('/'), LocaisContainer.Traduzir(repositorio), StringComparison.OrdinalIgnoreCase);
    }

    public static bool AvisarPastaDivergente(string pastaDeTrabalho, string repositorio) => !PastaCoincide(pastaDeTrabalho, repositorio);
}
