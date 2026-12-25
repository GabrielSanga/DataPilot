using System.ComponentModel;
using System.IO;
using DataPilot.Core;
using DataPilot.Wpf.Features.AbrirSessao;

namespace DataPilot.Wpf.Features.Ambiente;

// Sobe os containers da versão instalada. O compose só recria o que mudou, então rodar a cada abertura é seguro.
public sealed class PreparadorDoAmbiente(IProcessos processos, PastaDoAmbiente pasta, string versao, string raizFontes)
{
    public static readonly TimeSpan Limite = TimeSpan.FromMinutes(20);

    // Salvar as configurações durante a abertura do painel espera o primeiro preparo terminar.
    private readonly Lock _trava = new();

    // Endereço do arquivo compose.yml que veio no instalador.
    public static string ArquivoCompose { get; } = $@"{AppContext.BaseDirectory}docker\compose.yml";

    public AcessoTfs AcessoTfs { get; } = new(pasta);

    public Resultado Subir()
    {
        using var _ = _trava.EnterScope();

        var preparada = pasta.Preparar();
        return preparada.Ok ? Docker(MontarComando(), MontarVariaveis()) : preparada;
    }

    public Resultado AplicarConfiguracoes()
    {
        using var _ = _trava.EnterScope();

        // Endereço, coleção e usuário: o compose recria o container do MCP
        var ambiente = Subir();
        if (!ambiente.Ok) return ambiente;

        // Regra do proxy: relida sem derrubar as sessões abertas. Só falha se o proxy ainda estiver iniciando
        var regra = Docker(["exec", Constantes.ContainerProxy, "squid", "-k", "reconfigure"]);
        if (!regra.Ok) regra = Docker(["restart", Constantes.ContainerProxy]);
        if (!regra.Ok) return regra;

        // Senha: o MCP só a lê ao iniciar
        return Docker(["restart", Constantes.ContainerMcpTfs]);
    }

    private Resultado Docker(IReadOnlyList<string> comando, IReadOnlyDictionary<string, string>? variaveis = null)
    {
        try
        {
            var resultado = processos.Executar(ComandoTerminal.ExecutavelDocker, comando, Limite, variaveis);
            if (resultado.Codigo == 0) return Resultado.Sucesso;

            var erroDocker = TextoExibicao.Limpar(resultado.Erro.Trim());
            return Resultado.Falha($"Não foi possível preparar o ambiente da versão {versao}. Confira se o Docker Desktop está aberto e reabra o painel. ({erroDocker})");
        }
        catch (TimeoutException)
        {
            return Resultado.Falha("O Docker demorou demais para preparar o ambiente. Reabra o painel para tentar de novo.");
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException or IOException)
        {
            return Resultado.Falha($"Não foi possível executar o docker. O Docker Desktop está instalado? ({e.Message})");
        }
    }

    private static List<string> MontarComando() =>
    [
        "compose",
        "-f", ArquivoCompose,    // Compose que veio no instalador
        "--progress", "quiet",   // Mostra só os erros

        "up",                    // Cria e inicia os containers
        "--detach",              // Deixa os containers rodando em segundo plano
        "--no-build",            // Não constrói imagens, só usa as prontas
        "--pull", "missing",     // Baixa apenas as imagens que faltam
        "--remove-orphans",      // Remove containers que saíram do compose
    ];

    // Valores que o compose.yml recebe como ${NOME}
    private Dictionary<string, string> MontarVariaveis()
    {
        var tfs = AcessoTfs.Carregar();

        return new()
        {
            ["DATAPILOT_VERSAO"] = versao,
            ["PASTA_AMBIENTE"] = pasta.Caminho,
            ["RAIZ_FONTES"] = raizFontes,
            ["TFS_URL"] = tfs?.Endereco ?? "",
            ["TFS_COLECAO"] = tfs?.Colecao ?? "",
            ["TFS_USUARIO"] = tfs?.Usuario ?? "",
        };
    }
}
