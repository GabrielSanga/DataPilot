using DataPilot.Core;
using DataPilot.Wpf.Features.AbrirSessao;

namespace DataPilot.Tests.Features.AbrirSessao;

public class NovaSessaoViewModelTests
{
    private static (NovaSessaoViewModel Vm, Func<bool> Concluiu) Novo()
    {
        var vm = new NovaSessaoViewModel();
        var concluiu = false;
        vm.Concluido += () => concluiu = true;
        return (vm, () => concluiu);
    }

    [Fact]
    public void Rotulo_com_ponto_e_virgula_marca_o_campo_e_nao_conclui()
    {
        var (vm, concluiu) = Novo();

        vm.Rotulo = "a;b";
        vm.ConfirmarCommand.Execute(null);

        Assert.True(vm.HasErrors);
        Assert.Equal(ValidadorEntrada.MensagemRotulo, Assert.Single(vm.GetErrors(nameof(vm.Rotulo))).ErrorMessage);
        Assert.Equal("a;b", vm.Rotulo);
        Assert.False(concluiu());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Rotulo_em_branco_marca_o_campo_e_nao_conclui(string digitado)
    {
        var (vm, concluiu) = Novo();

        vm.Rotulo = digitado;
        vm.ConfirmarCommand.Execute(null);

        Assert.True(vm.HasErrors);
        Assert.Single(vm.GetErrors(nameof(vm.Rotulo)));
        Assert.False(concluiu());
    }

    [Fact]
    public void Rotulo_valido_conclui_sem_espacos_nas_pontas()
    {
        var (vm, concluiu) = Novo();

        vm.Rotulo = "  revisão  ";
        vm.ConfirmarCommand.Execute(null);

        Assert.True(concluiu());
        Assert.Equal("revisão", vm.RotuloEscolhido);
    }

    [Fact]
    public void Comeca_no_claude_e_troca_para_o_codex()
    {
        var (vm, _) = Novo();
        Assert.Equal(Agente.Claude, vm.Agente);

        vm.Codex = true;

        Assert.Equal(Agente.Codex, vm.Agente);
    }
}
