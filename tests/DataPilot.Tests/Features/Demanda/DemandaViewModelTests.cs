using DataPilot.Core.Validation;
using DataPilot.Tests.Helpers;
using DataPilot.Tests.Compartilhado;
using DataPilot.Wpf.Features.Demanda;
using DataPilot.Wpf.Compartilhado;

namespace DataPilot.Tests.Features.Demanda;

public class DemandaViewModelTests
{
    private static (DemandaViewModel Vm, Func<bool> Concluiu) Novo(ArquivoDeDados dados, Core.Models.Demanda? atual = null)
    {
        var vm = new DemandaViewModel(new DemandaService(dados), new RelogioFalso(Fabrica.Agora), atual);
        var concluiu = false;
        vm.Concluido += () => concluiu = true;
        return (vm, () => concluiu);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ttttttttttttttttttttttttttttttttttttttttttttttttttttttttttttttttttttttttttttttttt")] // 81
    public void Titulo_vazio_ou_longo_marca_o_campo_e_nao_grava(string titulo)
    {
        var (dados, pasta, caminho) = DadosPainelTests.Novo();
        using var _ = pasta;
        var (vm, concluiu) = Novo(dados);

        vm.Titulo = titulo;
        vm.SalvarCommand.Execute(null);

        Assert.True(vm.HasErrors);
        Assert.Equal(ValidadorEntrada.MensagemTitulo, Assert.Single(vm.GetErrors(nameof(vm.Titulo))).ErrorMessage);
        Assert.Equal(titulo, vm.Titulo);
        Assert.False(concluiu());
        Assert.Null(vm.IdCriado);
        Assert.False(File.Exists(caminho));
    }

    [Fact]
    public void Titulo_valido_cria_sem_espacos_e_expoe_o_id()
    {
        var (dados, pasta, _) = DadosPainelTests.Novo();
        using var _p = pasta;
        var (vm, concluiu) = Novo(dados);

        vm.Titulo = "  Ajuste NF-e  ";
        vm.SalvarCommand.Execute(null);

        Assert.True(concluiu());
        var criada = Assert.Single(dados.Carregar().Demandas);
        Assert.Equal(criada.Id, vm.IdCriado);
        Assert.Equal("Ajuste NF-e", criada.Titulo);
        Assert.Equal(Fabrica.Agora, criada.CriadaEm);
    }

    [Fact]
    public void Editar_comeca_com_o_titulo_atual_e_grava_o_novo()
    {
        var (dados, pasta, _) = DadosPainelTests.Novo();
        using var _p = pasta;
        dados.CriarDemanda("A", "Antigo", null, Fabrica.Agora);
        var (vm, concluiu) = Novo(dados, dados.Carregar().Demandas.Single());
        Assert.Equal("Antigo", vm.Titulo);
        Assert.Equal("Editar trabalho", vm.TituloJanela);

        vm.Titulo = "Novo";
        vm.SalvarCommand.Execute(null);

        Assert.True(concluiu());
        Assert.Null(vm.IdCriado);
        Assert.Equal("Novo", dados.Carregar().Demandas.Single().Titulo);
    }

    [Fact]
    public void Recusa_de_quem_grava_vai_para_o_erro_geral_sem_concluir()
    {
        var (dados, pasta, _) = DadosPainelTests.Novo("{ não é json");
        using var _p = pasta;
        var (vm, concluiu) = Novo(dados);

        vm.Titulo = "Ajuste";
        vm.SalvarCommand.Execute(null);

        Assert.False(vm.HasErrors);
        Assert.Contains("ilegível", vm.ErroGeral);
        Assert.False(concluiu());
    }
}
