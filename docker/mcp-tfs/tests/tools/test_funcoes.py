import json

import anyio
import pytest
from mcp.server.mcpserver.exceptions import ToolError

from mcp_tfs.servidor import criar
from mcp_tfs.tfs import erros
from mcp_tfs.tools.registro import mensagem
from tests.falsos import ClienteFalso, item, mudanca

FUNCOES = {"listar_changesets", "ver_changeset", "diff_changeset", "ler_arquivo", "historico_arquivo"}


def chamar(servidor, nome, argumentos):
    return anyio.run(servidor.call_tool, nome, argumentos)


def linhas_de_registro(capsys):
    return [json.loads(l) for l in capsys.readouterr().out.splitlines() if l.startswith("{")]


def test_funcoes_registradas_sao_exatamente_as_da_spec():
    nomes = {f.name for f in anyio.run(criar(None, ClienteFalso()).list_tools)}
    assert nomes == FUNCOES


@pytest.mark.parametrize("nome, argumentos", [
    ("historico_arquivo", {"caminho": "../../_apis/projects"}),
    ("historico_arquivo", {"caminho": "$/Compras/../Segredos"}),
    ("historico_arquivo", {"caminho": "$/Compras/\x07.cs"}),
    ("ver_changeset", {"changeset": "130629;drop"}),
    ("ver_changeset", {"changeset": 0}),
    ("listar_changesets", {"de": "01/12/2026"}),
    ("listar_changesets", {"de": "2026-02-30"}),
    ("listar_changesets", {"sl": -1}),
    ("listar_changesets", {"quantidade": 500}),
    ("diff_changeset", {"changeset": 1, "contexto": 51}),
])
def test_entrada_invalida_nao_chega_ao_tfs(nome, argumentos, capsys):
    cliente = ClienteFalso()
    with pytest.raises(ToolError):
        chamar(criar(None, cliente), nome, argumentos)
    assert cliente.pedidos == []
    assert linhas_de_registro(capsys)[-1]["funcao"] == nome


def test_tfs_nao_configurado_responde_mensagem():
    with pytest.raises(ToolError, match="não está configurado"):
        chamar(criar(None, ClienteFalso(erro=erros.NaoConfigurado())), "ver_changeset", {"changeset": 1})


@pytest.mark.parametrize("erro, trecho", [
    (erros.FalhaAutenticacao(), "autenticar"),
    (erros.SemResposta(), "não respondeu"),
    (erros.ErroDoServidor(500), "HTTP 500"),
    (erros.NaoEncontrado(), "não encontrou"),
    (erros.ArquivoGrandeDemais(), "2 MB"),
])
def test_mensagens_das_falhas(erro, trecho):
    assert trecho in mensagem(erro)
    assert "svc" not in mensagem(erro).lower()


def test_falha_de_autenticacao_sem_usuario_nem_senha(capsys):
    with pytest.raises(ToolError) as capturado:
        chamar(criar(None, ClienteFalso(erro=erros.FalhaAutenticacao())), "listar_changesets", {})
    assert "DATAVALE" not in str(capturado.value)
    assert linhas_de_registro(capsys)[-1]["resultado"] == "FalhaAutenticacao"


def test_registro_da_chamada_sem_conteudo(capsys):
    cliente = ClienteFalso([item(130629, "SL 1 V 1", "2026-12-01T12:00:00Z")], {130629: [mudanca("$/Compras/Pedido.cs", "add")]},
                           {("$/Compras/Pedido.cs", 130629): b"segredo_do_conteudo\n"})
    resultado = chamar(criar(None, cliente), "diff_changeset", {"changeset": 130629})
    assert "segredo_do_conteudo" in json.dumps(resultado.structured_content)
    linha = linhas_de_registro(capsys)[-1]
    assert (linha["funcao"], linha["resultado"]) == ("diff_changeset", "ok")
    assert "130629" in linha["parametros"] and linha["duracao_ms"] >= 0 and linha["hora"]
    assert "segredo_do_conteudo" not in json.dumps(linha)


def test_resposta_sem_links_do_servidor():
    cliente = ClienteFalso([item(130629, "SL 1 V 1", "2026-12-01T12:00:00Z")], {130629: [mudanca("$/Compras/Pedido.cs", "edit")]})
    servidor = criar(None, cliente)
    for nome, argumentos in [("ver_changeset", {"changeset": 130629}), ("listar_changesets", {}), ("historico_arquivo", {"caminho": "$/Compras"})]:
        resultado = chamar(servidor, nome, argumentos)
        assert "localhost" not in json.dumps(resultado.structured_content) + str(resultado.content)
