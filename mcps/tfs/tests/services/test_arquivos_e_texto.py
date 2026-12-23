import codecs

import pytest

from mcp_tfs.services.arquivos import ServicoArquivos
from mcp_tfs.services.erros import PedidoInvalido
from mcp_tfs.services.limites import TETO_ARQUIVO, TETO_RESPOSTA
from mcp_tfs.services.texto import decodificar
from tests.falsos import ClienteFalso

PEDIDO = "$/Compras/Pedido.cs"
TEXTO = "// Revisão do cálculo\n"


@pytest.mark.parametrize("dados", [
    TEXTO.encode("utf-8"),
    codecs.BOM_UTF8 + TEXTO.encode("utf-8"),
    codecs.BOM_UTF16_LE + TEXTO.encode("utf-16-le"),
    codecs.BOM_UTF16_BE + TEXTO.encode("utf-16-be"),
    TEXTO.encode("cp1252"),
])
def test_codificacoes(dados):
    assert decodificar(dados) == TEXTO


def test_binario():
    assert decodificar(b"MZ\x90\x00\x03") is None


def ler(arquivos, caminho=PEDIDO, changeset=130629, inicio=1, fim=None):
    return ServicoArquivos(ClienteFalso(arquivos=arquivos)).ler(caminho, changeset, inicio, fim)


def test_contexto_em_volta_do_diff():
    conteudo = "".join(f"linha {i}\n" for i in range(1, 201)).encode()
    trecho = ler({(PEDIDO, 130629): conteudo}, inicio=100, fim=102)
    assert trecho.conteudo.splitlines() == ["   100  linha 100", "   101  linha 101", "   102  linha 102"]
    assert (trecho.linha_inicial, trecho.linha_final, trecho.total_linhas, trecho.continuar_da_linha) == (100, 102, 200, None)


def test_versao_mais_recente_sem_changeset():
    cliente = ClienteFalso(arquivos={(PEDIDO, None): b"a\n"})
    trecho = ServicoArquivos(cliente).ler(PEDIDO, None, 1, None)
    assert trecho.conteudo == "     1  a"
    assert "version" not in cliente.pedidos[0][1]


def test_arquivo_que_nao_existia_na_versao():
    with pytest.raises(PedidoInvalido, match="não existe na versão do changeset 130629"):
        ler({(PEDIDO, 200000): b"a\n"})


def test_arquivo_grande_continua():
    conteudo = "".join(f"{'x' * 99}\n" for _ in range(2000)).encode()
    trecho = ler({(PEDIDO, 130629): conteudo})
    assert trecho.continuar_da_linha is not None and len(trecho.conteudo) <= TETO_RESPOSTA
    assert trecho.linha_final == trecho.continuar_da_linha - 1
    seguinte = ler({(PEDIDO, 130629): conteudo}, inicio=trecho.continuar_da_linha)
    assert seguinte.conteudo.startswith(f"{trecho.continuar_da_linha:>6}  ")


def test_arquivo_binario_e_recusado():
    with pytest.raises(PedidoInvalido, match="binário"):
        ler({(PEDIDO, 130629): b"\x00\x01"})


def test_arquivo_acima_do_limite_de_download():
    with pytest.raises(PedidoInvalido, match="2 MB"):
        ler({(PEDIDO, 130629): b"a" * (TETO_ARQUIVO + 1)})


def test_intervalo_invalido():
    with pytest.raises(PedidoInvalido, match="3 linhas"):
        ler({(PEDIDO, 130629): b"a\nb\nc\n"}, inicio=10)
