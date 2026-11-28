using DataPilot.Core.Linking;
using DataPilot.Core.Models;
using DataPilot.Core.Validation;
using DataPilot.Tests.Helpers;
using DataPilot.Tests.Compartilhado;
using DataPilot.Wpf.Features.Repositorio;
using DataPilot.Wpf.Features.VincularSessao;
using DataPilot.Wpf.Compartilhado;

namespace DataPilot.Tests.Features.VincularSessao;

/// <summary>A pasta da sessão coincide com o repositório, para o aviso (que é uma janela) não aparecer.</summary>
public class VincularSessaoViewModelTests
{
    private const string Cwd = "/workspace/Faturamento";

    private static (VincularSessaoViewModel Vm, ArquivoDeDados Dados, Func<bool> Concluiu, PastaTemporaria Pasta) Novo()
    {
        var (dados, pasta, _) = DadosPainelTests.Novo();
        dados.CriarDemanda("A", "Sem o repositório", null, Fabrica.Agora);
        dados.CriarDemanda("B", "Com o repositório", null, Fabrica.Agora);
        new RepositorioService(dados).Vincular("B", "Estoque");
        new RepositorioService(dados).Vincular("B", "Faturamento");
        var pedido = PedidoVinculo.Criar(new Sessao(Agente.Claude, DadosPainelTests.Id1, Cwd, StatusGravado.Ativa, Fabrica.Agora)).Valor!;
        var servico = new VincularSessaoService(dados);
        var vm = new VincularSessaoViewModel(servico, new RelogioFalso(Fabrica.Agora), pedido, Cwd, "descrição", servico.Opcoes(Cwd));
        var concluiu = false;
        vm.Concluido += () => concluiu = true;
        return (vm, dados, () => concluiu, pasta);
    }

    [Fact]
    public void Comeca_no_trabalho_e_no_repositorio_que_coincidem_com_a_pasta()
    {
        var (vm, _, _, pasta) = Novo();
        using var _p = pasta;

        Assert.Equal("B", vm.Demanda!.Id);
        Assert.Equal(["Estoque", "Faturamento"], vm.Repositorios);
        Assert.Equal("Faturamento", vm.Repositorio);
    }

    [Fact]
    public void Repositorio_e_rotulo_invalidos_marcam_os_campos_e_nao_gravam()
    {
        var (vm, dados, concluiu, pasta) = Novo();
        using var _ = pasta;
        var antes = File.ReadAllText(dados.Caminho);

        vm.Repositorio = "a;b";
        vm.Rotulo = "c;d";
        vm.SalvarCommand.Execute(null);

        Assert.Equal(ValidadorEntrada.MensagemRepositorio, Assert.Single(vm.GetErrors(nameof(vm.Repositorio))).ErrorMessage);
        Assert.Equal(ValidadorEntrada.MensagemRotulo, Assert.Single(vm.GetErrors(nameof(vm.Rotulo))).ErrorMessage);
        Assert.False(concluiu());
        Assert.Equal(antes, File.ReadAllText(dados.Caminho));
    }

    [Fact]
    public void Trocar_de_trabalho_limpa_os_erros_e_sugere_o_repositorio()
    {
        var (vm, _, _, pasta) = Novo();
        using var _p = pasta;
        vm.Rotulo = "c;d";
        vm.SalvarCommand.Execute(null);

        vm.Demanda = vm.Demandas.Single(d => d.Id == "A");

        Assert.False(vm.HasErrors);
        Assert.Equal("", vm.Repositorio);
    }

    [Fact]
    public void Salvar_vincula_a_sessao_com_o_rotulo()
    {
        var (vm, dados, concluiu, pasta) = Novo();
        using var _ = pasta;

        vm.Rotulo = "  revisão  ";
        vm.SalvarCommand.Execute(null);

        Assert.True(concluiu());
        var sessao = dados.Carregar().Demandas.Single(d => d.Id == "B").Repositorios.Single(r => r.Pasta == "Faturamento").Sessoes.Single();
        Assert.Equal("revisão", sessao.Rotulo);
    }

    [Fact]
    public void Recusa_de_quem_grava_vai_para_o_erro_geral()
    {
        var (vm, dados, concluiu, pasta) = Novo();
        using var _ = pasta;
        Assert.True(dados.RegistrarSessao("B", "Estoque", Agente.Claude, DadosPainelTests.Id1, null, Fabrica.Agora).Ok);

        vm.SalvarCommand.Execute(null);

        Assert.Equal("Esta sessão já está registrada.", vm.ErroGeral);
        Assert.False(concluiu());
    }
}
