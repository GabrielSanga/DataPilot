using System.Diagnostics.CodeAnalysis;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Core;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.AbrirSessao;
using DataPilot.Wpf.Features.Ambiente;
using DataPilot.Wpf.Features.Atualizacao;
using DataPilot.Wpf.Features.Configuracoes;
using DataPilot.Wpf.Features.Terminais;
using DataPilot.Wpf.Painel.LinhaDeSessao;
using DataPilot.Wpf.Painel.Sessoes;
using DataPilot.Wpf.Painel.Trabalhos;
using DataPilot.Wpf.Painel.Visao;

namespace DataPilot.Wpf.Painel;

public sealed partial class PainelViewModel : ObservableObject, IDisposable
{
    public DadosDoPainel Dados { get; }
    public AbasDeTerminal Abas { get; }
    public SessoesViewModel Sessoes { get; }
    public TrabalhosViewModel Trabalhos { get; }

    public PainelViewModel(string pasta, Dispatcher dispatcher, ArquivoDeDados arquivo, IProcessos processos, string raiz, IAtualizador atualizador, PreparadorDoAmbiente? ambiente = null)
    {
        _atualizador = atualizador;
        _ambiente = ambiente;

        Abas = new AbasDeTerminal(processos);
        Dados = new DadosDoPainel(pasta, dispatcher, arquivo, Abas);
        Dados.Mudou += (_, _) => Atualizar();

        var acoes = new AcoesDeSessao(Dados, processos, Abas, raiz, dispatcher);

        Sessoes = new SessoesViewModel(Dados, acoes);
        Trabalhos = new TrabalhosViewModel(Dados, acoes);
    }

    public void Iniciar()
    {
        Dados.Iniciar();
        if (PainelInstalado) _ = PrepararAmbiente(_ambiente.Subir);
        _ = ProcurarAtualizacao();
    }

    private readonly PreparadorDoAmbiente? _ambiente;
    // Compilado e aberto direto da pasta, sem o instalador, o ambiente é montado à mão com as imagens locais.
    [MemberNotNullWhen(true, nameof(_ambiente))]
    private bool PainelInstalado => _ambiente is not null;
    [ObservableProperty]
    private string _textoAmbiente = "";

    private async Task PrepararAmbiente(Func<Resultado> preparar)
    {
        TextoAmbiente = "Preparando o ambiente...";
        var resultado = await Task.Run(preparar);
        TextoAmbiente = "";

        if (!resultado.Ok) Dados.MostrarErro(resultado.Erro);
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TituloSecao), nameof(IconeSecao), nameof(MostrandoSessoes), nameof(MostrandoTrabalhos), nameof(MostrandoEmBreve))]
    private Secao _secao = Secao.Sessoes;
    public string TituloSecao => Secao switch { Secao.Sessoes => "Sessões", Secao.Trabalhos => "Trabalhos", Secao.Agentes => "Agentes", Secao.Workflows => "Workflows", Secao.Execucoes => "Execuções", _ => "" };
    public string IconeSecao => Secao switch { Secao.Sessoes => "\uE8BD", Secao.Trabalhos => "\uE821", Secao.Agentes => "\uE99A", Secao.Workflows => "\uE9D5", Secao.Execucoes => "\uE768", _ => "" };
    public bool MostrandoSessoes => Secao == Secao.Sessoes;
    public bool MostrandoTrabalhos => Secao == Secao.Trabalhos;
    public bool MostrandoEmBreve => Secao is Secao.Agentes or Secao.Workflows or Secao.Execucoes;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoMenu))]
    private bool _menuExpandido = true;
    public string TextoMenu => MenuExpandido ? "Retrair menu" : "Expandir menu";

    private static readonly string VersaoAtual = typeof(App).Assembly.GetName().Version!.ToString(3);
    private readonly IAtualizador _atualizador;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemAtualizacao), nameof(TituloAtualizacao), nameof(TextoAtualizacao))]
    private VersaoNova? _versaoNova;
    public bool TemAtualizacao => VersaoNova is not null;
    public string TituloAtualizacao => VersaoNova is null ? $"DataPilot {VersaoAtual}" : "Atualização disponível";
    public string TextoAtualizacao => VersaoNova is null ? "Nenhuma atualização encontrada." : $"Versão {VersaoNova.Numero}";

    private async Task ProcurarAtualizacao() => VersaoNova = await _atualizador.Baixar();

    [RelayCommand]
    private void ReiniciarParaAtualizar()
    {
        if (Abas.ConfirmarFechamento()) _atualizador.Reiniciar();
    }



    [RelayCommand]
    private void MostrarSecao(Secao secao)
    {
        Secao = secao;
        Trabalhos.VoltarParaLista();
        Abas.MostrarPainel();
    }

    [RelayCommand]
    private void AlternarMenu() => MenuExpandido = !MenuExpandido;

    [RelayCommand]
    private void AbrirConfiguracoes()
    {
        var salvou = Dialogos.Mostrar(new ConfiguracoesWindow(new ConfiguracoesViewModel(Dados.PastaSessoes, Dados.Arquivo.Caminho, _ambiente?.AcessoTfs)));
        if (salvou && PainelInstalado) _ = PrepararAmbiente(_ambiente.AplicarConfiguracoes);
    }

    private void Atualizar()
    {
        if (Dados.Retrato is not { } retrato) return;

        var visao = VisaoAgrupada.Montar(Dados.Estado.Demandas, retrato.Sessoes, Trabalhos.MostrarArquivadas, Sessoes.MostrarAntigas, TimeProvider.System, Dados.Estado.Excluidas, Abas.SessoesEmExecucao());
        Trabalhos.Atualizar(visao.Demandas);
        Sessoes.Atualizar(visao.Sessoes);
    }

    public void Dispose() => Dados.Dispose();
}

public enum Secao { Sessoes, Trabalhos, Agentes, Workflows, Execucoes }
