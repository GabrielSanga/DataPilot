using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Core;
using DataPilot.Wpf.Compartilhado;

namespace DataPilot.Wpf.Features.AbrirSessao;

/// <summary>Sem raiz dos fontes, o repositório já está definido (o do card) e o diálogo não pede a pasta.</summary>
public sealed partial class NovaSessaoViewModel(string? raiz = null) : DialogoViewModel
{
    [ObservableProperty]
    [CustomValidation(typeof(NovaSessaoViewModel), nameof(ValidarRotulo))]
    private string _rotulo = "";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(NovaSessaoViewModel), nameof(ValidarPasta))]
    private string _pasta = "";
    public bool PedePasta => raiz is not null;

    public IReadOnlyList<OpcaoDeAgente> Opcoes { get; } = [.. Agentes.Todos.Select((agente, i) => new OpcaoDeAgente(agente) { Escolhido = i == 0 })];

    public Agente Agente => Opcoes.First(o => o.Escolhido).Agente;

    public string RotuloEscolhido => Rotulo.Trim();

    /// <summary>Como é gravada: só o nome, se for filha direta da raiz; senão, o caminho completo.</summary>
    public string PastaEscolhida => EscolhaDePasta.Validar(raiz!, Pasta).Valor!;

    public static ValidationResult? ValidarRotulo(string rotulo) => string.IsNullOrWhiteSpace(rotulo) ? new ValidationResult("Informe um rótulo para diferenciar a sessão.") : ValidadorEntrada.RotuloValido(rotulo.Trim()) ? ValidationResult.Success : new ValidationResult(ValidadorEntrada.MensagemRotulo);

    public static ValidationResult? ValidarPasta(string pasta, ValidationContext contexto) => ((NovaSessaoViewModel)contexto.ObjectInstance).ErroDaPasta(pasta) is { } erro ? new ValidationResult(erro) : ValidationResult.Success;

    [RelayCommand]
    private void EscolherPasta()
    {
        if (Dialogos.EscolherPasta(raiz!) is { } caminho) Pasta = caminho;
    }

    [RelayCommand]
    private void Confirmar()
    {
        ValidateAllProperties();
        if (!HasErrors) Concluir();
    }

    private string? ErroDaPasta(string pasta) => raiz is null ? null : pasta.Length == 0 ? "Escolha a pasta do repositório." : EscolhaDePasta.Validar(raiz, pasta).Erro;
}
