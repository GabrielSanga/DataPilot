namespace DataPilot.Wpf.Features.AbrirSessao;

public interface IAbasDeTerminal
{
    /// <summary>Abre uma aba com o terminal do comando; lança exceção se ele não puder ser criado.</summary>
    void Abrir(ComandoTerminal comando);
}
