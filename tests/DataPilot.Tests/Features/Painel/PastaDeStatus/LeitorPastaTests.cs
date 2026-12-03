using System.Diagnostics;
using System.Text;
using DataPilot.Tests.Helpers;
using DataPilot.Wpf.Features.Painel.PastaDeStatus;

namespace DataPilot.Tests.Features.Painel.PastaDeStatus;

public class LeitorPastaTests
{
    [Fact]
    public void DataDeInicio_VemDaCriacaoDoArquivoDeStatus_EOMarcadorAntigoEIgnorado()
    {
        using var p = new PastaTemporaria();
        var inicio = new DateTime(2026, 11, 1, 8, 0, 0, DateTimeKind.Utc);
        File.SetCreationTimeUtc(p.Escrever("s1.json", Fabrica.Json()), inicio);
        File.SetCreationTimeUtc(p.Escrever("s1.criado", ""), inicio.AddDays(-30));

        Assert.Equal(new DateTimeOffset(inicio, TimeSpan.Zero), Assert.Single(new LeitorPasta(p.Caminho).Ler().Sessoes).ArquivoCriadoEm);
    }

    [Fact]
    public void DataDeInicio_DeSessaoRecemCriada_EOMomentoEmQueOArquivoSurgiu()
    {
        using var p = new PastaTemporaria();
        var antes = DateTime.UtcNow.AddSeconds(-2);
        p.Escrever("s1.json", Fabrica.Json());
        var depois = DateTime.UtcNow.AddSeconds(2);

        Assert.InRange(Assert.Single(new LeitorPasta(p.Caminho).Ler().Sessoes).ArquivoCriadoEm.UtcDateTime, antes, depois);
    }

    [Fact]
    public void ArquivoDeStatusQueEAtalho_Ignorado()
    {
        using var p = new PastaTemporaria();
        // Junção não exige privilégio, ao contrário de um link de arquivo.
        var alvo = Directory.CreateDirectory(Path.Combine(p.Caminho, "alvo")).FullName;
        File.WriteAllText(Path.Combine(alvo, "s1.json"), Fabrica.Json());
        var link = Path.Combine(p.Caminho, "s1.json");
        var mklink = Process.Start(new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{alvo}\"")
            { CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true })!;
        mklink.WaitForExit();
        Assert.Equal(0, mklink.ExitCode);

