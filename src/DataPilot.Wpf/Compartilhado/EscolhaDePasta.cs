using DataPilot.Core;
using System.IO;

namespace DataPilot.Wpf.Compartilhado;

public static class EscolhaDePasta
{
    private static readonly char[] Separadores = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];

    public const string MensagemAtalho = "A pasta escolhida é um atalho ou junção, ou não pode ser lida; escolha a pasta de destino.";
    public const string MensagemInexistente = "A pasta escolhida não existe.";

    public static Resultado<string> Validar(string raiz, string? caminhoEscolhido) => Validar(raiz, caminhoEscolhido, LeituraSegura.Tipo);

    internal static Resultado<string> Validar(string raiz, string? caminhoEscolhido, Func<string, LeituraSegura.TipoEntrada> tipo)
    {
        if (string.IsNullOrWhiteSpace(caminhoEscolhido)) return Resultado<string>.Falha(ValidadorEntrada.MensagemRepositorio);
        string completo, raizCompleta;
        try
        {
            completo = Path.GetFullPath(caminhoEscolhido).TrimEnd(Separadores);
            raizCompleta = Path.GetFullPath(raiz).TrimEnd(Separadores);
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return Resultado<string>.Falha(ValidadorEntrada.MensagemRepositorio);
        }

        var pai = Path.GetDirectoryName(completo)?.TrimEnd(Separadores);
        var nome = Path.GetFileName(completo);
        if (pai is not null && string.Equals(pai, raizCompleta, StringComparison.OrdinalIgnoreCase) && ValidadorEntrada.PastaValida(nome))
            return Resultado<string>.Sucesso(nome);

        if (LocaisContainer.Traduzir(completo) is null) return Resultado<string>.Falha(LocaisContainer.MensagemFora);
        if (!ValidadorEntrada.CaminhoValido(completo)) return Resultado<string>.Falha(ValidadorEntrada.MensagemRepositorio);
        // O abrir.sh recusa atalho e junção; recusar aqui evita gravar um repositório que nunca abre.
        return tipo(completo) switch
        {
            LeituraSegura.TipoEntrada.Normal => Resultado<string>.Sucesso(completo),
            LeituraSegura.TipoEntrada.Inexistente => Resultado<string>.Falha(MensagemInexistente),
            _ => Resultado<string>.Falha(MensagemAtalho),
        };
    }

    public static IReadOnlyList<string> PastasDaRaiz(string raiz)
    {
        try
        {
            return LeituraSegura.Subpastas(raiz).Where(ValidadorEntrada.PastaValida).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}
