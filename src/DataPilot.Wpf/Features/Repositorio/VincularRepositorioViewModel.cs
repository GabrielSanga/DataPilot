using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Wpf.Compartilhado;

namespace DataPilot.Wpf.Features.Repositorio;

public sealed partial class VincularRepositorioViewModel : DialogoViewModel
{
    private const string Nenhuma = "Nenhuma";

    private readonly RepositorioService _service;
    private readonly string _raiz;
    private readonly string _demandaId;
    private readonly string? _changeAtual;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SalvarCommand))]
    private string? _pasta;

    [ObservableProperty] private string _erroPasta = "";
    [ObservableProperty] private IReadOnlyList<string> _changes = [];
    [ObservableProperty] private string? _changeEscolhida;

    public VincularRepositorioViewModel(RepositorioService service, string raiz, string demandaId, string? pastaFixa = null, string? changeAtual = null)
    {
        _service = service;
        _raiz = raiz;
        _demandaId = demandaId;
        _changeAtual = changeAtual;
        PodeEscolher = pastaFixa is null;
        if (pastaFixa is not null) DefinirPasta(pastaFixa);
    }

    public bool PodeEscolher { get; }

    public string TituloJanela => PodeEscolher ? "Vincular repositório" : "Trocar change";

    public string Acao => PodeEscolher ? "Vincular" : "Trocar change";

    public event Action? PastaEscolhida;

    [RelayCommand]
    private void Escolher(Window dono) => EscolherPasta(dono);

    public bool EscolherPasta(Window dono)
    {
        var caminho = Dialogos.EscolherPasta(_raiz, dono);
        if (caminho is null) return false;

        var r = EscolhaDePasta.Validar(_raiz, caminho);
        if (r.Ok) DefinirPasta(r.Valor);
        else ErroPasta = r.Erro;
        PastaEscolhida?.Invoke();
        return true;
    }

    private void DefinirPasta(string pasta)
    {
        Pasta = pasta;
        ErroPasta = "";
        ErroGeral = "";

        var opcoes = new List<string>(ChangesDoRepositorio.Listar(_raiz, pasta));
        // Uma change já escolhida continua oferecida, mesmo que a pasta dela tenha mudado de lugar.
        if (_changeAtual is not null && !opcoes.Contains(_changeAtual, StringComparer.OrdinalIgnoreCase)) opcoes.Insert(0, _changeAtual);
        opcoes.Add(Nenhuma);
        Changes = opcoes;
        ChangeEscolhida = _changeAtual is null ? Nenhuma : opcoes.First(o => string.Equals(o, _changeAtual, StringComparison.OrdinalIgnoreCase));
    }

    private bool TemPasta => Pasta is not null;

    [RelayCommand(CanExecute = nameof(TemPasta))]
    private void Salvar()
    {
        ErroGeral = "";
        var change = ChangeEscolhida is null or Nenhuma ? null : ChangeEscolhida;
        var r = PodeEscolher ? _service.Vincular(_demandaId, Pasta!, change) : _service.TrocarChange(_demandaId, Pasta!, change);
        if (!r.Ok)
        {
            ErroGeral = r.Erro;
            return;
        }
        Concluir();
    }
}
