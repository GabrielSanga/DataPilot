using System.Windows.Threading;
using DataPilot.Tests.Helpers;
using DataPilot.Wpf.Features.AbrirSessao;
using DataPilot.Wpf.Features.Terminais;

namespace DataPilot.Tests.Features.Terminais;

public class AbasDeTerminalTests
{
    private const string Sessao = "0b6f1c2e-5d1a-4c8e-9f3a-2b7d4e6a8c10";

    private static ComandoTerminal Comando(string titulo, string? sessaoId = null) => new(titulo, ["exec"], sessaoId);

    private static AbasDeTerminal Com(params ComandoTerminal[] comandos)
    {
        var abas = new AbasDeTerminal(new ProcessosFalso());
        foreach (var comando in comandos) abas.Abrir(comando);
        return abas;
    }

    private static string[] Titulos(AbasDeTerminal abas) => [.. abas.Terminais.Select(t => t.Titulo)];

    [Fact]
    public void Sem_terminais_so_ha_a_aba_trabalho()
    {
        var abas = new AbasDeTerminal(new ProcessosFalso());
        Assert.Empty(abas.Terminais);
        Assert.True(abas.MostrandoPainel);
        abas.Seguinte();
        abas.Anterior();
        Assert.True(abas.MostrandoPainel);
    }

    [Fact]
    public void Abrir_acrescenta_a_aba_no_fim_e_a_mostra()
    {
        var abas = Com(Comando("A"), Comando("B"));
        Assert.Equal(["A", "B"], Titulos(abas));
        Assert.Same(abas.Terminais[1], abas.Selecionado);
        Assert.False(abas.MostrandoPainel);
        Assert.Equal([false, true], abas.Terminais.Select(t => t.Selecionado));
    }

    [Fact]
    public void Abrir_de_outra_thread_cria_a_aba_na_thread_da_interface()
    {
        var abas = new AbasDeTerminal(new ProcessosFalso());
        var thread = 0;
        abas.Mudou += (_, _) => thread = Environment.CurrentManagedThreadId;
        var quadro = new DispatcherFrame();
        _ = Task.Run(() =>
        {
            try { abas.Abrir(Comando("A")); }
            finally { quadro.Continue = false; }
        });
        Dispatcher.PushFrame(quadro);
        Assert.Equal(["A"], Titulos(abas));
        Assert.Equal(Environment.CurrentManagedThreadId, thread);
    }

    [Fact]
    public void Mostrar_trabalho_mantem_os_terminais_abertos()
    {
        var abas = Com(Comando("A"));
        abas.MostrarPainel();
        Assert.True(abas.MostrandoPainel);
        Assert.False(Assert.Single(abas.Terminais).Selecionado);
    }

    [Fact]
    public void Sessao_em_execucao_e_localizada_sem_diferenciar_maiusculas()
    {
        var abas = Com(Comando("A", Sessao), Comando("B"));
        Assert.Same(abas.Terminais[0], abas.EmExecucaoDaSessao(Sessao.ToUpperInvariant()));
        abas.Terminais[0].Estado = EstadoTerminal.EmExecucao;
        Assert.Same(abas.Terminais[0], abas.EmExecucaoDaSessao(Sessao));
        abas.Selecionar(abas.Terminais[0]);
        Assert.Same(abas.Terminais[0], abas.Selecionado);
        Assert.Equal(2, abas.Terminais.Count);
    }

    [Fact]
    public void Abrir_sessao_que_ja_esta_em_execucao_so_mostra_a_aba()
    {
        var abas = Com(Comando("A", Sessao), Comando("B"));
        abas.Abrir(Comando("de novo", Sessao));
        Assert.Equal(["A", "B"], Titulos(abas));
        Assert.Same(abas.Terminais[0], abas.Selecionado);
    }

    [Theory]
    [InlineData(EstadoTerminal.Encerrado)]
    [InlineData(EstadoTerminal.NaoIniciou)]
    public void Retomar_sessao_com_a_aba_parada_ocupa_o_lugar_dela(EstadoTerminal estado)
    {
        var abas = Com(Comando("A"), Comando("velha", Sessao), Comando("C"));
        var velha = abas.Terminais[1];
        velha.Estado = estado;
        var encerramentos = 0;
        velha.EncerramentoPedido += (_, _) => encerramentos++;
        Assert.Null(abas.EmExecucaoDaSessao(Sessao));

        abas.Abrir(Comando("nova", Sessao));

        Assert.Equal(["A", "nova", "C"], Titulos(abas));
        Assert.Same(abas.Terminais[1], abas.Selecionado);
        Assert.False(velha.Selecionado);
        Assert.Equal(1, encerramentos);
    }

