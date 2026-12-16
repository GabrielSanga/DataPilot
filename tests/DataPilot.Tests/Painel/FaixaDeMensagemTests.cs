using DataPilot.Wpf.Painel;

namespace DataPilot.Tests.Painel;

public class FaixaDeMensagemTests
{
    [Fact]
    public void Mostra_o_erro_e_fecha()
    {
        var faixa = new FaixaDeMensagem();
        faixa.MostrarErro("falhou");
        Assert.True(faixa.TemMensagem);
        Assert.Equal("falhou", faixa.Mensagem);

        faixa.FecharCommand.Execute(null);
        Assert.False(faixa.TemMensagem);
        Assert.Equal("", faixa.Mensagem);
    }
}
