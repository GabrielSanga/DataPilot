namespace DataPilot.Wpf.Features.Terminais;

/// <summary>Como o Windows Terminal: se o programa ligou a colagem entre marcas (modo 2004), o texto colado vai entre elas, e as quebras de linha não valem como Enter.</summary>
public sealed class Colagem
{
    private const string Liga = "\x1b[?2004h";
    private const string Desliga = "\x1b[?2004l";

    private string _cauda = "";
    private volatile bool _entreMarcas;

    /// <summary>Acompanha a saída do programa; o pedido pode chegar partido entre dois blocos.</summary>
    public void Observar(ReadOnlySpan<char> saida)
    {
        var texto = string.Concat(_cauda, saida);
        var liga = texto.LastIndexOf(Liga, StringComparison.Ordinal);
        var desliga = texto.LastIndexOf(Desliga, StringComparison.Ordinal);
        if (liga != desliga) _entreMarcas = liga > desliga;
        _cauda = texto[Math.Max(0, texto.Length - Liga.Length + 1)..];
    }

    /// <summary>Teclas chegam do controle como sequências iniciadas por ESC, ou como um caractere só; o resto é texto colado.</summary>
    public string Preparar(string entrada)
    {
        if (entrada.Length < 2 || entrada[0] == '\x1b') return entrada;
        // Sem ESC no meio, o texto não consegue fechar a marca e se passar por digitação.
        var texto = entrada.ReplaceLineEndings("\r").Replace("\x1b", "");
        return _entreMarcas ? $"\x1b[200~{texto}\x1b[201~" : texto;
    }
}