    [Fact]
    public void Duas_sessoes_novas_do_codex_ganham_duas_abas()
    {
        var abas = Com(Comando("Codex · App"));
        abas.Terminais[0].Estado = EstadoTerminal.Encerrado;
        abas.Abrir(Comando("Codex · App"));
        Assert.Equal(2, abas.Terminais.Count);
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(1, "A")]
    [InlineData(2, "B")]
    public void Fechar_a_aba_a_mostra_mostra_a_da_esquerda(int posicao, string? esperado)
    {
        var abas = Com(Comando("A"), Comando("B"), Comando("C"));
        var fechada = abas.Terminais[posicao];
        var pediu = false;
        fechada.EncerramentoPedido += (_, _) => pediu = true;
        abas.Selecionar(fechada);

        abas.Fechar(fechada);

        Assert.True(pediu);
        Assert.DoesNotContain(fechada, abas.Terminais);
        Assert.Equal(esperado, abas.Selecionado?.Titulo);
    }

    [Fact]
    public void Fechar_outra_aba_nao_muda_a_que_esta_a_mostra()
    {
        var abas = Com(Comando("A"), Comando("B"));
        abas.Fechar(abas.Terminais[0]);
        Assert.Equal("B", abas.Selecionado?.Titulo);
    }

    [Fact]
    public void Fechar_aba_que_ja_saiu_nao_faz_nada()
    {
        var abas = Com(Comando("A"), Comando("B"));
        var fechada = abas.Terminais[0];
        abas.Fechar(fechada);
        abas.Fechar(fechada);
        abas.Selecionar(fechada);
        Assert.Equal(["B"], Titulos(abas));
        Assert.Equal("B", abas.Selecionado?.Titulo);
    }

    [Fact]
    public void Seguinte_e_anterior_dao_a_volta_passando_por_trabalho()
    {
        var abas = Com(Comando("A"), Comando("B"));
        abas.MostrarPainel();
        string[] Percorrer(Action passo) => [.. Enumerable.Range(0, 3).Select(_ => { passo(); return abas.Selecionado?.Titulo ?? "Trabalho"; })];

        Assert.Equal(["A", "B", "Trabalho"], Percorrer(abas.Seguinte));
        Assert.Equal(["B", "A", "Trabalho"], Percorrer(abas.Anterior));
    }

    [Fact]
    public void Conta_so_os_terminais_em_execucao()
    {
        var abas = Com(Comando("A"), Comando("B"), Comando("C"), Comando("D"));
        abas.Terminais[1].Estado = EstadoTerminal.EmExecucao;
        abas.Terminais[2].Estado = EstadoTerminal.Encerrado;
        abas.Terminais[3].Estado = EstadoTerminal.NaoIniciou;
        Assert.Equal(2, abas.QuantidadeEmExecucao);
        Assert.True(abas.Terminais[2].Encerrada);
        Assert.False(abas.Terminais[3].Encerrada);
    }

    [Fact]
    public void Encerrar_todos_avisa_cada_terminal()
    {
        var abas = Com(Comando("A"), Comando("B"));
        var avisados = new List<string>();
        foreach (var terminal in abas.Terminais) terminal.EncerramentoPedido += (t, _) => avisados.Add(((TerminalAberto)t!).Titulo);
        abas.EncerrarTodos();
        Assert.Equal(["A", "B"], avisados);
    }

    [Fact]
    public void Fechar_encerra_o_agente_no_container_pelo_id_de_abertura()
    {
        const string lancamento = "11111111-2222-3333-4444-555555555555";
        var processos = new ProcessosFalso();
        var abas = new AbasDeTerminal(processos);
        abas.Abrir(Comando("Codex", lancamento));
        abas.TrocarSessao(lancamento, Sessao);
        abas.Fechar(abas.Terminais[0]);
        Assert.True(Espera.Ate(() => processos.Chamadas.Count == 1, TimeSpan.FromSeconds(5)));
        Assert.Equal(("docker", $"exec --detach datapilot-agente /opt/painel/encerrar.sh {lancamento}"), (processos.Chamadas[0].Executavel, processos.Chamadas[0].Argumentos));
    }

