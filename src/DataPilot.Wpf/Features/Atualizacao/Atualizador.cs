using Velopack;
using Velopack.Sources;

namespace DataPilot.Wpf.Features.Atualizacao;

public sealed record VersaoNova(string Numero, string Novidades);

public interface IAtualizador
{
    Task<VersaoNova?> Baixar();

    void Reiniciar();
}

public sealed class Atualizador(string? pasta) : IAtualizador
{
    private UpdateManager? _gerenciador;
    private UpdateInfo? _versao;

    public async Task<VersaoNova?> Baixar()
    {
        try
        {
            // Monta o gerenciador apontando para o servidor com o instalador
            _gerenciador = pasta is null ? new UpdateManager(new GithubSource("https://github.com/GabrielSanga/DataPilot", null, false)) : new UpdateManager(pasta);

            // Compilado e aberto direto da pasta, sem o instalador, não há o que atualizar.
            if (!_gerenciador.IsInstalled) return null;

            // Verifica se há uma versão nova
            _versao = await _gerenciador.CheckForUpdatesAsync();
            if (_versao is null) return null;

            // Baixa a versão nova
            await _gerenciador.DownloadUpdatesAsync(_versao);

            // Retorna a versão nova, para mostrar no painel
            return new VersaoNova(_versao.TargetFullRelease.Version.ToString(), _versao.TargetFullRelease.NotesMarkdown?.Trim() ?? "");
        }
        catch (Exception)
        {
            return null;
        }
    }

    public void Reiniciar()
    {
        // Instala a versão baixada e reinicia o painel
        _gerenciador!.ApplyUpdatesAndRestart(_versao!, Environment.GetCommandLineArgs()[1..]);
    }
}