        Assert.Empty(new LeitorPasta(p.Caminho).Ler().Sessoes);
    }

    [Fact]
    public void MarcadorAntigo_SemArquivoDeStatus_NaoGeraSessao()
    {
        using var p = new PastaTemporaria();
        p.Escrever("s1.criado", "");
        Assert.Empty(new LeitorPasta(p.Caminho).Ler().Sessoes);
    }

    [Fact]
    public void ArquivoValido_GeraSessao()
    {
        using var p = new PastaTemporaria();
        p.Escrever("s1.json", Fabrica.Json());
        var r = new LeitorPasta(p.Caminho).Ler();
        Assert.True(r.Disponivel);
        Assert.Equal("s1", Assert.Single(r.Sessoes).SessionId);
    }

    [Fact]
    public void PastaVazia_SemSessoes_MasDisponivel()
    {
        using var p = new PastaTemporaria();
        var r = new LeitorPasta(p.Caminho).Ler();
        Assert.True(r.Disponivel);
        Assert.Empty(r.Sessoes);
    }

    [Fact]
    public void OutrasExtensoes_Ignoradas()
    {
        using var p = new PastaTemporaria();
        p.Escrever("s1.123.tmp", Fabrica.Json());
        p.Escrever("s2.txt", Fabrica.Json(id: "s2"));
        p.Escrever("s3.jsonx", Fabrica.Json(id: "s3"));
        Assert.Empty(new LeitorPasta(p.Caminho).Ler().Sessoes);
    }

    [Fact]
    public void ArquivoInvalido_NaoDerrubaOsDemais()
    {
        using var p = new PastaTemporaria();
        p.Escrever("ruim.json", "isto nao e json");
        p.Escrever("s1.json", Fabrica.Json());
        Assert.Equal("s1", Assert.Single(new LeitorPasta(p.Caminho).Ler().Sessoes).SessionId);
    }

    [Fact]
    public void ArquivoComBom_Aceito()
    {
        using var p = new PastaTemporaria();
        File.WriteAllText(Path.Combine(p.Caminho, "s1.json"), Fabrica.Json(), new UTF8Encoding(true));
        Assert.Single(new LeitorPasta(p.Caminho).Ler().Sessoes);
    }

    [Fact]
    public void Utf8Invalido_Descartado()
    {
        using var p = new PastaTemporaria();
        File.WriteAllBytes(Path.Combine(p.Caminho, "s1.json"), [0xFF, 0xFE, 0x7B, 0x80]);
        Assert.Empty(new LeitorPasta(p.Caminho).Ler().Sessoes);
    }

    [Fact]
    public void ArquivoMaiorQue16KB_Descartado_NoLimiteAceito()
    {
        using var p = new PastaTemporaria();
        // Preenche com espaços até exatamente 16 KB (JSON continua válido) e depois 1 byte além.
        var baseJson = Fabrica.Json();
        p.Escrever("s1.json", baseJson + new string(' ', LeitorPasta.TamanhoMaximoArquivo - baseJson.Length));
        var grande = Fabrica.Json(id: "s2");
        p.Escrever("s2.json", grande + new string(' ', LeitorPasta.TamanhoMaximoArquivo - grande.Length + 1));
        var r = new LeitorPasta(p.Caminho).Ler();
        Assert.Equal("s1", Assert.Single(r.Sessoes).SessionId);
    }

    [Fact]
    public void ArquivoEnormeCompleto_Descartado()
    {
        using var p = new PastaTemporaria();
        p.Escrever("s1.json", Fabrica.Json() + new string(' ', 5 * 1024 * 1024));
        Assert.Empty(new LeitorPasta(p.Caminho).Ler().Sessoes);
    }

    [Fact]
    public void MaisDe500Arquivos_LeApenasOs500MaisRecentes()
    {
        using var p = new PastaTemporaria();
        var baseTempo = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        for (var i = 0; i < 520; i++)
        {
            var id = $"s{i:D3}";
            var caminho = p.Escrever(id + ".json", Fabrica.Json(id: id));
            File.SetLastWriteTimeUtc(caminho, baseTempo.AddMinutes(i));
        }
        var ids = new LeitorPasta(p.Caminho).Ler().Sessoes.Select(s => s.SessionId).ToHashSet();
        Assert.Equal(500, ids.Count);
        Assert.DoesNotContain("s000", ids);
        Assert.DoesNotContain("s019", ids);
        Assert.Contains("s020", ids);
        Assert.Contains("s519", ids);
    }

    [Fact]
    public void ArquivoRemovido_ASessaoSome()
    {
        using var p = new PastaTemporaria();
        var caminho = p.Escrever("s1.json", Fabrica.Json());
        var leitor = new LeitorPasta(p.Caminho);
        Assert.Single(leitor.Ler().Sessoes);
        File.Delete(caminho);
        Assert.Empty(leitor.Ler().Sessoes);
    }

    [Fact]
    public void ArquivoAlterado_ReflitaNovoConteudo()
    {
        using var p = new PastaTemporaria();
        var caminho = p.Escrever("s1.json", Fabrica.Json(cwd: "/workspace/A"));
        var leitor = new LeitorPasta(p.Caminho);
        Assert.Equal("/workspace/A", leitor.Ler().Sessoes[0].Cwd);
        p.Escrever("s1.json", Fabrica.Json(cwd: "/workspace/B"));
        File.SetLastWriteTimeUtc(caminho, DateTime.UtcNow.AddSeconds(5));
        Assert.Equal("/workspace/B", leitor.Ler().Sessoes[0].Cwd);
    }

    [Fact]
    public void ArquivoParcial_Ignorado_ELidoNaLeituraSeguinte()
    {
        using var p = new PastaTemporaria();
        var json = Fabrica.Json();
        p.Escrever("s1.json", json[..(json.Length / 2)]);
        var leitor = new LeitorPasta(p.Caminho);
        Assert.Empty(leitor.Ler().Sessoes);

        p.Escrever("s1.json", json);
        Assert.Equal("s1", Assert.Single(leitor.Ler().Sessoes).SessionId);
    }

    [Fact]
    public void PastaInexistente_Indisponivel()
    {
        using var p = new PastaTemporaria(criar: false);
        var r = new LeitorPasta(p.Caminho).Ler();
        Assert.False(r.Disponivel);
        Assert.Empty(r.Sessoes);
    }

    [Fact]
    public void CaminhoQueEUmArquivo_Indisponivel()
    {
        using var p = new PastaTemporaria();
        var arquivo = p.Escrever("x.txt", "oi");
        Assert.False(new LeitorPasta(arquivo).Ler().Disponivel);
    }

    [Fact]
    public void ArquivoAbertoSemCompartilhar_AfetaSoEsseArquivo()
    {
        using var p = new PastaTemporaria();
        var travado = p.Escrever("s1.json", Fabrica.Json());
        p.Escrever("s2.json", Fabrica.Json(id: "s2"));
        using var trava = new FileStream(travado, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        var r = new LeitorPasta(p.Caminho).Ler();
        Assert.True(r.Disponivel);
        Assert.Equal("s2", Assert.Single(r.Sessoes).SessionId);
    }

    [Fact]
    public void CwdEstranho_ApenasLido_NaoAcessado()
    {
        using var p = new PastaTemporaria();
        p.Escrever("s1.json", Fabrica.Json(cwd: "//servidor-inexistente/share/malware.exe"));
        var s = Assert.Single(new LeitorPasta(p.Caminho).Ler().Sessoes);
        Assert.Contains("malware.exe", s.Cwd);
    }

    [Fact]
    public void LeituraENaoMonitoramento_NaoAlteramAPasta()
    {
        using var p = new PastaTemporaria();
        p.Escrever("s1.json", Fabrica.Json());
        p.Escrever("ruim.json", "x");
        p.Escrever("s1.1.tmp", "t");
        var antes = Retrato(p.Caminho);

        new LeitorPasta(p.Caminho).Ler();
        using (var m = new MonitorPasta(p.Caminho, TimeSpan.FromMilliseconds(100)))
        {
            var n = 0;
            m.RetratoAtualizado += _ => Interlocked.Increment(ref n);
            m.Iniciar();
            Assert.True(Espera.Ate(() => Volatile.Read(ref n) >= 3, TimeSpan.FromSeconds(5)));
        }

        Assert.Equal(antes, Retrato(p.Caminho));
    }

    private static string[] Retrato(string pasta) => Directory.EnumerateFileSystemEntries(pasta).OrderBy(x => x).Select(f => $"{Path.GetFileName(f)}|{new FileInfo(f).Length}|{File.GetLastWriteTimeUtc(f).Ticks}|{File.ReadAllText(f)}").ToArray();
}