    [Fact]
    public void Encerrar_todos_avisa_o_container_uma_vez_so_com_os_ativos()
    {
        var processos = new ProcessosFalso();
        var abas = new AbasDeTerminal(processos);
        foreach (var id in new[] { "a", "b", "c" }) abas.Abrir(Comando(id, id));
        abas.Terminais[1].Estado = EstadoTerminal.Encerrado;
        abas.EncerrarTodos();
        Assert.EndsWith("encerrar.sh a c", Assert.Single(processos.Chamadas).Argumentos);
    }

    [Fact]
    public void Falha_do_docker_nao_impede_fechar()
    {
        var abas = new AbasDeTerminal(new ProcessosFalso(() => throw new TimeoutException()));
        abas.Abrir(Comando("A", Sessao));
        abas.EncerrarTodos();
    }

    [Fact]
    public void Troca_de_chave_faz_retomar_a_sessao_mostrar_a_aba_do_lancamento()
    {
        const string lancamento = "11111111-2222-3333-4444-555555555555";
        var abas = Com(Comando("Codex", lancamento), Comando("B"));
        abas.TrocarSessao(lancamento.ToUpperInvariant(), Sessao);
        Assert.Equal(Sessao, abas.Terminais[0].SessaoId);
        Assert.Null(abas.EmExecucaoDaSessao(lancamento));
        abas.Abrir(Comando("Retomar", Sessao));
        Assert.Equal(["Codex", "B"], Titulos(abas));
        Assert.Same(abas.Terminais[0], abas.Selecionado);
    }

    [Fact]
    public void Abas_com_terminal_ativo_mudam_ao_abrir_ao_fim_do_processo_e_ao_fechar()
    {
        var abas = new AbasDeTerminal(new ProcessosFalso());
        var mudancas = 0;
        abas.Mudou += (_, _) => mudancas++;

        abas.Abrir(Comando("A", Sessao));
        abas.Abrir(Comando("B", "outra"));
        abas.Abrir(Comando("Sem sessao"));
        Assert.Equal([Sessao, "outra"], abas.SessoesEmExecucao().Order());
        Assert.Contains(Sessao.ToUpperInvariant(), abas.SessoesEmExecucao());

        abas.Terminais[1].Estado = EstadoTerminal.Encerrado;
        Assert.Equal([Sessao], abas.SessoesEmExecucao());

        abas.Fechar(abas.Terminais[0]);
        Assert.Empty(abas.SessoesEmExecucao());
        Assert.Equal(5, mudancas);
    }

    [Fact]
    public void Duas_abas_de_codex_novo_com_lancamentos_diferentes_continuam_separadas()
    {
        var abas = Com(Comando("Codex 1", "11111111-0000-0000-0000-000000000001"), Comando("Codex 2", "11111111-0000-0000-0000-000000000002"));
        Assert.Equal(["Codex 1", "Codex 2"], Titulos(abas));
        Assert.Equal(2, abas.SessoesEmExecucao().Count);
    }

    [Fact]
    public void Contagem_so_considera_os_terminais_em_execucao()
    {
        Assert.Equal("Nenhum terminal aberto", new AbasDeTerminal(new ProcessosFalso()).TextoContagem);
        var abas = Com(Comando("A"));
        Assert.Equal("1 terminal aberto", abas.TextoContagem);
        abas.Abrir(Comando("B"));
        abas.Abrir(Comando("C"));
        abas.Terminais[2].Estado = EstadoTerminal.Encerrado;
        Assert.Equal("2 terminais abertos", abas.TextoContagem);
    }

    [Fact]
    public void Contagem_avisa_ao_abrir_encerrar_e_fechar()
    {
        var abas = new AbasDeTerminal(new ProcessosFalso());
        var vistos = new List<string>();
        abas.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(AbasDeTerminal.TextoContagem)) vistos.Add(abas.TextoContagem); };
        abas.Abrir(Comando("A"));
        abas.Terminais[0].Estado = EstadoTerminal.Encerrado;
        abas.Fechar(abas.Terminais[0]);
        Assert.Equal(["1 terminal aberto", "Nenhum terminal aberto", "Nenhum terminal aberto"], vistos);
    }
}
