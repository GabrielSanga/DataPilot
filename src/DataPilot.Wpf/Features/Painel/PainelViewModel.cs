using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows.Data;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Core.Display;
using DataPilot.Core.Linking;
using DataPilot.Core.Models;
using DataPilot.Core.Monitoring;
using DataPilot.Core.OpenSpec;
using DataPilot.Core.Persistence;
using DataPilot.Core.Validation;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.AbrirSessao;
using DataPilot.Wpf.Features.Painel.Itens;

namespace DataPilot.Wpf.Features.Painel;

public sealed partial class PainelViewModel : ObservableObject, IDisposable
{
    private readonly MonitorPasta _monitor;
    private readonly TimeProvider _relogio;
    private readonly Dispatcher _dispatcher;
    private readonly ArquivoDeDados _dados;
    private readonly string _pastaStatus;
    private readonly IProcessos _processos;
    private readonly LeitorTasks _leitorTasks;
    private RetratoPasta? _retrato;
    private EstadoDados _estadoDados = EstadoDados.Vazio;
    private readonly DemandaItem _sessoes;
    private readonly ICollectionView _vista;
    public ObservableCollection<DemandaItem> Demandas { get; } = [];
    public ICollectionView DemandasFiltradas => _vista;

    [ObservableProperty] private DemandaItem? _demandaSelecionada;
    [ObservableProperty] private string _filtroTexto = "";
    [ObservableProperty] private bool _pastaIndisponivel;
    [ObservableProperty] private string _aviso = "";
    [ObservableProperty] private bool _mostrarAntigas;
    [ObservableProperty] private bool _mostrarArquivadas;
    [ObservableProperty] private bool _semDemandas;
    [ObservableProperty] private bool _dadosDisponiveis = true;
    [ObservableProperty] private string _avisoDados = "";
    [ObservableProperty] private NivelSinal _alertaNivel = NivelSinal.Neutro;
    [ObservableProperty] private string _alertaTexto = "Carregando…";
    [ObservableProperty] private string _contagemAtencao = "";
    [ObservableProperty] private string _contagemAguardando = "";
    [ObservableProperty] private string _contagemExecutando = "";
    [ObservableProperty] private string _mensagem = "";
    [ObservableProperty] private bool _mensagemEhErro;
    [ObservableProperty] private bool _temMensagem;

    public PainelViewModel(string pasta, TimeProvider relogio, Dispatcher dispatcher, ArquivoDeDados dados, IProcessos processos, LeitorTasks leitorTasks)
    {
        _leitorTasks = leitorTasks;
        _relogio = relogio;
        _dispatcher = dispatcher;
        _dados = dados;
        _processos = processos;
        _sessoes = new DemandaItem(DemandaItem.ChaveSessoes, true, this);
        _vista = CollectionViewSource.GetDefaultView(Demandas);
        _vista.Filter = CasaComFiltro;
        _pastaStatus = pasta;
        _monitor = new MonitorPasta(pasta);
        Aviso = $"Pasta de status indisponível: {TextoExibicao.Limpar(pasta)}";
        _monitor.RetratoAtualizado += r => _dispatcher.BeginInvoke(() => Receber(r));
        RecarregarDados();
    }

    public void Iniciar() => _monitor.Iniciar();


    partial void OnDemandaSelecionadaChanged(DemandaItem? value) => AtualizarProgresso();

    private bool CasaComFiltro(object o) => o is not DemandaItem { Demanda: { } demanda } || FiltroDemandas.Casa(demanda, FiltroTexto);

    partial void OnFiltroTextoChanged(string value) => AtualizarFiltro();

    private void AtualizarFiltro()
    {
        _vista.Refresh();
        OnPropertyChanged(nameof(DemandaSelecionada));
    }

    // -------------------- OPENSPEC -------------------------- \\

    private void AtualizarProgresso()
    {
        if (DemandaSelecionada is not { Demanda: { } demanda } item) return;
        item.AplicarProgresso(_leitorTasks.LerRepositorios(demanda.Repositorios));
    }

    partial void OnMostrarAntigasChanged(bool value) => Aplicar();

    partial void OnMostrarArquivadasChanged(bool value) => Aplicar();

    // -------------------- DADOS PAINEL ---------------------\\

    private void RecarregarDados()
    {
        _estadoDados = _dados.Carregar();
        DadosDisponiveis = _estadoDados.Disponivel;
        AvisoDados = _estadoDados.Disponivel ? ""
            : $"Dados do painel indisponíveis: {TextoExibicao.Limpar(_dados.Caminho)} ({TextoExibicao.Limpar(_estadoDados.Erro ?? "")}). "
              + "O arquivo não foi alterado; criar e alterar trabalhos, abrir e retomar estão desabilitados.";
    }

    /// <summary>Relê o arquivo de dados e monta a tela de novo.</summary>
    internal void Recarregar()
    {
        RecarregarDados();
        Aplicar();
    }

