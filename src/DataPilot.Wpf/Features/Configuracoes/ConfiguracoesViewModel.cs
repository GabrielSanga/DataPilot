using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Core.Display;
using DataPilot.Core.Models;
using DataPilot.Core.Validation;
using DataPilot.Wpf.Compartilhado;

namespace DataPilot.Wpf.Features.Configuracoes;

using Configuracoes = Core.Models.Configuracoes;

/// <summary>Pasta de status (só leitura) e nome do container.</summary>
public sealed partial class ConfiguracoesViewModel : DialogoViewModel
{
    private readonly ConfiguracoesService _service;

    [ObservableProperty]
    [CustomValidation(typeof(ConfiguracoesViewModel), nameof(ValidarContainer))]
    private string _container;

    public ConfiguracoesViewModel(ConfiguracoesService service, string pastaStatus, EstadoDados estado)
    {
        _service = service;
        PastaStatus = pastaStatus;
        _container = estado.Configuracoes.Container;
        PodeSalvar = estado.Disponivel;
        if (!estado.Disponivel)
            ErroGeral = $"Não é possível salvar: o arquivo de dados está ilegível ({TextoExibicao.Limpar(estado.Erro)}).";
    }

    public string PastaStatus { get; }

    /// <summary>Falso quando o arquivo de dados está ilegível.</summary>
    public bool PodeSalvar { get; }

    public static ValidationResult? ValidarContainer(string container)
        => ValidadorEntrada.ContainerValido(container.Trim())
            ? ValidationResult.Success
            : new ValidationResult(ValidadorEntrada.MensagemContainer);

    [RelayCommand(CanExecute = nameof(PodeSalvar))]
    private void Salvar()
    {
        ErroGeral = "";
        ValidateAllProperties();
        if (HasErrors) return;

        var r = _service.Salvar(new Configuracoes(Container.Trim()));
        if (!r.Ok)
        {
            ErroGeral = r.Erro;
            return;
        }
        Concluir();
    }
}
