using DataPilot.Core;
using DataPilot.Tests.Helpers;
using DataPilot.Wpf.Features.Painel.Visao;

namespace DataPilot.Tests.Features.Painel.Visao;

using Visao = DataPilot.Wpf.Features.Painel.Visao.Visao;

using Demanda = DataPilot.Core.Demanda;

public class VisaoAgrupadaTests
{
    private const string IdA = "aaaaaaaa-0000-0000-0000-000000000001";
    private const string IdB = "aaaaaaaa-0000-0000-0000-000000000002";
    private const string IdC = "aaaaaaaa-0000-0000-0000-000000000003";
    private const string IdD = "aaaaaaaa-0000-0000-0000-000000000004";
    private const string IdE = "aaaaaaaa-0000-0000-0000-000000000005";

    private static readonly RelogioFalso Relogio = new(Fabrica.Agora);

    private static SessaoRegistrada Reg(string id, string pasta, string demanda, Agente agente = Agente.Claude, string? rotulo = null, TimeSpan? criada = null) => new(agente, id, pasta, rotulo, Fabrica.Agora - (criada ?? TimeSpan.FromDays(1)), demanda);

    private static Demanda Dem(string id, bool arquivada = false, params RepositorioCadastrado[] repos) => new(id, id.ToUpperInvariant(), null, null, arquivada, repos);

    private static RepositorioCadastrado Repo(string pasta, params SessaoRegistrada[] sessoes) => new(pasta, sessoes);

    private static Sessao Lida(string id, TimeSpan idade, Agente agente = Agente.Claude) => Fabrica.Sessao(idade, id, agente);

    private static Visao Montar(Demanda[] demandas, Sessao[] lidas, bool arquivadas = false, bool antigas = false, string[]? abertas = null) => VisaoAgrupada.Montar(demandas, lidas, arquivadas, antigas, Relogio, null, new HashSet<string>(abertas ?? [], StringComparer.OrdinalIgnoreCase));

    // ---------- Tela agrupada por demanda ----------

    [Fact]
    public void Demanda_com_dois_repositorios_e_os_dois_agentes_mostra_dois_cards()
    {
        var d = Dem("chg-1", false, Repo("Faturamento", Reg(IdA, "Faturamento", "chg-1")), Repo("Estoque", Reg(IdB, "Estoque", "chg-1", Agente.Codex)));
        var v = Montar([d], [Lida(IdA, TimeSpan.FromMinutes(1)),
                             Lida(IdB, TimeSpan.FromMinutes(1), Agente.Codex)]);

        var item = Assert.Single(v.Demandas);
        Assert.Equal(["Faturamento", "Estoque"], item.Cards.Select(c => c.Pasta));
        Assert.Equal(IdA, Assert.Single(item.Cards[0].Sessoes).Registrada.SessionId);
        Assert.Equal(IdB, Assert.Single(item.Cards[1].Sessoes).Registrada.SessionId);
        Assert.Empty(v.Sessoes.NaoRegistradas);
    }

    [Fact]
    public void Mesma_pasta_em_duas_demandas_mostra_cada_sessao_so_na_sua()
    {
        var a = Dem("a", false, Repo("Faturamento", Reg(IdA, "Faturamento", "a")));
        var b = Dem("b", false, Repo("Faturamento", Reg(IdB, "Faturamento", "b")));
        var v = Montar([a, b], [Lida(IdA, TimeSpan.Zero), Lida(IdB, TimeSpan.Zero)]);
        Assert.Equal([IdA], v.Demandas.Single(x => x.Demanda.Id == "a").Cards.Single().Sessoes.Select(s => s.Registrada.SessionId));
        Assert.Equal([IdB], v.Demandas.Single(x => x.Demanda.Id == "b").Cards.Single().Sessoes.Select(s => s.Registrada.SessionId));
    }

    [Fact]
    public void Demanda_sem_repositorios_aparece_com_zero_cards()
    {
        var v = Montar([Dem("a")], []);
        var item = Assert.Single(v.Demandas);
        Assert.Empty(item.Cards);
        Assert.Equal(0, item.QuantidadeRepositorios);
    }

    [Fact]
    public void Nenhuma_demanda_resulta_em_visao_vazia()
    {
        var v = Montar([], []);
        Assert.Empty(v.Demandas);
        Assert.Empty(v.Sessoes.NaoRegistradas);
    }

