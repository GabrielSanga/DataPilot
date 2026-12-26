using System.Windows;
using System.Windows.Documents;

namespace DataPilot.Wpf.Compartilhado;

/// <summary>Pinta o texto com a cor do agente de nome informado ("Agente" + nome). A referência ao recurso acompanha a troca para o alto contraste.</summary>
public static class CorDoAgente
{
    public static readonly DependencyProperty NomeProperty = DependencyProperty.RegisterAttached("Nome", typeof(string), typeof(CorDoAgente), new PropertyMetadata(null, (alvo, e) => ((FrameworkElement)alvo).SetResourceReference(TextElement.ForegroundProperty, $"Agente{e.NewValue}")));

    public static string? GetNome(DependencyObject alvo) => (string?)alvo.GetValue(NomeProperty);

    public static void SetNome(DependencyObject alvo, string? valor) => alvo.SetValue(NomeProperty, valor);
}
