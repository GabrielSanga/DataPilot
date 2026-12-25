from datetime import date

import pytest

from mcp_tfs.services.changesets import ServicoChangesets
from mcp_tfs.services.erros import PedidoInvalido
from tests.falsos import ClienteFalso, item, mudanca

HOJE = date(2026, 12, 1)


def servico(*itens, mudancas=None):
    cliente = ClienteFalso(list(itens), mudancas)
    return ServicoChangesets(cliente, hoje=lambda: HOJE), cliente


def listar(s, de=None, ate=None, sl=None, texto=None, autor=None, caminho=None, quantidade=50):
    return s.listar(de, ate, sl, texto, autor, caminho, quantidade)


def ids(resultado):
    return [c.id for c in resultado.changesets]


def test_hoje_no_fuso_de_sao_paulo():
    s, cliente = servico(
        item(10, "SL 1 V 1", "2026-12-01T02:00:00Z"),  # 30/11 23:00 em São Paulo
        item(11, "SL 2 V 1", "2026-12-01T12:00:00.9070000Z"),
        item(12, "SL 3 V 1", "2026-12-02T03:00:00Z"),  # 02/12 00:00 em São Paulo
    )
    assert ids(listar(s)) == [11]
    criterios = cliente.pedidos[0][1]
    assert criterios["searchCriteria.fromDate"] == "2026-11-30"
    assert criterios["searchCriteria.toDate"] == "2026-12-03"


def test_check_in_a_noite():
    s, _ = servico(item(20, "SL 5 V 1", "2026-12-02T01:30:00Z"))
    resultado = listar(s)
    assert ids(resultado) == [20]
    assert resultado.changesets[0].data == "2026-12-01 22:30"


def test_periodo_longo_demais():
    s, cliente = servico()
    with pytest.raises(PedidoInvalido, match="31 dias"):
        listar(s, de=date(2026, 1, 1), ate=date(2026, 6, 30))
    assert cliente.pedidos == []


def test_data_inicial_depois_da_final():
    s, _ = servico()
    with pytest.raises(PedidoInvalido):
        listar(s, de=date(2026, 12, 2), ate=date(2026, 12, 1))


def test_sl_do_dia():
    s, _ = servico(item(1, "SL 819234 V 3.26.10.10", "2026-12-01T12:00:00Z"), item(2, "SL 819235 V 3.26.10.11", "2026-12-01T13:00:00Z"))
    assert ids(listar(s, sl=819234)) == [1]


@pytest.mark.parametrize("comentario", ["SL 1234 V 3.26.10.10", "XSL 123 V 1", "SL 0123 V 1"])
def test_numero_contido_em_outro_nao_casa(comentario):
    s, _ = servico(item(1, comentario, "2026-12-01T12:00:00Z"))
    assert ids(listar(s, sl=123)) == []


@pytest.mark.parametrize("comentario", ["SL 123 V 1", "sl123 v 1", "Ajuste - SL  123"])
def test_variacoes_que_casam(comentario):
    s, _ = servico(item(1, comentario, "2026-12-01T12:00:00Z"))
    assert ids(listar(s, sl=123)) == [1]


def test_comentario_com_excecao():
    comentario = "SL 123456 V 3.26.09.10 - Retornando V 3.26.08.10"
    s, _ = servico(item(1, comentario, "2026-12-01T12:00:00Z"))
    assert listar(s, sl=123456).changesets[0].comentario == comentario


def test_sl_com_varios_changesets():
    s, _ = servico(*(item(i, "SL 123456 V 3.26.09.10", f"2026-12-01T1{i}:00:00Z") for i in (3, 1, 2)))
    assert ids(listar(s, sl=123456)) == [3, 2, 1]


