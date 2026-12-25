using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Encodings.Web;
using System.Text.Json;
using DataPilot.Core;

namespace DataPilot.Wpf.Features.Ambiente;

/// <summary>
/// Onde ficam as configurações dos containers. Cada assunto tem a própria classe e os próprios arquivos aqui dentro.
/// </summary>
/// <param name="caminho"></param>
public sealed class PastaDoAmbiente(string caminho = @"C:\ProgramData\Painel\ambiente")
{
    private static readonly JsonSerializerOptions Formato = new(JsonSerializerDefaults.Web) { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public string Caminho { get; } = caminho;

    public bool Existe(string arquivo) => File.Exists($@"{Caminho}\{arquivo}");

    public Resultado Preparar()
    {
        try
        {
            Directory.CreateDirectory(Caminho);

            // Montando acesso somente ao usuário e sistema
            var acesso = new DirectorySecurity();
            acesso.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
            foreach (var conta in new[] { WindowsIdentity.GetCurrent().User!, new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null) })
                acesso.AddAccessRule(new FileSystemAccessRule(conta, FileSystemRights.FullControl, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));

            new DirectoryInfo(Caminho).SetAccessControl(acesso);

            // Pastas que o compose.yml monta nos containers
            Directory.CreateDirectory($@"{Caminho}\segredos");
            Directory.CreateDirectory($@"{Caminho}\proxy");
            return Resultado.Sucesso;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Resultado.Falha($"Não foi possível preparar a pasta {Caminho}. ({e.Message})");
        }
    }

    public T? LerArquivo<T>(string arquivo) where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText($@"{Caminho}\{arquivo}"), Formato);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    public void GravarArquivo<T>(string arquivo, T conteudo) => GravarTexto(arquivo, JsonSerializer.Serialize(conteudo, Formato));

    public void GravarTexto(string arquivo, string texto) => File.WriteAllText($@"{Caminho}\{arquivo}", texto);
}