    [Fact]
    public void Sem_demanda_nao_aparece_entre_os_trabalhos_e_vira_a_entrada_Sessoes()
    {
        var v = Montar([Dem("sem-demanda", false, Repo("X", Reg(IdA, "X", "sem-demanda")))], []);
        Assert.Empty(v.Demandas);
        Assert.Equal("X", Assert.Single(v.Sessoes.Registradas).Registrada.Pasta);
    }

    // ---------- Sessões registradas sempre visíveis ----------

    [Fact]
    public void Sessao_registrada_iniciada_ha_uma_semana_continua_no_card()
    {
        var d = Dem("a", false, Repo("X", Reg(IdA, "X", "a", criada: TimeSpan.FromDays(7))));
        var v = Montar([d], [Lida(IdA, TimeSpan.FromDays(7))], antigas: false);
        Assert.Equal("7 d", Assert.Single(v.Demandas.Single().Cards.Single().Sessoes).Tempo);
    }

    [Fact]
    public void Sessao_registrada_sem_arquivo_de_status_aparece_sem_terminal_aberto()
    {
        var d = Dem("a", false, Repo("X", Reg(IdA, "X", "a")));
        var s = Assert.Single(Montar([d], []).Demandas.Single().Cards.Single().Sessoes);
        Assert.Null(s.Lida);
        Assert.False(s.TerminalAberto);
        Assert.Equal(IdA, s.Registrada.SessionId);
    }

    [Fact]
    public void Sessoes_do_card_vem_da_iniciada_mais_recente_para_a_mais_antiga()
    {
        var d = Dem("a", false, Repo("X", Reg(IdA, "X", "a", criada: TimeSpan.FromHours(3)), Reg(IdB, "X", "a", criada: TimeSpan.FromMinutes(1)), Reg(IdC, "X", "a", criada: TimeSpan.FromHours(1))));
        var v = Montar([d], [Lida(IdA, TimeSpan.FromSeconds(1))]);
        Assert.Equal([IdB, IdC, IdA], v.Demandas.Single().Cards.Single().Sessoes.Select(s => s.Registrada.SessionId));
    }

    [Fact]
    public void Correspondencia_e_por_identificador_e_agente()
    {
        var d = Dem("a", false, Repo("X", Reg(IdA, "X", "a", Agente.Claude)));
        var v = Montar([d], [Lida(IdA, TimeSpan.Zero, Agente.Codex)]);
        Assert.Null(v.Demandas.Single().Cards.Single().Sessoes.Single().Lida);
        Assert.Equal(IdA, Assert.Single(v.Sessoes.NaoRegistradas).Sessao.SessionId);
    }

    [Fact]
    public void Pasta_de_trabalho_do_status_nao_influencia_o_card()
    {
        var d = Dem("a", false, Repo("Faturamento", Reg(IdA, "Faturamento", "a")));
        var lida = Fabrica.Sessao(TimeSpan.Zero, IdA, cwd: @"C:\Windows");
        var v = Montar([d], [lida]);
        var s = v.Demandas.Single().Cards.Single().Sessoes.Single();
        Assert.Equal("Faturamento", s.Registrada.Pasta);
        Assert.Equal(@"C:\Windows", s.Lida!.Cwd);
    }

    [Fact]
    public void Identificador_do_status_em_caixa_diferente_corresponde()
    {
        var d = Dem("a", false, Repo("X", Reg(IdA, "X", "a")));
        var v = Montar([d], [Lida(IdA.ToUpperInvariant(), TimeSpan.Zero)]);
        Assert.NotNull(v.Demandas.Single().Cards.Single().Sessoes.Single().Lida);
        Assert.Empty(v.Sessoes.NaoRegistradas);
    }

    // ---------- Entrada "Não vinculadas" ----------

    [Fact]
    public void Sessao_do_codex_nao_registrada_vai_para_nao_vinculadas()
    {
        var v = Montar([Dem("a", false, Repo("X"))], [Lida(IdA, TimeSpan.Zero, Agente.Codex)]);
        Assert.Equal(IdA, Assert.Single(v.Sessoes.NaoRegistradas).Sessao.SessionId);
    }

    [Fact]
    public void Sessao_criada_por_clear_vai_para_nao_vinculadas_e_a_original_fica_na_demanda()
    {
        var d = Dem("a", false, Repo("X", Reg(IdA, "X", "a")));
        var v = Montar([d], [Lida(IdA, TimeSpan.FromMinutes(1)), Lida(IdB, TimeSpan.Zero)]);
        Assert.Equal([IdB], v.Sessoes.NaoRegistradas.Select(s => s.Sessao.SessionId));
        Assert.Single(v.Demandas.Single().Cards.Single().Sessoes);
    }

