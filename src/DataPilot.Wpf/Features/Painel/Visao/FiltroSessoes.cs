namespace DataPilot.Wpf.Features.Painel.Visao;

public static class FiltroSessoes
{
    public static EntradaSessoes Aplicar(EntradaSessoes entrada, string? filtro)
    {
        var f = FiltroDemandas.Normalizar(filtro?.Trim());
        if (f.Length == 0) return entrada;
        // Sessões não registradas não têm rótulo, então nunca casam com um filtro.
        return new EntradaSessoes(entrada.Registradas.Where(s => FiltroDemandas.Contem(s.Registrada.Rotulo, f)).ToList(), entrada.Lancamentos.Where(l => FiltroDemandas.Contem(l.Lancamento.Lancamento.Rotulo, f)).ToList(), []);
    }
}
