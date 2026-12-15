using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Core;
using DataPilot.Wpf.Compartilhado;

namespace DataPilot.Wpf.Features.AbrirSessao;

public sealed partial class NovaSessaoViewModel : DialogoViewModel
{
    [ObservableProperty] private bool _codex;

    [ObservableProperty]
    [CustomValidation(typeof(NovaSessaoViewModel), nameof(ValidarRotulo))]
    private string _rotulo = "";

    public Agente Agente => Codex ? Agente.Codex : Agente.Claude;

    public string RotuloEscolhido => Rotulo.Trim();

    public static ValidationResult? ValidarRotulo(string rotulo) => string.IsNullOrWhiteSpace(rotulo) ? new ValidationResult("Informe um rótulo para diferenciar a sessão.") : ValidadorEntrada.RotuloValido(rotulo.Trim()) ? ValidationResult.Success : new ValidationResult(ValidadorEntrada.MensagemRotulo);

    [RelayCommand]
    private void Confirmar()
    {
        ValidateAllProperties();
        if (!HasErrors) Concluir();
    }
}
