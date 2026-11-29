using DataPilot.Core;

namespace DataPilot.Wpf.Features.Painel.Visao;

public sealed record ResumoCabecalho(int PrecisaAtencao, int Aguardando, int Executando)
{
    public const string TextoNada = "Nada precisa de você agora";

    public string TextoPrecisaAtencao => PrecisaAtencao == 1 ? "1 precisa de atenção" : $"{PrecisaAtencao} precisam de atenção";
    public string TextoAguardando => $"{Aguardando} aguardando você";
    public string TextoExecutando => $"{Executando} executando";

    public StatusExibido? StatusDestacado => PrecisaAtencao > 0 ? StatusExibido.PrecisaAtencao : Aguardando > 0 ? StatusExibido.Aguardando : null;

    public string TextoAlerta => StatusDestacado switch
    {
        StatusExibido.PrecisaAtencao => TextoPrecisaAtencao,
        StatusExibido.Aguardando => TextoAguardando,
        _ => TextoNada,
    };

    public string Texto
    {
        get
        {
            var partes = new List<string>();
            if (PrecisaAtencao > 0) partes.Add(TextoPrecisaAtencao);
            if (Aguardando > 0) partes.Add(TextoAguardando);
            if (Executando > 0) partes.Add(TextoExecutando);
            return partes.Count == 0 ? TextoNada : string.Join(", ", partes);
        }
    }
}
