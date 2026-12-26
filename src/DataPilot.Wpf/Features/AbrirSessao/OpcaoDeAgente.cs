using CommunityToolkit.Mvvm.ComponentModel;
using DataPilot.Core;

namespace DataPilot.Wpf.Features.AbrirSessao;

public sealed partial class OpcaoDeAgente(Agente agente) : ObservableObject
{
    [ObservableProperty] private bool _escolhido;

    public Agente Agente => agente;

    public string Nome => Agentes.Nome(agente);
}