    /// <summary>Relê a tela depois de uma operação e, se ela foi recusada, mostra o motivo.</summary>
    private void Concluir(Resultado resultado)
    {
        Recarregar();
        if (!resultado.Ok) MostrarErro(resultado.Erro);
    }

    private void SelecionarPorChave(string chave) => DemandaSelecionada = Demandas.FirstOrDefault(d => d.Chave == chave);

    private static string Chave(string demandaId) => demandaId.ToLowerInvariant();

    // --------------------- SESSÕES -------------------------- \

    internal void ExcluirSessao(SessaoItem item)
    {
        if (!DadosDisponiveis) return;
        if (!Dialogos.Confirmar("Excluir esta sessão?",
                "A conversa não é apagada, mas a sessão some do painel e não volta a aparecer.", "Excluir sessão"))
            return;

        var r = _dados.ExcluirSessao(item.AgenteDaSessao, item.SessionId, _relogio.GetUtcNow());
        Recarregar();
        if (!r.Ok) MostrarErro(r.Erro);
    }

    private bool LancamentoExiste(string id)
        => _estadoDados.Demandas.SelectMany(d => d.Repositorios).SelectMany(x => x.Lancamentos)
            .Any(l => string.Equals(l.Id, id, StringComparison.OrdinalIgnoreCase));

    internal void CancelarLancamento(LancamentoItem item)
    {
        if (!DadosDisponiveis) return;
        var r = _dados.DesfazerLancamento(item.Id);
        Recarregar();
        // Só é erro se o lançamento continua no arquivo, ou seja, se a gravação falhou.
        if (!r.Ok && LancamentoExiste(item.Id)) MostrarErro(r.Erro);
    }

    // -------------------- MENSAGENS ----------------------- \\

    internal void MostrarErro(string mensagem)
    {
        Mensagem = mensagem;
        MensagemEhErro = true;
        TemMensagem = true;
    }

    private void MostrarInformacao(string mensagem)
    {
        Mensagem = mensagem;
        MensagemEhErro = false;
        TemMensagem = true;
    }

    [RelayCommand]
    private void FecharMensagem()
    {
        TemMensagem = false;
        Mensagem = "";
    }

    // -------------------- TELA ------------------------------- \\

    private void Receber(RetratoPasta retrato)
    {
        _retrato = retrato;
        RecarregarDados();
        // Sessões que correspondem a um lançamento pendente entram no card antes de a tela ser montada.
        if (retrato.Disponivel && VinculoAutomatico.Aplicar(_dados, _estadoDados, retrato.Sessoes, _relogio) > 0)
            RecarregarDados();
        Aplicar();
    }

    private void Aplicar()
    {
        if (_retrato is null) return;
        PastaIndisponivel = !_retrato.Disponivel;

        var visao = VisaoAgrupada.Montar(_estadoDados.Demandas, _retrato.Sessoes, MostrarArquivadas, MostrarAntigas, _relogio, _estadoDados.Excluidas);
        AplicarAlerta(visao.ResumoCabecalho, _retrato.Disponivel);
        SemDemandas = visao.Demandas.Count == 0;

        // Tudo é atualizado no lugar, por chave: o item selecionado e a rolagem não se perdem
        // quando um status muda ou quando a ordem dos trabalhos muda.
        var linhas = visao.Demandas.Select(d => (Chave: Chave(d.Demanda.Id), Dado: (DemandaNaVisao?)d)).ToList();
        linhas.Add((DemandaItem.ChaveSessoes, null));

        SincronizacaoColecao.Sincronizar(Demandas, linhas,
            d => d.Chave, l => l.Chave,
            l => l.Dado is null ? _sessoes : new DemandaItem(l.Chave, false, this),
            (item, l) =>
            {
                if (l.Dado is { } d) item.Atualizar(d);
                else item.AtualizarSessoes(visao.Sessoes);
            });

        AtualizarProgresso();
        // Com filtro ativo, o texto dos trabalhos pode ter mudado o que casa; a seleção é reafirmada na lista.
        if (FiltroTexto.Length > 0) _vista.Refresh();
        OnPropertyChanged(nameof(DemandaSelecionada));
    }

    private void AplicarAlerta(ResumoCabecalho resumo, bool disponivel)
    {
        if (!disponivel)
        {
            AlertaNivel = NivelSinal.Neutro;
            AlertaTexto = "";
            ContagemAtencao = "";
            ContagemAguardando = "";
            ContagemExecutando = "";
            return;
        }
        AlertaNivel = Sinal.De(resumo.StatusDestacado);
        AlertaTexto = resumo.TextoAlerta;
        // "aguardando você" aparece ao lado só quando o alerta é outro status (senão repetiria o alerta).
        ContagemAtencao = resumo.PrecisaAtencao > 0 ? resumo.TextoPrecisaAtencao : "";
        ContagemAguardando = resumo.Aguardando > 0 ? resumo.TextoAguardando : "";
        ContagemExecutando = resumo.Executando > 0 ? resumo.TextoExecutando : "";
    }

    public void Dispose() => _monitor.Dispose();
}
