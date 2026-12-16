using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json.Nodes;
using DataPilot.Core;
using System.IO;

namespace DataPilot.Wpf.Compartilhado;

public sealed partial class ArquivoDeDados
{
    public Edicao Editar() => new(this);

    public sealed class Edicao : IDisposable
    {
        #region "Variáveis"

        public const string ExecucaoContainer = "container";

        private readonly ArquivoDeDados _arquivo;
        private bool _gravou;
        private bool _encerrada;

        [MemberNotNullWhen(false, nameof(Erro))]
        public bool Ok => Erro is null;

        public string? Erro { get; }

        public JsonObject Raiz { get; }

        #endregion

        #region "Construtor"

        internal Edicao(ArquivoDeDados arquivo)
        {
            _arquivo = arquivo;
            arquivo._trava.Enter();
            try
            {
                var leitura = arquivo.Ler();
                Raiz = leitura.Raiz;
                if (leitura.Erro is not null) Erro = $"Arquivo de dados ilegível ({leitura.Erro}): {arquivo.Caminho}";
                else if (Raiz["demandas"] is not JsonArray) Raiz["demandas"] = new JsonArray();
            }
            catch
            {
                arquivo._trava.Exit();
                throw;
            }
        }

        #endregion

        #region "Métodos (Public)"

        public EstadoDados Estado() => Projetar(Raiz);

        public Resultado Gravar()
        {
            ObjectDisposedException.ThrowIf(_encerrada, this);
            if (_gravou) throw new InvalidOperationException("Esta edição já foi gravada.");
            if (!Ok) return Resultado.Falha(Erro);
            _gravou = true;
            try
            {
                _arquivo.Substituir(Raiz);
                return Resultado.Sucesso;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return Resultado.Falha($"Não foi possível gravar {_arquivo.Caminho}: {e.Message}");
            }
        }

        public void Dispose()
        {
            if (_encerrada) return;
            _encerrada = true;
            _arquivo._trava.Exit();
        }

        #endregion

        #region "Demandas e repositórios"

        public JsonObject? Demanda(string id) => Demandas().FirstOrDefault(d => DemandaCarregavel(d) && string.Equals(Texto(d, "id"), id, StringComparison.OrdinalIgnoreCase));

        public JsonObject? DemandaOuImplicita(string id)
        {
            var existente = Demanda(id);
            if (existente is not null || !RegrasDemanda.EhImplicita(id)) return existente;
            var nova = new JsonObject
            {
                ["id"] = RegrasDemanda.IdDemandaImplicita,
                ["titulo"] = RegrasDemanda.TituloDemandaImplicita,
                ["arquivada"] = false,
                ["repositorios"] = new JsonArray(),
            };
            Raiz["demandas"]!.AsArray().Add(nova);
            return nova;
        }

        public static JsonObject? Repositorio(JsonObject demanda, string pasta) => demanda["repositorios"] is JsonArray repos ? repos.OfType<JsonObject>().FirstOrDefault(r => PastaIgual(r, pasta)) : null;

        public static JsonObject NovoRepositorio(JsonObject demanda, string pasta)
        {
            if (demanda["repositorios"] is not JsonArray repos) demanda["repositorios"] = repos = new JsonArray();
            var novo = new JsonObject
            {
                ["nome"] = pasta,
                ["pasta"] = pasta,
                ["sessoes"] = new JsonArray(),
            };
            repos.Add(novo);
            return novo;
        }

        #endregion

        #region "Sessões e lançamentos"

        public static void AdicionarSessao(JsonObject repo, Agente agente, string sessionId, string? rotulo, DateTimeOffset criadaEm, DateTimeOffset? vinculadaEm)
        {
            var sessoes = repo["sessoes"] as JsonArray;
            if (sessoes is null) repo["sessoes"] = sessoes = new JsonArray();

            var sessao = new JsonObject
            {
                ["agente"] = Agentes.NoArquivo(agente),
                ["sessionId"] = sessionId,
                ["execucao"] = ExecucaoContainer,
            };
            if (rotulo is not null) sessao["rotulo"] = rotulo;
            sessao["criadaEm"] = criadaEm.ToString("o", CultureInfo.InvariantCulture);
            if (vinculadaEm is not null) sessao["vinculadaEm"] = vinculadaEm.Value.ToString("o", CultureInfo.InvariantCulture);
            sessoes.Add(sessao);
        }

        public IEnumerable<JsonObject> SessoesComId(string sessionId) => Listas("sessoes").SelectMany(l => l.OfType<JsonObject>()).Where(s => SessaoIgual(s, sessionId));

        public IEnumerable<JsonObject> LancamentosComId(string id) => Listas("lancamentos").SelectMany(l => l.OfType<JsonObject>()).Where(l => LancamentoIgual(l, id));

        public bool RetirarSessoes(string sessionId) => Retirar("sessoes", s => SessaoIgual(s, sessionId));

        public bool RetirarLancamento(string id) => Retirar("lancamentos", l => LancamentoIgual(l, id));

        #endregion

        #region "Campos"

        public static string? Texto(JsonObject no, string campo) => no[campo] is JsonValue v && v.TryGetValue<string>(out var t) ? t : null;

        public static bool DoContainer(JsonObject registro) => Texto(registro, "execucao") == ExecucaoContainer;

        public static bool EstaArquivada(JsonObject demanda) => demanda["arquivada"] is JsonValue v && v.TryGetValue<bool>(out var arquivada) && arquivada;

        internal static bool DemandaCarregavel(JsonObject demanda) => ValidadorEntrada.IdDemandaValido(Texto(demanda, "id")) && ValidadorEntrada.TituloValido(Texto(demanda, "titulo"));

        internal static bool SessaoIgual(JsonObject sessao, string sessionId) => string.Equals(Texto(sessao, "sessionId"), sessionId, StringComparison.OrdinalIgnoreCase);

        internal static bool LancamentoIgual(JsonObject lancamento, string id) => string.Equals(Texto(lancamento, "id"), id, StringComparison.OrdinalIgnoreCase);

        private static bool PastaIgual(JsonObject repo, string pasta)
        {
            var p = Texto(repo, "pasta");
            return ValidadorEntrada.RepositorioValido(p) && string.Equals(p, pasta, StringComparison.OrdinalIgnoreCase);
        }

        private IEnumerable<JsonObject> Demandas() => Raiz["demandas"] is JsonArray lista ? lista.OfType<JsonObject>() : [];

        private IEnumerable<JsonArray> Listas(string campo) => Demandas().Select(d => d["repositorios"] as JsonArray).OfType<JsonArray>().SelectMany(rs => rs.OfType<JsonObject>()).Select(r => r[campo] as JsonArray).OfType<JsonArray>();

        private bool Retirar(string campo, Func<JsonObject, bool> igual)
        {
            var removido = false;
            foreach (var lista in Listas(campo))
            {
                for (var i = lista.Count - 1; i >= 0; i--)
                {
                    if (lista[i] is JsonObject no && igual(no))
                    {
                        lista.RemoveAt(i);
                        removido = true;
                    }
                }
            }
            return removido;
        }

        #endregion
    }
}
