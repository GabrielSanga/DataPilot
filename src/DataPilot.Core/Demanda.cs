namespace DataPilot.Core;

public sealed record SessaoRegistrada(Agente Agente, string SessionId, string Pasta, string? Rotulo, DateTimeOffset CriadaEm, string DemandaId, string? DemandaTitulo = null);

public sealed record SessaoExcluida(Agente Agente, string SessionId, DateTimeOffset ExcluidaEm);

public sealed record LancamentoPendente(string Id, Agente Agente, DateTimeOffset CriadoEm, string? Rotulo);

public sealed record RepositorioCadastrado(string Pasta, IReadOnlyList<SessaoRegistrada> Sessoes, IReadOnlyList<LancamentoPendente> Lancamentos, string? OpenspecChange = null)
{
    public RepositorioCadastrado(string pasta, IReadOnlyList<SessaoRegistrada> sessoes) : this(pasta, sessoes, []) { }
}

public sealed record Demanda(string Id, string Titulo, string? OpenspecChange, DateTimeOffset? CriadaEm, bool Arquivada, IReadOnlyList<RepositorioCadastrado> Repositorios);

public sealed record EstadoDados(bool Disponivel, IReadOnlyList<Demanda> Demandas, string? Erro)
{
    public static EstadoDados Vazio { get; } = new(true, [], null);

    public IReadOnlyList<SessaoExcluida> Excluidas { get; init; } = [];

    public Configuracoes Configuracoes { get; init; } = Configuracoes.Padrao;
}