    [Fact]
    public void Nenhuma_sessao_nao_vinculada_resulta_em_lista_vazia()
    {
        var d = Dem("a", false, Repo("X", Reg(IdA, "X", "a")));
        Assert.Empty(Montar([d], [Lida(IdA, TimeSpan.Zero)]).Sessoes.NaoRegistradas);
    }

    [Fact]
    public void Sessao_registrada_em_demanda_arquivada_oculta_nao_e_nao_vinculada()
    {
        var d = Dem("a", true, Repo("X", Reg(IdA, "X", "a")));
        var v = Montar([d], [Lida(IdA, TimeSpan.Zero)], arquivadas: false);
        Assert.Empty(v.Demandas);
        Assert.Empty(v.Sessoes.NaoRegistradas);
    }

    [Fact]
    public void Nao_vinculadas_vem_da_iniciada_mais_recente_para_a_mais_antiga()
    {
        var v = Montar([], [Lida(IdA, TimeSpan.FromHours(2)), Lida(IdB, TimeSpan.FromHours(1))]);
        Assert.Equal([IdB, IdA], v.Sessoes.NaoRegistradas.Select(s => s.Sessao.SessionId));
    }

    // ---------- Resumo e ordem das demandas ----------

    [Fact]
    public void Resumo_indica_as_contagens()
    {
        var d = Dem("a", false, Repo("X", Reg(IdA, "X", "a"), Reg(IdB, "X", "a")), Repo("Y"));
        var item = Montar([d], [Lida(IdA, TimeSpan.FromMinutes(1))]).Demandas.Single();
        Assert.Equal(2, item.QuantidadeRepositorios);
        Assert.Equal(2, item.QuantidadeSessoes);
        Assert.Equal("2 repositórios, 2 sessões", item.Resumo);
    }

    [Fact]
    public void Demanda_sem_sessoes_indica_um_repositorio_zero_sessoes()
    {
        var item = Montar([Dem("a", false, Repo("X"))], []).Demandas.Single();
        Assert.Equal("1 repositório, nenhuma sessão", item.Resumo);
        Assert.False(item.TerminalAberto);
    }

    [Fact]
    public void Tempo_do_trabalho_vem_da_sessao_mais_recente()
    {
        var d = Dem("a", false, Repo("X", Reg(IdA, "X", "a", criada: TimeSpan.FromDays(5))), Repo("Y", Reg(IdB, "Y", "a", criada: TimeSpan.FromDays(2))));
        Assert.Equal("2 d", Montar([d], []).Demandas.Single().Tempo);
    }

    [Fact]
    public void Trabalho_sem_sessoes_nao_tem_tempo_mesmo_com_lancamento_pendente()
    {
        var repo = new RepositorioCadastrado("X", [], [new LancamentoPendente(IdA, Agente.Codex, Fabrica.Agora - TimeSpan.FromMinutes(5), null)]);
        var item = Montar([Dem("a", false, repo)], []).Demandas.Single();
        Assert.Single(item.Cards.Single().Lancamentos);
        Assert.Equal("", item.Tempo);
    }

    [Fact]
    public void Demandas_ordenadas_pela_sessao_iniciada_mais_recentemente()
    {
        var a = Dem("a", false, Repo("X", Reg(IdA, "X", "a", criada: TimeSpan.FromHours(1))));
        var b = Dem("b", false, Repo("X", Reg(IdB, "X", "b", criada: TimeSpan.FromDays(2)), Reg(IdC, "X", "b", criada: TimeSpan.FromMinutes(5))));
        var c = Dem("c", false, Repo("X", Reg(IdD, "X", "c", criada: TimeSpan.FromDays(1))));
        var v = Montar([a, b, c], [Lida(IdD, TimeSpan.Zero)]);
        Assert.Equal(["b", "a", "c"], v.Demandas.Select(d => d.Demanda.Id));
    }

    [Fact]
    public void Demandas_sem_sessoes_vem_depois_e_mantem_a_ordem_do_arquivo()
    {
        var vazia1 = Dem("vazia1", false, Repo("X"));
        var comSessao = Dem("com", false, Repo("X", Reg(IdA, "X", "com")));
        var vazia2 = Dem("vazia2");
        var v = Montar([vazia1, comSessao, vazia2], []);
        Assert.Equal(["com", "vazia1", "vazia2"], v.Demandas.Select(d => d.Demanda.Id));
    }

