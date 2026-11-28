using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Core.Display;
using DataPilot.Core.Linking;
using DataPilot.Core.Validation;
using DataPilot.Wpf.Compartilhado;

namespace DataPilot.Wpf.Features.VincularSessao;

/// <summary>"Vincular a um trabalho": escolhe o trabalho, o repositório e um rótulo para uma sessão.</summary>
public sealed partial class VincularSessaoViewModel : DialogoViewModel
{
    private readonly VincularSessaoService _service;
    private readonly TimeProvider _relogio;
    private readonly PedidoVinculo _pedido;
    private readonly string _pastaDeTrabalho;

    [ObservableProperty] private OpcaoDemandaVinculo? _demanda;
    [ObservableProperty] private IReadOnlyList<string> _repositorios = [];

    [ObservableProperty]
    [CustomValidation(typeof(VincularSessaoViewModel), nameof(ValidarRepositorio))]
    private string _repositorio = "";

    [ObservableProperty]
    [CustomValidation(typeof(VincularSessaoViewModel), nameof(ValidarRotulo))]
    private string _rotulo = "";

    public VincularSessaoViewModel(VincularSessaoService service, TimeProvider relogio, PedidoVinculo pedido,
        string pastaDeTrabalho, string descricao, IReadOnlyList<OpcaoDemandaVinculo> demandas)
    {
        _service = service;
        _relogio = relogio;
        _pedido = pedido;
        _pastaDeTrabalho = pastaDeTrabalho;
        Descricao = descricao;
        Demandas = demandas;
        // Pré-seleção: o primeiro trabalho com repositório de mesmo nome que a pasta da sessão.
        Demanda = demandas.FirstOrDefault(d => d.RepositorioSugerido is not null) ?? demandas.FirstOrDefault();
    }

    public string Descricao { get; }

    public IReadOnlyList<OpcaoDemandaVinculo> Demandas { get; }

    partial void OnDemandaChanged(OpcaoDemandaVinculo? value)
    {
        if (value is null) return;
        Repositorios = value.Repositorios;
        Repositorio = value.RepositorioSugerido ?? (value.Repositorios.Count > 0 ? value.Repositorios[0] : "");
        ClearErrors();
        ErroGeral = "";
    }

    public static ValidationResult? ValidarRepositorio(string repositorio)
        => ValidadorEntrada.RepositorioValido(repositorio.Trim())
            ? ValidationResult.Success
            : new ValidationResult(ValidadorEntrada.MensagemRepositorio);

    public static ValidationResult? ValidarRotulo(string rotulo)
        => string.IsNullOrWhiteSpace(rotulo) || ValidadorEntrada.RotuloValido(rotulo.Trim())
            ? ValidationResult.Success
            : new ValidationResult(ValidadorEntrada.MensagemRotulo);

    [RelayCommand]
    private void Salvar()
    {
        if (Demanda is null) return;
        ErroGeral = "";
        ValidateAllProperties();
        if (HasErrors) return;

        var repositorio = Repositorio.Trim();
        // Sem a confirmação, o diálogo continua aberto.
        if (RegrasVinculo.AvisarPastaDivergente(_pastaDeTrabalho, repositorio)
            && !Dialogos.Confirmar("Vincular mesmo assim?",
                $"A pasta de trabalho desta sessão termina em \"{TextoExibicao.NomePasta(_pastaDeTrabalho)}\", mas o repositório escolhido é \"{repositorio}\". "
                + "Ao retomar, o agente pode não encontrar a conversa.", "Vincular"))
            return;

        var rotulo = string.IsNullOrWhiteSpace(Rotulo) ? null : Rotulo.Trim();
        var r = _service.Vincular(_pedido, Demanda.Id, repositorio, rotulo, _relogio.GetUtcNow());
        if (!r.Ok)
        {
            ErroGeral = r.Erro;
            return;
        }
        Concluir();
    }
}
