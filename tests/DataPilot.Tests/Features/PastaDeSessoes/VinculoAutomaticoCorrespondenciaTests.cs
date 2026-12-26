using DataPilot.Core;
using DataPilot.Tests.Helpers;
using DataPilot.Wpf.Features.AbrirSessao;
using DataPilot.Wpf.Features.PastaDeSessoes;

namespace DataPilot.Tests.Features.PastaDeSessoes;

using Demanda = DataPilot.Core.Demanda;

public class VinculoAutomaticoCorrespondenciaTests
{
    private static readonly DateTimeOffset B = ApoioVinculoAutomatico.Base;
    private static readonly DateTimeOffset Agora = B.AddHours(1);

    private static Demanda D(string id, bool arquivada, params LancamentoPendente[] l) => ApoioVinculoAutomatico.Demanda(id, arquivada, l);
    private static LancamentoPendente L(string id, DateTimeOffset criado, string? rotulo = null, Agente agente = Agente.Codex) => ApoioVinculoAutomatico.Lanc(id, criado, rotulo, agente);
    private static Sessao S(string id, DateTimeOffset criado, string? lancamento = L1, string cwd = "/workspace/Faturamento", Agente agente = Agente.Codex) => ApoioVinculoAutomatico.Codex(id, criado, lancamento, cwd, agente);

    private const string L1 = ApoioVinculoAutomatico.L1;
    private const string L2 = ApoioVinculoAutomatico.L2;
    private const string S1 = ApoioVinculoAutomatico.S1;
    private const string S2 = ApoioVinculoAutomatico.S2;

    [Fact]
    public void Sessao_com_o_id_do_lancamento_e_vinculada_com_demanda_repositorio_e_rotulo()
    {
        var v = Assert.Single(VinculoAutomatico.Calcular([D("CHG-142", false, L(L1, B, "ajuste"))], [S(S1, B.AddMinutes(5))], Agora));
        Assert.Equal(S1, v.Pedido.SessionId);
        Assert.Equal(Agente.Codex, v.Pedido.Agente);
        Assert.Equal("CHG-142", v.DemandaId);
        Assert.Equal("Faturamento", v.Pasta);
        Assert.Equal(L1, v.Lancamento.Id);
        Assert.Equal("ajuste", v.Lancamento.Rotulo);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(L2)]
    public void Sessao_sem_lancamento_ou_de_outro_lancamento_nao_corresponde(string? lancamento) => Assert.Empty(VinculoAutomatico.Calcular([D("A", false, L(L1, B))], [S(S1, B.AddMinutes(1), lancamento)], Agora));

    [Fact]
    public void Id_do_lancamento_nao_diferencia_maiusculas() => Assert.Single(VinculoAutomatico.Calcular([D("A", false, L(L1, B))], [S(S1, B.AddMinutes(1), L1.ToUpperInvariant())], Agora));

    [Fact]
    public void Pasta_e_data_da_sessao_nao_participam_da_escolha() => Assert.Single(VinculoAutomatico.Calcular([D("A", false, L(L1, B))], [S(S1, B.AddMinutes(-1), cwd: "/workspace/Estoque")], Agora));

    [Fact]
    public void Agente_diferente_do_lancamento_nao_corresponde() => Assert.Empty(VinculoAutomatico.Calcular([D("A", false, L(L1, B))], [S(S1, B.AddMinutes(1), agente: Agente.Claude)], Agora));

    [Fact]
    public void Sessao_ja_registrada_nao_e_vinculada_de_novo()
    {
        var registrada = new SessaoRegistrada(Agente.Codex, S1, "Faturamento", null, B, "A");
        var demanda = new Demanda("A", "A", null, false, [new RepositorioCadastrado("Faturamento", [registrada], [L(L1, B)])]);
        Assert.Empty(VinculoAutomatico.Calcular([demanda], [S(S1, B.AddMinutes(1))], Agora));
    }

    [Fact]
    public void Identificador_fora_do_formato_guid_nao_corresponde() => Assert.Empty(VinculoAutomatico.Calcular([D("A", false, L(L1, B))], [S("sessao-1", B.AddMinutes(1))], Agora));

    [Fact]
    public void Lancamento_de_25_horas_nao_vincula_e_de_24_horas_vincula()
    {
        var sessoes = new[] { S(S1, B.AddHours(26)) };
        Assert.Empty(VinculoAutomatico.Calcular([D("A", false, L(L1, B))], sessoes, B.AddHours(25)));
        Assert.Single(VinculoAutomatico.Calcular([D("A", false, L(L1, B))], sessoes, B.AddHours(24)));
    }

    [Fact]
    public void Demanda_arquivada_nao_vincula() => Assert.Empty(VinculoAutomatico.Calcular([D("A", true, L(L1, B))], [S(S1, B.AddMinutes(1))], Agora));

    [Fact]
    public void Sem_lancamentos_nada_e_vinculado() => Assert.Empty(VinculoAutomatico.Calcular([D("A", false)], [S(S1, B.AddMinutes(1))], Agora));

    [Fact]
    public void Mesmo_repositorio_em_dois_trabalhos_cada_sessao_vai_para_o_trabalho_em_que_foi_aberta()
    {
        // Abertas em A e depois em B; a primeira mensagem é enviada em A.
        var demandas = new[] { D("A", false, L(L1, B)), D("B", false, L(L2, B.AddMinutes(5))) };
        var r = VinculoAutomatico.Calcular(demandas, [S(S1, B.AddMinutes(6), L1), S(S2, B.AddMinutes(7), L2)], Agora);
        Assert.Equal([("A", S1), ("B", S2)], r.Select(v => (v.DemandaId, v.Pedido.SessionId)));
    }

    [Fact]
    public void Cada_lancamento_vincula_uma_unica_sessao_a_mais_antiga()
    {
        var r = VinculoAutomatico.Calcular([D("A", false, L(L1, B))], [S(S2, B.AddMinutes(2)), S(S1, B.AddMinutes(1))], Agora);
        var v = Assert.Single(r);
        Assert.Equal(S1, v.Pedido.SessionId);
    }

    [Fact]
    public void Mesmo_id_registrado_em_outro_agente_nao_grava_vinculo()
    {
        var (dados, pasta) = ApoioVinculoAutomatico.NovoDados("A");
        using var _ = pasta;
        dados.RegistrarLancamento("A", "Faturamento", Agente.Codex, L1, null, B);
        var claude = S(S1, B, agente: Agente.Claude);
        Assert.True(new AbrirSessaoService(dados, new ProcessosFalso(), new AbasDeTerminalFalso(), new RelogioFalso(B)).RetomarNaoRegistrada(PedidoVinculo.Criar(claude).Valor!, "Faturamento").Ok);

        var gravados = VinculoAutomatico.Aplicar(dados, dados.Carregar(), [S(S1, B.AddMinutes(5))], new RelogioFalso(Agora));

        Assert.Empty(gravados);
        Assert.Single(dados.Carregar().Demandas.Single(x => x.Id == "A").Repositorios.Single().Lancamentos);
    }
}
