using DataPilot.Core;
using DataPilot.Wpf.Features.AbrirSessao;

namespace DataPilot.Tests.Features.AbrirSessao;

public class NovaSessaoViewModelTests
{
    private static (NovaSessaoViewModel Vm, Func<bool> Concluiu) Novo(string? raiz = null)
    {
        var vm = new NovaSessaoViewModel(raiz);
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
    public void Sem_pasta_escolhida_marca_o_campo_e_nao_conclui()
    {
        var (vm, concluiu) = Novo(@"C:\Fontes");

        vm.Rotulo = "revisão";
        vm.ConfirmarCommand.Execute(null);

        Assert.Single(vm.GetErrors(nameof(vm.Pasta)));
        Assert.Empty(vm.GetErrors(nameof(vm.Rotulo)));
        Assert.False(concluiu());
    }

    [Fact]
    public void Pasta_recusada_mostra_o_motivo_e_outra_valida_o_tira_sem_perder_o_rotulo()
    {
        var (vm, concluiu) = Novo(@"C:\Fontes");
        vm.Rotulo = "revisão";

        vm.Pasta = @"C:\Windows";
        Assert.Equal(LocaisContainer.MensagemFora, Assert.Single(vm.GetErrors(nameof(vm.Pasta))).ErrorMessage);
        vm.ConfirmarCommand.Execute(null);
        Assert.False(concluiu());

        vm.Pasta = @"C:\Fontes\Estoque";
        Assert.Empty(vm.GetErrors(nameof(vm.Pasta)));
        vm.ConfirmarCommand.Execute(null);

        Assert.True(concluiu());
        Assert.Equal("Estoque", vm.PastaEscolhida);
        Assert.Equal("revisão", vm.RotuloEscolhido);
    }

    [Fact]
    public void Oferece_todos_os_agentes_e_vale_o_escolhido()
    {
        var (vm, _) = Novo();
        Assert.Equal(Agentes.Todos, vm.Opcoes.Select(o => o.Agente));
        Assert.Equal(Agente.Claude, vm.Agente);

        vm.Opcoes[0].Escolhido = false;
        vm.Opcoes[1].Escolhido = true;

        Assert.Equal(Agente.Codex, vm.Agente);
    }
}
