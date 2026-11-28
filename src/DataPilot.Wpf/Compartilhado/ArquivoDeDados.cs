using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json;
using System.Text;
using DataPilot.Core;
using System.IO;
using static DataPilot.Wpf.Compartilhado.ArquivoDeDados.Edicao;

namespace DataPilot.Wpf.Compartilhado;

/// <summary>
/// Arquivo de dados do painel (<c>demandas.json</c>). Lê como árvore JSON, altera só os nós que conhece
/// e grava a árvore inteira, de modo que campos desconhecidos são preservados. Cada operação relê o arquivo
/// e grava por temporário e troca. Arquivo ilegível nunca é sobrescrito.
/// </summary>
public sealed partial class ArquivoDeDados(string caminho)
{
    private static readonly JsonSerializerOptions Gravacao = new()
    {
        WriteIndented = true,
        // Mantém acentos legíveis para quem editar o arquivo à mão.
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public string Caminho { get; } = caminho;

    // A abertura roda fora da thread de interface (a verificação do container demora); a trava impede que duas
    // operações do painel releiam e regravem o arquivo ao mesmo tempo.
    private readonly Lock _trava = new();

    public static string CaminhoPadrao => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Painel", "demandas.json");

    // ---------- leitura ----------
    private readonly record struct Leitura(JsonObject Raiz, string? Erro);

    private void Substituir(JsonObject raiz)
    {
        var pasta = Path.GetDirectoryName(Path.GetFullPath(Caminho))!;
        Directory.CreateDirectory(pasta);
        var temporario = Path.Combine(pasta, Path.GetFileName(Caminho) + "." + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            File.WriteAllText(temporario, raiz.ToJsonString(Gravacao), new UTF8Encoding(false));
            if (File.Exists(Caminho)) File.Replace(temporario, Caminho, null);
            else File.Move(temporario, Caminho);
        }
        finally
        {
            try { if (File.Exists(temporario)) File.Delete(temporario); } catch { }
        }
    }

    private Leitura Ler()
    {
        if (!File.Exists(Caminho)) return new Leitura(NovaRaiz(), null);
        try
        {
            var texto = File.ReadAllText(Caminho, Encoding.UTF8);
            var no = JsonNode.Parse(texto);
            if (no is not JsonObject raiz) return Ilegivel("a raiz do arquivo não é um objeto JSON");
            var problema = VerificarEstrutura(raiz);
            return problema is null ? new Leitura(raiz, null) : Ilegivel(problema);
        }
        catch (Exception e) when (e is JsonException or ArgumentException or IOException or UnauthorizedAccessException)
        {
            return Ilegivel(e is JsonException or ArgumentException ? "o conteúdo não é JSON válido" : e.Message);
        }
    }

    public EstadoDados Carregar()
    {
        using var _ = _trava.EnterScope();
        var leitura = Ler();
        return leitura.Erro is not null ? new EstadoDados(false, [], leitura.Erro) : Projetar(leitura.Raiz);
    }

    /// <summary>A árvore já lida, com a leitura tolerante: o que não serve é ignorado.</summary>
    private static EstadoDados Projetar(JsonObject raiz)
        => new(true, Extrair(raiz), null) { Excluidas = ExtrairExcluidas(raiz), Configuracoes = ExtrairConfiguracoes(raiz) };

    private static Leitura Ilegivel(string motivo) => new(NovaRaiz(), motivo);

    private static JsonObject NovaRaiz() => new() { ["demandas"] = new JsonArray() };

    private static string? VerificarEstrutura(JsonObject raiz)
    {
        if (raiz.TryGetPropertyValue("excluidas", out var excl) && excl is not null && excl is not JsonArray)
            return "\"excluidas\" não é uma lista";
        if (!raiz.TryGetPropertyValue("demandas", out var demandas) || demandas is null) return null;
        if (demandas is not JsonArray lista) return "\"demandas\" não é uma lista";
        foreach (var d in lista)
        {
            if (d is not JsonObject demanda) return "um item de \"demandas\" não é um objeto";
            if (!demanda.TryGetPropertyValue("repositorios", out var repos) || repos is null) continue;
            if (repos is not JsonArray repositorios) return "\"repositorios\" não é uma lista";
            foreach (var r in repositorios)
            {
                if (r is not JsonObject repo) continue; // entrada desconsiderada na carga
                if (repo.TryGetPropertyValue("sessoes", out var ses) && ses is not null && ses is not JsonArray)
                    return "\"sessoes\" não é uma lista";
                if (repo.TryGetPropertyValue("lancamentos", out var lan) && lan is not null && lan is not JsonArray)
                    return "\"lancamentos\" não é uma lista";
            }
        }
        return null;
    }

    /// <summary>Container ausente ou inválido vale o padrão.</summary>
    private static Configuracoes ExtrairConfiguracoes(JsonObject raiz)
    {
        var container = raiz["configuracoes"] is JsonObject c ? Texto(c, "container") : null;
        return ValidadorEntrada.ContainerValido(container) ? new Configuracoes(container!) : Configuracoes.Padrao;
    }

    private static List<SessaoExcluida> ExtrairExcluidas(JsonObject raiz)
    {
        var resultado = new List<SessaoExcluida>();
        if (raiz["excluidas"] is not JsonArray lista) return resultado;
        foreach (var e in lista.OfType<JsonObject>())
        {
            if (!Agentes.TentarLer(Texto(e, "agente"), out var agente)) continue;
            var id = Texto(e, "sessionId");
            if (!ValidadorEntrada.IdentificadorExclusaoValido(id)) continue;
            var data = DateTimeOffset.TryParse(Texto(e, "excluidaEm"), CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var d) ? d : DateTimeOffset.MinValue;
            resultado.Add(new SessaoExcluida(agente, id!, data));
        }
        return resultado;
    }

    private static List<Demanda> Extrair(JsonObject raiz)
    {
        var resultado = new List<Demanda>();
        var idsDemanda = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var idsSessao = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var idsLancamento = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (raiz["demandas"] is not JsonArray demandas) return resultado;

        foreach (var demanda in demandas.OfType<JsonObject>())
        {
            if (!DemandaCarregavel(demanda)) continue;
            var id = Texto(demanda, "id")!;
            if (!idsDemanda.Add(id)) continue;

            var tituloDemanda = Texto(demanda, "titulo")!;
            var openspecDemanda = Texto(demanda, "openspecChange");
            if (!ValidadorEntrada.OpenspecChangeValido(openspecDemanda)) openspecDemanda = null;

            var repositorios = new List<RepositorioCadastrado>();
            var pastas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (demanda["repositorios"] is JsonArray repos)
            {
                foreach (var repo in repos.OfType<JsonObject>())
                {
                    var pasta = Texto(repo, "pasta");
                    if (!ValidadorEntrada.RepositorioValido(pasta) || !pastas.Add(pasta!)) continue;

                    var sessoes = new List<SessaoRegistrada>();
                    if (repo["sessoes"] is JsonArray lista)
                    {
                        foreach (var s in lista.OfType<JsonObject>())
                        {
                            if (!Agentes.TentarLer(Texto(s, "agente"), out var agente)) continue;
                            var sessionId = Texto(s, "sessionId");
                            if (!DoContainer(s)) continue;
                            if (!ValidadorEntrada.IdentificadorValido(sessionId) || !idsSessao.Add(sessionId!)) continue;
                            var rotulo = Texto(s, "rotulo");
                            if (!ValidadorEntrada.RotuloValido(rotulo)) rotulo = null;
                            var criada = DateTimeOffset.TryParse(Texto(s, "criadaEm"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var c) ? c : DateTimeOffset.MinValue;
                            sessoes.Add(new SessaoRegistrada(agente, sessionId!, pasta!, rotulo, criada, id, tituloDemanda));
                        }
                    }
                    var lancamentos = new List<LancamentoPendente>();
                    if (repo["lancamentos"] is JsonArray pendentes)
                    {
                        foreach (var l in pendentes.OfType<JsonObject>())
                        {
                            if (!Agentes.TentarLer(Texto(l, "agente"), out var agenteLancamento)) continue;
                            var idLancamento = Texto(l, "id");
                            if (!ValidadorEntrada.IdentificadorValido(idLancamento)) continue;
                            if (!DateTimeOffset.TryParse(Texto(l, "criadoEm"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var criadoEm)) continue;
                            var rotuloLancamento = Texto(l, "rotulo");
                            // Rótulo ausente vale; rótulo presente e inválido invalida o lançamento.
                            if (l.ContainsKey("rotulo") && l["rotulo"] is not null && !ValidadorEntrada.RotuloValido(rotuloLancamento)) continue;
                            if (!DoContainer(l)) continue;
                            if (!idsLancamento.Add(idLancamento!)) continue;
                            lancamentos.Add(new LancamentoPendente(idLancamento!, agenteLancamento, criadoEm, rotuloLancamento));
                        }
                    }
                    var changeRepo = Texto(repo, "openspecChange");
                    if (changeRepo == "") changeRepo = null; // "Nenhuma" escolhida pelo usuário: não herda da demanda
                    else if (!ValidadorEntrada.OpenspecChangeValido(changeRepo)) changeRepo = openspecDemanda;
                    repositorios.Add(new RepositorioCadastrado(pasta!, sessoes, lancamentos, changeRepo));
                }
            }

            DateTimeOffset? criadaEm = DateTimeOffset.TryParse(Texto(demanda, "criadaEm"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var cd) ? cd : null;
            var arquivada = EstaArquivada(demanda);

            resultado.Add(new Demanda(id, tituloDemanda, openspecDemanda, criadaEm, arquivada, repositorios));
        }
        return resultado;
    }
}
