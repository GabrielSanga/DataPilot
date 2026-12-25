import pytest

from mcp_tfs.services.arquivos import ServicoArquivos
from mcp_tfs.services.changesets import ServicoChangesets
from mcp_tfs.services.diff import ServicoDiff
from mcp_tfs.services.erros import PedidoInvalido
from mcp_tfs.services.limites import TETO_RESPOSTA
from tests.falsos import ClienteFalso, mudanca

PEDIDO = "$/Compras/Pedido.cs"


def servico(mudancas, arquivos):
    cliente = ClienteFalso(mudancas={100: mudancas}, arquivos=arquivos)
    return ServicoDiff(ServicoChangesets(cliente), ServicoArquivos(cliente)), cliente


def test_arquivo_editado_contra_a_versao_anterior():
    s, cliente = servico([mudanca(PEDIDO, "edit")], {(PEDIDO, 90): b"a\nb\nc\n", (PEDIDO, 100): b"a\nB\nc\n"})
    arquivo = s.diff(100, None, 3, 0).arquivos[0]
    assert arquivo.diff.splitlines() == ["--- $/Compras/Pedido.cs;C99", "+++ $/Compras/Pedido.cs;C100", "@@ -1,3 +1,3 @@", " a", "-b", "+B", " c"]
    versoes = [p["version"] for c, p in cliente.pedidos if c == "_apis/tfvc/items"]
    assert versoes == ["99", "100"]


def test_arquivo_incluido_aparece_inteiro():
    s, cliente = servico([mudanca(PEDIDO, "add")], {(PEDIDO, 100): b"x\ny\n"})
    arquivo = s.diff(100, None, 3, 0).arquivos[0]
    assert arquivo.diff.splitlines()[-2:] == ["+x", "+y"]
    assert [p["version"] for c, p in cliente.pedidos if c == "_apis/tfvc/items"] == ["100"]


def test_arquivo_excluido_aparece_inteiro_como_removido():
    s, _ = servico([mudanca(PEDIDO, "delete")], {(PEDIDO, 50): b"x\ny\n"})
    assert s.diff(100, None, 3, 0).arquivos[0].diff.splitlines()[-2:] == ["-x", "-y"]


def test_renomeado_e_editado_compara_com_o_caminho_antigo():
    novo, antigo = "$/Compras/PedidoCompra.cs", "$/Compras/Pedido.cs"
    s, _ = servico([mudanca(novo, "rename, edit", origem=antigo)], {(antigo, 99): b"um\n", (novo, 100): b"dois\n"})
    arquivo = s.diff(100, None, 3, 0).arquivos[0]
    assert (arquivo.caminho, arquivo.caminho_anterior) == (novo, antigo)
    assert arquivo.diff.splitlines()[:2] == [f"--- {antigo};C99", f"+++ {novo};C100"]
    assert "-um" in arquivo.diff and "+dois" in arquivo.diff


def test_renomeado_sem_edicao():
    novo, antigo = "$/Compras/B.cs", "$/Compras/A.cs"
    s, _ = servico([mudanca(novo, "rename", origem=antigo)], {(antigo, 99): b"igual\n", (novo, 100): b"igual\n"})
    arquivo = s.diff(100, None, 3, 0).arquivos[0]
    assert arquivo.diff == "" and arquivo.aviso == "Sem diferença de conteúdo."


def test_so_alguns_arquivos():
    outro = "$/Compras/Outro.cs"
    s, cliente = servico([mudanca(PEDIDO, "edit"), mudanca(outro, "edit")],
                         {(PEDIDO, 99): b"a\n", (PEDIDO, 100): b"b\n", (outro, 99): b"c\n", (outro, 100): b"d\n"})
    resultado = s.diff(100, ["$/compras/pedido.cs", "$/Compras/Inexistente.cs"], 3, 0)
    assert [a.caminho for a in resultado.arquivos] == [PEDIDO]
    assert "$/Compras/Inexistente.cs" in resultado.aviso
    assert all(p["path"] != outro for c, p in cliente.pedidos if c == "_apis/tfvc/items")


def test_binario():
    s, _ = servico([mudanca("$/Compras/lib.dll", "edit")], {("$/Compras/lib.dll", 99): b"MZ\x00\x01", ("$/Compras/lib.dll", 100): b"MZ\x00\x02"})
    arquivo = s.diff(100, None, 3, 0).arquivos[0]
    assert arquivo.binario and arquivo.diff is None


def test_windows_1252_com_acentos():
    s, _ = servico([mudanca(PEDIDO, "edit")], {(PEDIDO, 99): "// cálculo\n".encode("cp1252"), (PEDIDO, 100): "// Revisão do cálculo\n".encode("cp1252")})
    assert "+// Revisão do cálculo" in s.diff(100, None, 3, 0).arquivos[0].diff


def test_contexto():
    linhas_antes = "".join(f"{i}\n" for i in range(20)).encode()
    linhas_depois = linhas_antes.replace(b"10\n", b"dez\n")
    s, _ = servico([mudanca(PEDIDO, "edit")], {(PEDIDO, 99): linhas_antes, (PEDIDO, 100): linhas_depois})
    assert len(s.diff(100, None, 0, 0).arquivos[0].diff.splitlines()) == 5
    assert len(s.diff(100, None, 5, 0).arquivos[0].diff.splitlines()) == 15


def test_changeset_com_muitos_arquivos_continua():
    grande = "".join(f"linha {i} {'x' * 80}\n" for i in range(300)).encode()  # ~27 mil caracteres de diff
    caminhos = [f"$/Compras/A{i}.cs" for i in range(5)]
    s, _ = servico([mudanca(c, "add") for c in caminhos], {(c, 100): grande for c in caminhos})
    primeira = s.diff(100, None, 3, 0)
    assert len(primeira.arquivos) == 2 and primeira.continuar_a_partir_do_arquivo == 2
    assert primeira.arquivos_restantes == caminhos[2:]
    assert "a_partir_do_arquivo=2" in primeira.aviso
    assert sum(len(a.diff) for a in primeira.arquivos) <= TETO_RESPOSTA
    assert [a.caminho for a in s.diff(100, None, 3, 2).arquivos] == caminhos[2:4]


def test_arquivo_maior_que_o_teto_e_cortado():
    enorme = "".join(f"linha {i} {'x' * 80}\n" for i in range(1500)).encode()
    s, _ = servico([mudanca(PEDIDO, "add")], {(PEDIDO, 100): enorme})
    arquivo = s.diff(100, None, 3, 0).arquivos[0]
    assert len(arquivo.diff) <= TETO_RESPOSTA and "ler_arquivo" in arquivo.aviso


def test_changeset_inexistente():
    s, _ = servico([], {})
    with pytest.raises(PedidoInvalido, match="999"):
        s.diff(999, None, 3, 0)
