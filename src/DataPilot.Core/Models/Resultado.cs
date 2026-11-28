using System.Diagnostics.CodeAnalysis;

namespace DataPilot.Core.Models;

/// <summary>
/// Operação que pode falhar de um jeito que o usuário precisa ver (validação, regra, ambiente): a falha vem sempre
/// com a mensagem pronta. Bug ou estado impossível vira exceção, não resultado.
/// </summary>
public sealed class Resultado
{
    private Resultado(string? erro) => Erro = erro;

    [MemberNotNullWhen(false, nameof(Erro))]
    public bool Ok => Erro is null;

    public string? Erro { get; }

    public static Resultado Sucesso { get; } = new((string?)null);

    public static Resultado Falha(string erro)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(erro);
        return new Resultado(erro);
    }
}

/// <summary>Como <see cref="Resultado"/>, com o valor produzido quando dá certo.</summary>
public sealed class Resultado<T>
{
    private Resultado(T? valor, string? erro) => (Valor, Erro) = (valor, erro);

    [MemberNotNullWhen(true, nameof(Valor))]
    [MemberNotNullWhen(false, nameof(Erro))]
    public bool Ok => Erro is null;

    public T? Valor { get; }

    public string? Erro { get; }

    public static Resultado<T> Sucesso(T valor) => new(valor, null);

    public static Resultado<T> Falha(string erro)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(erro);
        return new Resultado<T>(default, erro);
    }
}
