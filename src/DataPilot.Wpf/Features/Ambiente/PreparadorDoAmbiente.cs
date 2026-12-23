using System.ComponentModel;
using System.IO;
using DataPilot.Core;
using DataPilot.Wpf.Features.AbrirSessao;

namespace DataPilot.Wpf.Features.Ambiente;

// Sobe os containers da versão instalada. O compose só recria o que mudou, então rodar a cada abertura é seguro.
public sealed class PreparadorDoAmbiente(IProcessos processos, string versao, string raizFontes)
{
    public static readonly TimeSpan Limite = TimeSpan.FromMinutes(20);

    // Fora da pasta do app, que o Velopack troca inteira a cada atualização.
    public const string Pasta = @"C:\ProgramData\Painel\ambiente";

    // Endereço do arquivo compose.yml que veio no instalador.
    public static string ArquivoCompose { get; } = $@"{AppContext.BaseDirectory}docker\compose.yml";

    // Endereço e usuário do TFS. Só existe para quem configurou o acesso.
    private const string ArquivoConfiguracaoTfs = @"C:\ProgramData\Painel\ambiente\.env";

    public Resultado Subir()
    {
        try
        {
            var resultado = processos.Executar(ComandoTerminal.ExecutavelDocker, MontarComando(), Limite, MontarVariaveis());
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

    private static List<string> MontarComando()
    {
        string[] configuracaoTfs = File.Exists(ArquivoConfiguracaoTfs) ? ["--env-file", ArquivoConfiguracaoTfs] : [];

        return
        [
            "compose",
            "-f", ArquivoCompose,    // Compose que veio no instalador
            "--progress", "quiet",   // Mostra só os erros
            .. configuracaoTfs,      // Endereço e usuário do TFS, se configurados

            "up",                    // Cria e inicia os containers
            "--detach",              // Deixa os containers rodando em segundo plano
            "--no-build",            // Não constrói imagens, só usa as prontas
            "--pull", "missing",     // Baixa apenas as imagens que faltam
            "--remove-orphans",      // Remove containers que saíram do compose
        ];
    }

    // Valores que o compose.yml recebe como ${NOME}
    private Dictionary<string, string> MontarVariaveis() => new()
    {
        ["DATAPILOT_VERSAO"] = versao,
        ["PASTA_AMBIENTE"] = Pasta,
        ["RAIZ_FONTES"] = raizFontes,
    };
}
