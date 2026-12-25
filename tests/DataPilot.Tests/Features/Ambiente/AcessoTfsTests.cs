using System.Security.AccessControl;
using System.Security.Principal;
using DataPilot.Core;
using DataPilot.Tests.Helpers;
using DataPilot.Wpf.Features.Ambiente;

namespace DataPilot.Tests.Features.Ambiente;

public sealed class AcessoTfsTests : IDisposable
{
    private static readonly ConfiguracaoTfs Tfs = new("http://192.168.100.214:8080/tfs", "Projects", @"DOMINIO\usu$ario");

    private readonly PastaTemporaria _pasta = new();
    private readonly PastaDoAmbiente _ambiente;
    private readonly AcessoTfs _acesso;

    public AcessoTfsTests()
    {
        _ambiente = new PastaDoAmbiente($@"{_pasta.Caminho}\ambiente");
        _acesso = new AcessoTfs(_ambiente);
    }

    public void Dispose() => _pasta.Dispose();

    private string Ler(string nome) => File.ReadAllText($@"{_ambiente.Caminho}\{nome}");

    [Fact]
    public void Sem_nada_gravado_nao_ha_configuracao_nem_senha()
    {
        Assert.Null(_acesso.Carregar());
        Assert.False(_acesso.TemSenha);
    }

    [Fact]
    public void Salvar_separa_a_senha_do_resto_e_gera_a_regra_do_proxy()
    {
        Assert.True(_acesso.Salvar(Tfs, "s3nh@ ção").Ok);

        Assert.Equal(Tfs, _acesso.Carregar());
        Assert.Equal("s3nh@ ção", Ler(@"segredos\tfs_senha"));
        Assert.DoesNotContain("s3nh@", Ler("tfs.json"));
        Assert.Equal("acl tfs dstdomain -n 192.168.100.214\nacl porta_tfs port 8080\nhttp_access allow mcp_tfs tfs porta_tfs\n", Ler(@"proxy\tfs.conf"));
    }

    [Theory]
    [InlineData("http://servidor/tfs", "servidor", 80)]
    [InlineData("https://tfs.empresa.local", "tfs.empresa.local", 443)]
    public void Sem_porta_no_endereco_a_regra_usa_a_do_protocolo(string endereco, string servidor, int porta)
    {
        Assert.True(_acesso.Salvar(Tfs with { Endereco = endereco }, "x").Ok);
        Assert.StartsWith($"acl tfs dstdomain -n {servidor}\nacl porta_tfs port {porta}\n", Ler(@"proxy\tfs.conf"));
    }

    [Fact]
    public void Sem_senha_nova_a_gravada_continua()
    {
        _acesso.Salvar(Tfs, "antiga");
        Assert.True(_acesso.Salvar(Tfs with { Colecao = "Outra" }, null).Ok);
        Assert.Equal("antiga", Ler(@"segredos\tfs_senha"));
        Assert.Equal("Outra", _acesso.Carregar()!.Colecao);
    }

    [Fact]
    public void Primeira_gravacao_sem_senha_e_valor_invalido_sao_recusados_sem_gravar()
    {
        Assert.Equal(ValidadorEntrada.MensagemSenhaTfs, _acesso.Salvar(Tfs, null).Erro);
        Assert.Equal(ValidadorEntrada.MensagemEnderecoTfs, _acesso.Salvar(Tfs with { Endereco = "http://x\nhttp_access allow all" }, "x").Erro);
        Assert.False(Directory.Exists(_ambiente.Caminho));
    }

    [Theory]
    [InlineData("{ não é json")]
    [InlineData("{}")]
    [InlineData("""{"endereco":"http://servidor/tfs"}""")]
    [InlineData("""{"endereco":"ftp://servidor","colecao":"Projects","usuario":"u"}""")]
    public void Arquivo_estragado_vale_como_nao_configurado(string conteudo)
    {
        _ambiente.Preparar();
        File.WriteAllText($@"{_ambiente.Caminho}\tfs.json", conteudo);
        Assert.Null(_acesso.Carregar());
    }

    [Fact]
    public void So_o_usuario_e_o_sistema_tem_acesso_inclusive_ao_que_ja_existia()
    {
        Directory.CreateDirectory($@"{_ambiente.Caminho}\segredos");
        File.WriteAllText($@"{_ambiente.Caminho}\segredos\tfs_senha", "antiga");

        Assert.True(_acesso.Salvar(Tfs, "nova").Ok);

        var esperadas = new[] { WindowsIdentity.GetCurrent().User!, new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null) }.Select(c => c.Value).Order();
        var regras = new FileInfo($@"{_ambiente.Caminho}\segredos\tfs_senha").GetAccessControl().GetAccessRules(true, true, typeof(SecurityIdentifier));
        Assert.Equal(esperadas, regras.Cast<FileSystemAccessRule>().Select(r => r.IdentityReference.Value).Distinct().Order());
    }
}
