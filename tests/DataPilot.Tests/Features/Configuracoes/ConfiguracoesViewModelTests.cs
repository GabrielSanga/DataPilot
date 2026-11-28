using DataPilot.Core;
using DataPilot.Tests.Compartilhado;
using DataPilot.Wpf.Features.Configuracoes;
using DataPilot.Wpf.Compartilhado;

namespace DataPilot.Tests.Features.Configuracoes;

public class ConfiguracoesViewModelTests
{
    private static (ConfiguracoesViewModel Vm, Func<bool> Concluiu) Novo(ArquivoDeDados dados)
    {
        var vm = new ConfiguracoesViewModel(new ConfiguracoesService(dados), @"C:\status", dados.Caminho, dados.Carregar());
        var concluiu = false;
        vm.Concluido += () => concluiu = true;
        return (vm, () => concluiu);
    }

    [Fact]
    public void Container_invalido_marca_o_campo_e_nao_grava()
    {
        var (dados, pasta, caminho) = DadosPainelTests.Novo();
        using var _ = pasta;
        var (vm, concluiu) = Novo(dados);

        vm.Container = "--privileged";
        vm.SalvarCommand.Execute(null);

        Assert.True(vm.HasErrors);
        Assert.Equal(ValidadorEntrada.MensagemContainer,
            Assert.Single(vm.GetErrors(nameof(vm.Container))).ErrorMessage);
        Assert.Equal("--privileged", vm.Container);
        Assert.False(concluiu());
        Assert.False(File.Exists(caminho));
    }

    [Fact]
    public void Container_valido_grava_sem_espacos_e_conclui()
    {
        var (dados, pasta, _) = DadosPainelTests.Novo();
        using var _p = pasta;
        var (vm, concluiu) = Novo(dados);

        vm.Container = "  agente_1  ";
        vm.SalvarCommand.Execute(null);

        Assert.False(vm.HasErrors);
        Assert.True(concluiu());
        Assert.Equal("agente_1", dados.Carregar().Configuracoes.Container);
    }

    [Fact]
    public void Recusa_de_quem_grava_vai_para_o_erro_geral_sem_concluir()
    {
        var (dados, pasta, caminho) = DadosPainelTests.Novo();
        using var _ = pasta;
        var (vm, concluiu) = Novo(dados);
        Directory.CreateDirectory(Path.GetDirectoryName(caminho)!);
        File.WriteAllText(caminho, "{ não é json"); // estragado depois de o diálogo abrir

        vm.SalvarCommand.Execute(null);

        Assert.Contains("ilegível", vm.ErroGeral);
        Assert.False(concluiu());
    }

    [Fact]
    public void Arquivo_ilegivel_desabilita_salvar_e_explica()
    {
        var (dados, pasta, _) = DadosPainelTests.Novo("{ não é json");
        using var _p = pasta;
        var (vm, _) = Novo(dados);

        Assert.False(vm.PodeSalvar);
        Assert.False(vm.SalvarCommand.CanExecute(null));
        Assert.StartsWith("Não é possível salvar", vm.ErroGeral);
    }
}
