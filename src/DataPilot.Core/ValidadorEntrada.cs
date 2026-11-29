using System.Globalization;
using System.Text.RegularExpressions;

namespace DataPilot.Core;

public static partial class ValidadorEntrada
{
    public const int TamanhoMaximoRotulo = 40;
    public const int TamanhoMaximoIdDemanda = 30;
    public const int TamanhoMaximoTitulo = 80;
    public const int TamanhoMaximoOpenspecChange = 100;

    public const string MensagemRotulo = "Rótulo inválido: use até 40 caracteres, sem \";\" nem caracteres de controle.";
    public const string MensagemTitulo = "Título inválido: use de 1 a 80 caracteres, sem caracteres de controle.";
    public const string MensagemChange = "Change do OpenSpec inválida: use letras, dígitos, \"_\", \".\" e \"-\", e não só pontos.";

    public const string MensagemContainer = "Nome do container inválido: use de 1 a 63 caracteres entre letras, dígitos, \"_\", \".\" e \"-\", começando por letra ou dígito.";

    [GeneratedRegex(@"\A[A-Za-z0-9][A-Za-z0-9_.-]{0,62}\z")]
    private static partial Regex PadraoContainer();

    public static bool ContainerValido(string? nome) => nome is not null && PadraoContainer().IsMatch(nome);

    // As duas primeiras repetem as regras do abrir.sh; \z evita aceitar uma quebra de linha final.
    [GeneratedRegex(@"\A[A-Za-z0-9_.-]+\z")]
    private static partial Regex PadraoPasta();

    [GeneratedRegex(@"\A[0-9a-fA-F]{8}-(?:[0-9a-fA-F]{4}-){3}[0-9a-fA-F]{12}\z")]
    private static partial Regex PadraoGuid();

    public static bool PastaValida(string? pasta) => pasta is not null && PadraoPasta().IsMatch(pasta) && pasta.Any(c => c != '.');

    public const int TamanhoMaximoCaminho = 260;
    public const string MensagemRepositorio = "Pasta inválida: use uma pasta local com caminho completo (como C:\\Fontes\\Grupo\\Faturamento), de até 260 caracteres.";

    // Unidade local, sem curingas, controle, "/" nem ":" fora da unidade.
    [GeneratedRegex(@"\A[A-Za-z]:\\[^\x00-\x1f*?:""<>|/]+\z")]
    private static partial Regex PadraoCaminho();

    public static bool CaminhoValido(string? caminho) => caminho is not null && caminho.Length <= TamanhoMaximoCaminho && PadraoCaminho().IsMatch(caminho) && !caminho.EndsWith('\\') && !caminho.Contains(@"\\") && !caminho.Split('\\').Any(t => t is "." or "..");

    public static bool RepositorioValido(string? repositorio) => PastaValida(repositorio) || CaminhoValido(repositorio);

    public static bool IdDemandaValido(string? id) => PastaValida(id) && id!.Length <= TamanhoMaximoIdDemanda;

    public static bool OpenspecChangeValido(string? nome) => PastaValida(nome) && nome!.Length <= TamanhoMaximoOpenspecChange;

    public static bool TituloValido(string? titulo) => TextoSimplesValido(titulo, TamanhoMaximoTitulo, permitirPontoEVirgula: true);

    [GeneratedRegex(@"\A[A-Za-z0-9_-]{1,100}\z")]
    private static partial Regex PadraoIdentificadorHook();

    public static bool IdentificadorExclusaoValido(string? id) => id is not null && PadraoIdentificadorHook().IsMatch(id);

    public static bool IdentificadorValido(string? id) => id is not null && PadraoGuid().IsMatch(id);

    public static bool RotuloValido(string? rotulo) => TextoSimplesValido(rotulo, TamanhoMaximoRotulo, permitirPontoEVirgula: false);

    private static bool TextoSimplesValido(string? texto, int maximo, bool permitirPontoEVirgula)
    {
        if (string.IsNullOrEmpty(texto) || texto.Length > maximo) return false;
        foreach (var c in texto)
        {
            if ((c == ';' && !permitirPontoEVirgula) || char.IsControl(c)) return false;
            var cat = char.GetUnicodeCategory(c);
            if (cat is UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator) return false;
        }
        return true;
    }
}
