using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Core.Models;
using DataPilot.Core.Validation;
using DataPilot.Wpf.Compartilhado;

namespace DataPilot.Wpf.Features.AbrirSessao;

/// <summary>Pergunta o agente e o rótulo da sessão nova. Só devolve a escolha: quem abre a sessão é o painel.</summary>
public sealed partial class NovaSessaoViewModel : DialogoViewModel
{
    /// <summary>Falso é o Claude, a escolha inicial.</summary>
    [ObservableProperty] private bool _codex;

    [ObservableProperty]
    [CustomValidation(typeof(NovaSessaoViewModel), nameof(ValidarRotulo))]
    private string _rotulo = "";

    public Agente Agente => Codex ? Agente.Codex : Agente.Claude;

    /// <summary>O rótulo sem espaços nas pontas; nulo quando ficou em branco.</summary>
    public string? RotuloEscolhido => string.IsNullOrWhiteSpace(Rotulo) ? null : Rotulo.Trim();

    public static ValidationResult? ValidarRotulo(string rotulo)
        => string.IsNullOrWhiteSpace(rotulo) || ValidadorEntrada.RotuloValido(rotulo.Trim())
            ? ValidationResult.Success
            : new ValidationResult(ValidadorEntrada.MensagemRotulo);

    [RelayCommand]
    private void Confirmar()
    {
        ValidateAllProperties();
        if (!HasErrors) Concluir();
    }
}
