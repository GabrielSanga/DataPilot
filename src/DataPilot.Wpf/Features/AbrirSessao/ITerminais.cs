namespace DataPilot.Wpf.Features.AbrirSessao;

public interface ITerminais
{
    /// <summary>Abre o terminal do comando; lança exceção se ele não puder ser criado.</summary>
    void Abrir(ComandoTerminal comando);
}
