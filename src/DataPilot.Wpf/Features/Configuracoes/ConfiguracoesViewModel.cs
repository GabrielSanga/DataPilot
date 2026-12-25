using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Core;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.Ambiente;

namespace DataPilot.Wpf.Features.Configuracoes;

public sealed partial class ConfiguracoesViewModel : DialogoViewModel
{
    private readonly AcessoTfs? _acessoTfs;

    public string PastaSessoes { get; }
    public string ArquivoTrabalhos { get; }

    // Sem o instalador, o ambiente é montado à mão e não há o que salvar por aqui.
    public bool PodeSalvar => _acessoTfs is not null;

    public ConfiguracoesViewModel(string pastaSessoes, string arquivoTrabalhos, AcessoTfs? acessoTfs)
    {
        _acessoTfs = acessoTfs;
        PastaSessoes = pastaSessoes;
        ArquivoTrabalhos = arquivoTrabalhos;

        var tfs = acessoTfs?.Carregar();
        _endereco = tfs?.Endereco ?? "";
        _colecao = tfs?.Colecao ?? "";
        _usuario = tfs?.Usuario ?? "";
        SenhaGravada = acessoTfs?.TemSenha ?? false;
    }

    [ObservableProperty]
    [CustomValidation(typeof(ConfiguracoesViewModel), nameof(ValidarEndereco))]
    private string _endereco;

    [ObservableProperty]
    [CustomValidation(typeof(ConfiguracoesViewModel), nameof(ValidarColecao))]
    private string _colecao;

    [ObservableProperty]
    [CustomValidation(typeof(ConfiguracoesViewModel), nameof(ValidarUsuario))]
    private string _usuario;

    // A senha gravada nunca volta para a tela; em branco, continua a mesma.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MantemSenhaGravada))]
    private string _senha = "";
    public bool SenhaGravada { get; }
    public bool MantemSenhaGravada => SenhaGravada && Senha.Length == 0;

    [ObservableProperty] private string _erroSenha = "";

    public static ValidationResult? ValidarEndereco(string endereco) => Validar(ValidadorEntrada.EnderecoTfsValido(endereco.Trim()), ValidadorEntrada.MensagemEnderecoTfs);
    public static ValidationResult? ValidarColecao(string colecao) => Validar(ValidadorEntrada.ColecaoTfsValida(colecao.Trim()), ValidadorEntrada.MensagemColecaoTfs);
    public static ValidationResult? ValidarUsuario(string usuario) => Validar(ValidadorEntrada.UsuarioTfsValido(usuario.Trim()), ValidadorEntrada.MensagemUsuarioTfs);

    private static ValidationResult? Validar(bool valido, string mensagem) => valido ? ValidationResult.Success : new ValidationResult(mensagem);

    [RelayCommand(CanExecute = nameof(PodeSalvar))]
    private void Salvar()
    {
        ErroGeral = "";
        ValidateAllProperties();

        ErroSenha = MantemSenhaGravada || ValidadorEntrada.SenhaTfsValida(Senha) ? "" : ValidadorEntrada.MensagemSenhaTfs;
        if (HasErrors || ErroSenha.Length > 0) return;

        var salvou = _acessoTfs!.Salvar(new ConfiguracaoTfs(Endereco.Trim(), Colecao.Trim(), Usuario.Trim()), MantemSenhaGravada ? null : Senha);
        if (!salvou.Ok)
        {
            ErroGeral = salvou.Erro;
            return;
        }
        Concluir();
    }
}
