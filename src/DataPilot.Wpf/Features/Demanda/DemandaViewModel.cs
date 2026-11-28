using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Core.Validation;
using DataPilot.Wpf.Compartilhado;

namespace DataPilot.Wpf.Features.Demanda;

using Demanda = Core.Models.Demanda;

/// <summary>Criar (sem trabalho atual) ou editar um trabalho, só pelo título.</summary>
public sealed partial class DemandaViewModel : DialogoViewModel
{
    private readonly DemandaService _service;
    private readonly TimeProvider _relogio;
    private readonly Demanda? _atual;

    [ObservableProperty]
    [CustomValidation(typeof(DemandaViewModel), nameof(ValidarTitulo))]
    private string _titulo;

    public DemandaViewModel(DemandaService service, TimeProvider relogio, Demanda? atual = null)
    {
        _service = service;
        _relogio = relogio;
        _atual = atual;
        _titulo = atual?.Titulo ?? "";
    }

    public string TituloJanela => _atual is null ? "Novo trabalho" : "Editar trabalho";

    public string Acao => _atual is null ? "Criar trabalho" : "Salvar trabalho";

    /// <summary>Identificador do trabalho criado por este diálogo; nulo até criar, e sempre nulo na edição.</summary>
    public string? IdCriado { get; private set; }

    public static ValidationResult? ValidarTitulo(string titulo)
        => ValidadorEntrada.TituloValido(titulo.Trim())
            ? ValidationResult.Success
            : new ValidationResult(ValidadorEntrada.MensagemTitulo);

    [RelayCommand]
    private void Salvar()
    {
        ErroGeral = "";
        ValidateAllProperties();
        if (HasErrors) return;

        var titulo = Titulo.Trim();
        if (_atual is null)
        {
            var criou = _service.Criar(titulo, _relogio.GetUtcNow());
            if (!criou.Ok)
            {
                ErroGeral = criou.Erro;
                return;
            }
            IdCriado = criou.Valor;
        }
        else
        {
            var editou = _service.Editar(_atual.Id, titulo);
            if (!editou.Ok)
            {
                ErroGeral = editou.Erro;
                return;
            }
        }
        Concluir();
    }
}
