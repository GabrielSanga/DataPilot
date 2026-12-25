using System.IO;
using DataPilot.Core;

namespace DataPilot.Wpf.Features.Ambiente;

public sealed class AcessoTfs(PastaDoAmbiente pasta)
{
    private const string ArquivoConfiguracao = "tfs.json";
    private const string ArquivoSenha = @"segredos\tfs_senha";
    private const string ArquivoRegraProxy = @"proxy\tfs.conf";

    public bool TemSenha => pasta.Existe(ArquivoSenha);

    public ConfiguracaoTfs? Carregar()
    {
        var tfs = pasta.LerArquivo<ConfiguracaoTfs>(ArquivoConfiguracao);
        return Validar(tfs) is null ? tfs : null;
    }

    // Sem senha nova, mantém a que já está gravada.
    public Resultado Salvar(ConfiguracaoTfs tfs, string? senhaNova)
    {
        var mensagemErro = Validar(tfs);
        if (mensagemErro is not null) return Resultado.Falha(mensagemErro);

        if (senhaNova is null && !TemSenha) return Resultado.Falha(ValidadorEntrada.MensagemSenhaTfs);
        if (senhaNova is not null && !ValidadorEntrada.SenhaTfsValida(senhaNova)) return Resultado.Falha(ValidadorEntrada.MensagemSenhaTfs);

        var preparada = pasta.Preparar();
        if (!preparada.Ok) return preparada;

        try
        {
            if (senhaNova is not null) pasta.GravarTexto(ArquivoSenha, senhaNova);
            pasta.GravarTexto(ArquivoRegraProxy, MontarRegraProxy(tfs.Endereco));
            pasta.GravarArquivo(ArquivoConfiguracao, tfs);
            return Resultado.Sucesso;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Resultado.Falha($"Não foi possível gravar a configuração do TFS. ({e.Message})");
        }
    }

    private static string? Validar(ConfiguracaoTfs? tfs)
    {
        if (tfs is null) return "Não há configuração do TFS.";
        if (!ValidadorEntrada.EnderecoTfsValido(tfs.Endereco)) return ValidadorEntrada.MensagemEnderecoTfs;
        if (!ValidadorEntrada.ColecaoTfsValida(tfs.Colecao)) return ValidadorEntrada.MensagemColecaoTfs;
        if (!ValidadorEntrada.UsuarioTfsValido(tfs.Usuario)) return ValidadorEntrada.MensagemUsuarioTfs;
        return null;
    }

    // O proxy bloqueia tudo que não conhece. Libera só este servidor e porta, e só para o container do MCP ("mcp_tfs" vem do squid.conf).
    private static string MontarRegraProxy(string endereco)
    {
        var servidor = new Uri(endereco);

        return $"acl tfs dstdomain -n {servidor.Host}\nacl porta_tfs port {servidor.Port}\nhttp_access allow mcp_tfs tfs porta_tfs\n";
    }
}
