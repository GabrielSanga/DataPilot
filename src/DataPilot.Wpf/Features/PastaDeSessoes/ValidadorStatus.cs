using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.RegularExpressions;
using DataPilot.Core;

namespace DataPilot.Wpf.Features.PastaDeSessoes;

public static partial class ValidadorStatus
{
    [GeneratedRegex(@"^[A-Za-z0-9_-]{1,100}$")]
    private static partial Regex PadraoId();

    private static readonly JsonDocumentOptions Opcoes = new() { MaxDepth = 8 };

    public static bool TentarLer(string conteudo, string nomeArquivoSemExtensao, DateTimeOffset arquivoCriadoEm, [NotNullWhen(true)] out Sessao? sessao)
    {
        sessao = null;
        try
        {
            using var doc = JsonDocument.Parse(conteudo, Opcoes);
            var raiz = doc.RootElement;
            if (raiz.ValueKind != JsonValueKind.Object) return false;

            if (!Texto(raiz, "agente", out var agenteTxt) || !Agentes.TentarLer(agenteTxt, out var agente)) return false;

            if (!Texto(raiz, "session_id", out var id)) return false;
            if (!PadraoId().IsMatch(id) || id != nomeArquivoSemExtensao) return false;

            // Só sessões do container: o cwd de lá começa com "/", o do antigo hook do Windows não.
            if (!Texto(raiz, "cwd", out var cwd) || !cwd.StartsWith('/')) return false;

            // Só as sessões novas do Codex abertas pelo painel têm lançamento. Um valor inválido não impede a leitura da sessão.
            var lancamento = Texto(raiz, "lancamento", out var lido) && ValidadorEntrada.IdentificadorValido(lido) ? lido : null;

            sessao = new Sessao(agente, id, cwd, arquivoCriadoEm, lancamento);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool Texto(JsonElement raiz, string nome, [NotNullWhen(true)] out string? valor)
    {
        valor = null;
        if (!raiz.TryGetProperty(nome, out var e) || e.ValueKind != JsonValueKind.String) return false;
        valor = e.GetString();
        return valor is not null;
    }
}