def test_caminho_de_um_projeto():
    s, cliente = servico(
        item(1, "SL 1 V 1", "2026-12-01T12:00:00Z", caminhos=("$/Compras/Pedido.cs",)),
        item(2, "SL 2 V 1", "2026-12-01T13:00:00Z", caminhos=("$/Estoque/Saldo.cs",)),
    )
    assert ids(listar(s, caminho="$/Compras")) == [1]
    assert cliente.pedidos[0][1]["searchCriteria.itemPath"] == "$/Compras"


def test_texto_e_autor():
    s, cliente = servico(item(1, "SL 1 V 2 - Retornando V 1", "2026-12-01T12:00:00Z"), item(2, "SL 2 V 3", "2026-12-01T13:00:00Z"))
    assert ids(listar(s, texto="retornando", autor="Fulano de Tal")) == [1]
    assert cliente.pedidos[0][1]["searchCriteria.author"] == "Fulano de Tal"


def test_quantidade_e_aviso():
    s, _ = servico(*(item(i, "SL 9 V 1", "2026-12-01T12:00:00Z") for i in range(1, 8)))
    resultado = listar(s, quantidade=5)
    assert ids(resultado) == [7, 6, 5, 4, 3]
    assert resultado.total_encontrado == 7 and "5 mais novos de 7" in resultado.aviso


def test_paginacao_e_teto_de_varredura():
    s, _ = servico(*(item(i, "SL 9 V 1", "2026-12-01T12:00:00Z") for i in range(1, 251)))
    assert listar(s, quantidade=200).total_encontrado == 250
    s, _ = servico(*(item(i, "SL 9 V 1", "2026-12-01T12:00:00Z") for i in range(1, 2102)))
    with pytest.raises(PedidoInvalido, match="2000"):
        listar(s)


def test_historico_do_mais_novo_para_o_mais_antigo():
    s, cliente = servico(*(item(i, f"SL {i} V 1", "2026-11-20T12:00:00Z") for i in range(1, 15)))
    resultado = s.historico("$/Compras/Pedido.cs", 10)
    assert ids(resultado) == list(range(14, 4, -1))
    assert cliente.pedidos[0][1] == {"searchCriteria.itemPath": "$/Compras/Pedido.cs", "$top": 10}


def test_ver_changeset():
    s, _ = servico(item(130629, "SL 819234 V 3.26.10.10", "2026-12-01T18:34:38.907Z"), mudancas={130629: [
        mudanca("$/Compras/Pedido.cs", "edit"),
        mudanca("$/Compras/Novo.cs", "add, encoding"),
        mudanca("$/Compras/PedidoCompra.cs", "rename, edit", origem="$/Compras/PedidoAntigo.cs"),
    ]})
    detalhe = s.ver(130629, 0)
    assert (detalhe.autor, detalhe.data, detalhe.comentario) == ("Fulano de Tal", "2026-12-01 15:34", "SL 819234 V 3.26.10.10")
    assert [(m.caminho, m.tipos, m.caminho_anterior) for m in detalhe.arquivos] == [
        ("$/Compras/Pedido.cs", ["edit"], None),
        ("$/Compras/Novo.cs", ["add", "encoding"], None),
        ("$/Compras/PedidoCompra.cs", ["rename", "edit"], "$/Compras/PedidoAntigo.cs"),
    ]
    assert "localhost" not in detalhe.model_dump_json()


def test_changeset_inexistente():
    s, _ = servico()
    with pytest.raises(PedidoInvalido, match="130629 não foi encontrado"):
        s.ver(130629, 0)


def test_ver_changeset_grande_continua():
    arquivos = [mudanca(f"$/Compras/{'x' * 300}{i}.cs", "edit") for i in range(400)]
    s, _ = servico(item(1, "SL 1 V 1", "2026-12-01T12:00:00Z"), mudancas={1: arquivos})
    primeira = s.ver(1, 0)
    assert primeira.total_arquivos == 400 and primeira.continuar_a_partir_do_arquivo is not None
    segunda = s.ver(1, primeira.continuar_a_partir_do_arquivo)
    assert segunda.arquivos[0].caminho == arquivos[primeira.continuar_a_partir_do_arquivo]["item"]["path"]
