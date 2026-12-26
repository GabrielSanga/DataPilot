using DataPilot.Core;
using DataPilot.Wpf.Features.AbrirSessao;

namespace DataPilot.Tests.Features.AbrirSessao;

public class TituloDaAbaTests
{
    private const string Id = "0b6f1c2e-5d1a-4c8e-9f3a-2b7d4e6a8c10";

    [Fact]
    public void Titulo_nao_leva_o_trabalho_nem_o_repositorio()
    {
        var repo = new RepositorioCadastrado(@"C:\Fontes\Grupo\Faturamento", []);
        var c = ComandoTerminal.Novo("t1", "Ajuste NF-e", repo, Agente.Claude, Id, "revisão");
        Assert.Equal("Claude - revisão", c.Titulo);
    }

    [Fact]
    public void Titulo_do_trabalho_invalido_e_recusado()
    {
        var repo = new RepositorioCadastrado("App", []);
        Assert.Throws<ArgumentException>(() => ComandoTerminal.Novo("t1", "", repo, Agente.Codex, Id, null));
        Assert.Throws<ArgumentException>(() => ComandoTerminal.Novo("t1", null, repo, Agente.Codex, Id, null));
    }

    [Fact]
    public void Em_sessoes_o_titulo_nao_e_exigido()
    {
        var repo = new RepositorioCadastrado("App", []);
        var c = ComandoTerminal.Novo("sem-demanda", null, repo, Agente.Codex, Id, null);
        Assert.Equal("Codex", c.Titulo);
    }
}