    [Fact]
    public void Arquivadas_aparecem_so_com_a_opcao_e_por_ultimo()
    {
        var arq = Dem("arq", true, Repo("X", Reg(IdA, "X", "arq", criada: TimeSpan.Zero)));
        var normal = Dem("normal", false, Repo("X"));
        var lidas = new[] { Lida(IdA, TimeSpan.FromMinutes(1)) };

        Assert.Equal(["normal"], Montar([arq, normal], lidas).Demandas.Select(d => d.Demanda.Id));
        var v = Montar([arq, normal], lidas, arquivadas: true);
        Assert.Equal(["normal", "arq"], v.Demandas.Select(d => d.Demanda.Id));
        Assert.True(v.Demandas[1].Demanda.Arquivada);
    }

    // ---------- Antigas ----------

    [Fact]
    public void Antigas_so_sao_ocultadas_entre_as_nao_vinculadas()
    {
        var d = Dem("a", false, Repo("X", Reg(IdA, "X", "a")));
        var lidas = new[]
        {
            Lida(IdA, TimeSpan.FromDays(7)),
            Lida(IdB, TimeSpan.FromDays(7)),
            Lida(IdC, TimeSpan.FromDays(1)),
        };

        var oculta = Montar([d], lidas, antigas: false);
        Assert.Single(oculta.Demandas.Single().Cards.Single().Sessoes);
        Assert.Equal([IdC], oculta.Sessoes.NaoRegistradas.Select(s => s.Sessao.SessionId));

        var todas = Montar([d], lidas, antigas: true);
        Assert.Equal(2, todas.Sessoes.NaoRegistradas.Count);
        Assert.Single(todas.Demandas.Single().Cards.Single().Sessoes);
    }

    [Fact]
    public void Nao_vinculada_iniciada_ha_4_dias_fica_oculta() => Assert.Empty(Montar([], [Lida(IdA, TimeSpan.FromDays(4))]).Sessoes.NaoRegistradas);

    // ---------- Terminal aberto ----------

    [Fact]
    public void Sessao_com_terminal_aberto_marca_a_linha_o_card_e_a_demanda()
    {
        var d = Dem("a", false, Repo("X", Reg(IdA, "X", "a"), Reg(IdB, "X", "a", criada: TimeSpan.FromDays(2))), Repo("Y"));
        var v = Montar([d], [], abertas: [IdA.ToUpperInvariant()]);
        var item = v.Demandas.Single();
        Assert.Equal([true, false], item.Cards[0].Sessoes.Select(s => s.TerminalAberto));
        Assert.True(item.Cards[0].TerminalAberto);
        Assert.False(item.Cards[1].TerminalAberto);
        Assert.True(item.TerminalAberto);
    }

    [Fact]
    public void Sem_terminal_aberto_nada_fica_marcado()
    {
        var d = Dem("a", false, Repo("X", Reg(IdA, "X", "a")));
        var item = Montar([d], [Lida(IdA, TimeSpan.Zero)], abertas: [IdB]).Demandas.Single();
        Assert.False(item.TerminalAberto);
        Assert.False(item.Cards.Single().Sessoes.Single().TerminalAberto);
    }

    [Fact]
    public void Nao_vinculada_com_terminal_aberto_marca_a_entrada_Sessoes()
    {
        var v = Montar([], [Lida(IdA, TimeSpan.FromMinutes(1))], abertas: [IdA]);
        Assert.True(Assert.Single(v.Sessoes.NaoRegistradas).TerminalAberto);
        Assert.True(v.Sessoes.TerminalAberto);
    }

    // ---------- Regras de ação da demanda ----------

    [Fact]
    public void Sem_demanda_nao_oferece_editar_nem_arquivar()
    {
        var d = Dem("sem-demanda", false, Repo("X"));
        Assert.False(RegrasDemanda.PodeEditar(d));
        Assert.False(RegrasDemanda.PodeArquivar(d));
        Assert.True(RegrasDemanda.PodeVincularRepositorio(d));
        Assert.True(RegrasDemanda.PodeAbrirNovaSessao(d));
    }

    [Fact]
    public void Demanda_arquivada_nao_oferece_nova_sessao_nem_vincular()
    {
        var d = Dem("a", true, Repo("X"));
        Assert.False(RegrasDemanda.PodeAbrirNovaSessao(d));
        Assert.False(RegrasDemanda.PodeVincularRepositorio(d));
        Assert.True(RegrasDemanda.PodeDesarquivar(d));
        Assert.False(RegrasDemanda.PodeArquivar(d));
    }

    [Fact]
    public void Demanda_sem_repositorios_nao_oferece_nova_sessao() => Assert.False(RegrasDemanda.PodeAbrirNovaSessao(Dem("a")));
}
