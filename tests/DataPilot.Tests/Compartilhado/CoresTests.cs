using System.Windows;
using System.Windows.Media;
using DataPilot.Core;

namespace DataPilot.Tests.Compartilhado;

public class CoresTests
{
    private static ResourceDictionary Carregar(string nome) => (ResourceDictionary)Application.LoadComponent(new Uri($"/{typeof(DataPilot.Wpf.App).Assembly.GetName().Name};component/Compartilhado/{nome}.xaml", UriKind.Relative));

    [Fact]
    public void Os_dois_dicionarios_tem_as_mesmas_chaves()
    {
        static IEnumerable<string> Chaves(string nome) => Carregar(nome).Keys.Cast<string>().Order();
        Assert.Equal(Chaves("Cores"), Chaves("CoresAltoContraste"));
    }

    [Theory]
    [InlineData(4.5, "Texto", "Fundo Navegacao Superficie SuperficieRebaixada SuperficieElevada TrilhoSelecionado PreenchimentoInativo")]
    [InlineData(4.5, "TextoApagado", "Fundo Navegacao Superficie SuperficieRebaixada SuperficieElevada TrilhoSelecionado Selecao")]
    [InlineData(4.5, "SobreDestaque", "Destaque DestaqueClaro")]
    [InlineData(4.5, "SobreSelecao", "Selecao")]
    [InlineData(4.5, "ErroTexto", "ErroFundo Fundo Superficie")]
    [InlineData(4.5, "AvisoTexto", "AvisoFundo")]
    [InlineData(3.0, "BordaControle", "Fundo Navegacao Superficie SuperficieRebaixada SuperficieElevada")]
    [InlineData(3.0, "Destaque", "Fundo Navegacao Superficie SuperficieRebaixada SuperficieElevada TrilhoSelecionado Selecao")]
    [InlineData(3.0, "DestaqueClaro", "SuperficieElevada")]
    [InlineData(3.0, "SinalTerminalAberto", "Navegacao Superficie SuperficieElevada TrilhoSelecionado")]
    public void Contraste_minimo_no_tema_escuro(double minimo, string frente, string fundos)
    {
        var cores = Carregar("Cores");
        Assert.All(fundos.Split(' '), fundo =>
        {
            var (a, b) = (Luminancia(cores, frente), Luminancia(cores, fundo));
            var razao = (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
            Assert.True(razao >= minimo, $"{frente} sobre {fundo}: {razao:F2}");
        });
    }

    [Fact]
    public void Todo_agente_tem_cor_legivel() => Assert.All(Agentes.Todos, a => Contraste_minimo_no_tema_escuro(4.5, $"Agente{Agentes.Nome(a)}", "Selecao SuperficieRebaixada Superficie SuperficieElevada Navegacao"));

    private static double Luminancia(ResourceDictionary cores, string chave)
    {
        var cor = ((SolidColorBrush)cores[chave]).Color;
        static double Canal(byte v) => v <= 10 ? v / 255.0 / 12.92 : Math.Pow((v / 255.0 + 0.055) / 1.055, 2.4);
        return 0.2126 * Canal(cor.R) + 0.7152 * Canal(cor.G) + 0.0722 * Canal(cor.B);
    }
}
