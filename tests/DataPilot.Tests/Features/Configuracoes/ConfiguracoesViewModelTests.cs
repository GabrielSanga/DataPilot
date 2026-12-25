using DataPilot.Core;
using DataPilot.Tests.Helpers;
using DataPilot.Wpf.Features.Ambiente;
using DataPilot.Wpf.Features.Configuracoes;

namespace DataPilot.Tests.Features.Configuracoes;

public sealed class ConfiguracoesViewModelTests : IDisposable
{
    private readonly PastaTemporaria _pasta = new();
    private readonly PastaDoAmbiente _ambiente;
    private readonly AcessoTfs _acesso;
    private bool _concluiu;

    public ConfiguracoesViewModelTests()
    {
        _ambiente = new PastaDoAmbiente($@"{_pasta.Caminho}\ambiente");
        _acesso = new AcessoTfs(_ambiente);
    }

    public void Dispose() => _pasta.Dispose();

    private string SenhaNoDisco => File.ReadAllText($@"{_ambiente.Caminho}\segredos\tfs_senha");

    private ConfiguracoesViewModel Abrir()
    {
        var vm = new ConfiguracoesViewModel(@"C:\status", @"C:\demandas.json", _acesso);
        _concluiu = false;
        vm.Concluido += () => _concluiu = true;
        return vm;
    }

    [Fact]
    public void Campos_vazios_mostram_um_erro_cada_e_nao_gravam()
    {
        var vm = Abrir();
        vm.SalvarCommand.Execute(null);

        Assert.Equal(ValidadorEntrada.MensagemEnderecoTfs, Assert.Single(vm.GetErrors(nameof(vm.Endereco))).ErrorMessage);
        Assert.Equal(ValidadorEntrada.MensagemColecaoTfs, Assert.Single(vm.GetErrors(nameof(vm.Colecao))).ErrorMessage);
        Assert.Equal(ValidadorEntrada.MensagemUsuarioTfs, Assert.Single(vm.GetErrors(nameof(vm.Usuario))).ErrorMessage);
        Assert.Equal(ValidadorEntrada.MensagemSenhaTfs, vm.ErroSenha);
        Assert.False(_concluiu);
        Assert.False(Directory.Exists(_ambiente.Caminho));
    }

    [Fact]
    public void Salva_sem_espacos_em_volta_e_reabre_sem_mostrar_a_senha()
    {
        var vm = Abrir();
        (vm.Endereco, vm.Colecao, vm.Usuario, vm.Senha) = (" http://servidor:8080/tfs ", " Projects ", @" DOMINIO\ia ", " com espaço ");
        vm.SalvarCommand.Execute(null);

        Assert.True(_concluiu);
        Assert.Equal(new ConfiguracaoTfs("http://servidor:8080/tfs", "Projects", @"DOMINIO\ia"), _acesso.Carregar());
        Assert.Equal(" com espaço ", SenhaNoDisco);

        var reaberto = Abrir();
        Assert.Equal("Projects", reaberto.Colecao);
        Assert.True(reaberto.SenhaGravada);
        Assert.Equal("", reaberto.Senha);
        Assert.True(reaberto.MantemSenhaGravada);
        reaberto.Senha = "n";
        Assert.False(reaberto.MantemSenhaGravada);
        reaberto.Senha = "";

        reaberto.Colecao = "Outra";
        reaberto.SalvarCommand.Execute(null);
        Assert.True(_concluiu);
        Assert.Equal(" com espaço ", SenhaNoDisco);
    }

    [Fact]
    public void Sem_o_instalador_nao_da_para_salvar()
    {
        var vm = new ConfiguracoesViewModel(@"C:\status", @"C:\demandas.json", null);
        Assert.False(vm.SalvarCommand.CanExecute(null));
    }
}
