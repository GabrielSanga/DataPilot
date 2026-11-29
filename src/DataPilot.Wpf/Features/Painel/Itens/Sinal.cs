using DataPilot.Core;

namespace DataPilot.Wpf.Features.Painel.Itens;

public enum NivelSinal { Neutro, Atencao, Aguardando, Executando, Ativa }

public static class Sinal
{
    public static NivelSinal De(StatusExibido? status) => status switch
    {
        StatusExibido.PrecisaAtencao => NivelSinal.Atencao,
        StatusExibido.Aguardando => NivelSinal.Aguardando,
        StatusExibido.Executando => NivelSinal.Executando,
        StatusExibido.Ativa => NivelSinal.Ativa,
        _ => NivelSinal.Neutro,
    };

    public static bool Acende(StatusExibido? status) => status is StatusExibido.PrecisaAtencao or StatusExibido.Aguardando;
}
