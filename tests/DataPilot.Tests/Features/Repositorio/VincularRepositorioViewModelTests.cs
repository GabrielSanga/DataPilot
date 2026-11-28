using DataPilot.Tests.Helpers;
using DataPilot.Tests.Compartilhado;
using DataPilot.Wpf.Features.Repositorio;
using DataPilot.Wpf.Compartilhado;

namespace DataPilot.Tests.Features.Repositorio;

public class VincularRepositorioViewModelTests : IDisposable
{
    private readonly PastaTemporaria _raiz = new();

    public void Dispose() => _raiz.Dispose();

    private void Change(string nome) => Directory.CreateDirectory(Path.Combine(_raiz.Caminho, "F", "openspec", "changes", nome));

    private VincularRepositorioViewModel Trocar(ArquivoDeDados dados, string? atual)
        => new(new RepositorioService(dados), _raiz.Caminho, "A", "F", atual);

    private static (ArquivoDeDados Dados, PastaTemporaria Pasta, string Caminho) ComRepositorio()
        => DadosPainelTests.Novo("""{"demandas":[{"id":"A","titulo":"A","repositorios":[{"pasta":"F"}]}]}""");

    [Fact]
    public void Change_atual_fora_da_lista_entra_no_topo_e_nenhuma_fica_no_fim()
    {
        Change("nova-api");
        Change("ajuste-boleto");
        var (dados, pasta, _) = ComRepositorio();
        using var _p = pasta;

        var vm = Trocar(dados, "zz-antiga");

        Assert.Equal(["zz-antiga", "ajuste-boleto", "nova-api", "Nenhuma"], vm.Changes);
        Assert.Equal("zz-antiga", vm.ChangeEscolhida);
    }

    [Fact]
    public void Change_atual_da_lista_nao_se_repete_mesmo_com_outra_caixa()
    {
        Change("nova-api");
        var (dados, pasta, _) = ComRepositorio();
        using var _p = pasta;

        var vm = Trocar(dados, "NOVA-API");

        Assert.Equal(["nova-api", "Nenhuma"], vm.Changes);
        Assert.Equal("nova-api", vm.ChangeEscolhida);
    }

    [Fact]
    public void Sem_change_atual_a_escolha_comeca_em_nenhuma()
    {
        var (dados, pasta, _) = ComRepositorio();
        using var _p = pasta;

        var vm = Trocar(dados, null);

        Assert.Equal(["Nenhuma"], vm.Changes);
        Assert.Equal("Nenhuma", vm.ChangeEscolhida);
        Assert.Equal("Trocar change", vm.Acao);
        Assert.False(vm.PodeEscolher);
    }

    [Fact]
    public void Salvar_grava_a_change_escolhida_e_conclui()
    {
        Change("nova-api");
        var (dados, pasta, _) = ComRepositorio();
        using var _p = pasta;
        var vm = Trocar(dados, null);
        var concluiu = false;
        vm.Concluido += () => concluiu = true;

        vm.ChangeEscolhida = "nova-api";
        vm.SalvarCommand.Execute(null);

        Assert.True(concluiu);
        Assert.Equal("nova-api", dados.Carregar().Demandas.Single().Repositorios.Single().OpenspecChange);
    }

    [Fact]
    public void Recusa_de_quem_grava_vai_para_o_erro_geral_sem_concluir()
    {
        var (dados, pasta, _) = DadosPainelTests.Novo();
        using var _p = pasta;
        var vm = Trocar(dados, null);
        var concluiu = false;
        vm.Concluido += () => concluiu = true;

        vm.SalvarCommand.Execute(null);

        Assert.Contains("não existe", vm.ErroGeral);
        Assert.False(concluiu);
    }

    [Fact]
    public void Sem_pasta_escolhida_nao_da_para_salvar()
    {
        var (dados, pasta, _) = ComRepositorio();
        using var _p = pasta;

        var vm = new VincularRepositorioViewModel(new RepositorioService(dados), _raiz.Caminho, "A");

        Assert.False(vm.SalvarCommand.CanExecute(null));
        Assert.Equal("Vincular", vm.Acao);
        Assert.True(vm.PodeEscolher);
    }
}
