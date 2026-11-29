using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Core;
using DataPilot.Wpf.Features.Painel.Visao;

namespace DataPilot.Wpf.Features.Painel.Itens;

public sealed partial class SessaoItem : ObservableObject
{
    public string SessionId { get; }

    [ObservableProperty] private string _agente = "";
    [ObservableProperty] private string _pasta = "";
    [ObservableProperty] private string _rotulo = "";
    [ObservableProperty] private string _dica = "";
    [ObservableProperty] private string _statusTexto = "";
    [ObservableProperty] private string _tempo = "";
    [ObservableProperty] private NivelSinal _nivel;

    [ObservableProperty] private bool _emSessoes;
    [ObservableProperty] private bool _podeRetomar;
    [ObservableProperty] private bool _podeVincular;
    [ObservableProperty] private string _motivo = "";
    [ObservableProperty] private bool _mostrarMotivo;

    public StatusExibido Status { get; private set; }
    public SessaoRegistrada? Registrada { get; private set; }

    public Sessao? Lida { get; private set; }

    public Agente AgenteDaSessao { get; private set; }

    public IRelayCommand RetomarCommand { get; }
    public IRelayCommand ExcluirCommand { get; }
    public IRelayCommand VincularCommand { get; }

    private readonly PainelViewModel _painel;

    internal SessaoItem(string sessionId, PainelViewModel painel)
    {
        SessionId = sessionId;
        _painel = painel;
        RetomarCommand = new AsyncRelayCommand(() => _painel.Retomar(this));
        ExcluirCommand = new RelayCommand(() => _painel.ExcluirSessao(this));
        VincularCommand = new RelayCommand(() => _painel.VincularSessao(this));
    }

    public void Atualizar(SessaoNaVisao v, bool emSessoes)
    {
        var r = v.Registrada;
        Registrada = r;
        Lida = v.Lida;
        AgenteDaSessao = r.Agente;
        EmSessoes = emSessoes;
        PodeRetomar = true;
        PodeVincular = true;
        Motivo = "";
        MostrarMotivo = false;
        Aplicar(v.Status, v.Tempo, TextoExibicao.NomePasta(r.Pasta), r.Agente);
        Rotulo = r.Rotulo is null ? "" : TextoExibicao.Limpar(r.Rotulo);
        Dica = $"Status: {StatusTexto}\n" + (v.Lida is null ? "" : $"{TextoExibicao.Limpar(v.Lida.Cwd)}\n") + $"Sessão: {TextoExibicao.Limpar(r.SessionId)}\nRetomar abre em: {r.Pasta}";
    }

    public void AtualizarNaoRegistrada(SessaoExibida e)
    {
        Registrada = null;
        Lida = e.Sessao;
        AgenteDaSessao = e.Sessao.Agente;
        EmSessoes = true;
        var s = e.Sessao;
        var pode = PedidoVinculo.Criar(s).Ok;
        PodeRetomar = pode;
        PodeVincular = pode;
        Motivo = pode ? "" : RegrasVinculo.MotivoIdentificadorInvalido;
        MostrarMotivo = !pode;
        Aplicar(e.Status, e.Tempo, TextoExibicao.NomePasta(s.Cwd), s.Agente);
        Rotulo = "";
        Dica = $"Status: {StatusTexto}\n{TextoExibicao.Limpar(s.Cwd)}\nSessão: {TextoExibicao.Limpar(s.SessionId)}"
            + (pode ? "" : $"\n{Motivo}");
    }

    private void Aplicar(StatusExibido status, string tempo, string pasta, Agente agente)
    {
        Status = status;
        Agente = Agentes.Nome(agente);
        Pasta = pasta;
        StatusTexto = RegrasExibicao.Texto(status);
        Tempo = tempo.Length == 0 ? "—" : tempo;
        Nivel = Sinal.De(status);
    }
}
