import pytest
import requests
from requests_ntlm import HttpNtlmAuth

from mcp_tfs.configuracao import Configuracao
from mcp_tfs.tfs import erros
from mcp_tfs.tfs.client import PAUSA_APOS_401, ClienteTfs
from tests.falsos import RespostaFalsa, SessaoFalsa

CONFIG = Configuracao("http://192.168.100.214:8080/tfs", "Projects", "DATAVALE\\svc-ia", "s3nh@-longa")


class Relogio:
    def __init__(self):
        self.agora = 1000.0

    def __call__(self):
        return self.agora


def cliente(*respostas, relogio=None):
    sessao = SessaoFalsa(*respostas)
    return ClienteTfs(CONFIG, sessao=sessao, relogio=relogio or Relogio()), sessao


def test_monta_url_da_configuracao_e_nao_segue_redirecionamento():
    c, sessao = cliente(RespostaFalsa(200, {"value": []}))
    assert c.json("_apis/tfvc/changesets", {"$top": 1}) == {"value": []}
    chamada = sessao.chamadas[0]
    assert chamada["url"] == "http://192.168.100.214:8080/tfs/Projects/_apis/tfvc/changesets"
    assert chamada["params"] == {"$top": 1, "api-version": "1.0"}
    assert chamada["allow_redirects"] is False
    assert chamada["timeout"] > 0


def test_recusa_caminho_de_api_fora_do_padrao():
    c, sessao = cliente(RespostaFalsa(200, {}))
    for caminho in ["../_apis/projects", "_apis/tfvc/items?x=1", "http://outro/_apis/tfvc/items", "_apis/tfvc/changesets/1;drop"]:
        with pytest.raises(ValueError):
            c.json(caminho)
    assert sessao.chamadas == []


def test_sem_configuracao():
    with pytest.raises(erros.NaoConfigurado):
        ClienteTfs(None).json("_apis/tfvc/changesets")


@pytest.mark.parametrize("resposta, erro", [
    (RespostaFalsa(404), erros.NaoEncontrado),
    (RespostaFalsa(500), erros.ErroDoServidor),
    (RespostaFalsa(302), erros.ErroDoServidor),
    (RespostaFalsa(407), erros.ErroDoServidor),
    (RespostaFalsa(200, ValueError("não é JSON")), erros.ErroDoServidor),
    (requests.Timeout("lento"), erros.SemResposta),
    (requests.ConnectionError("recusado"), erros.SemResposta),
])
def test_erros_viram_excecoes_sem_credencial(resposta, erro):
    c, _ = cliente(resposta)
    with pytest.raises(erro) as capturado:
        c.json("_apis/tfvc/changesets")
    texto = str(capturado.value) + repr(capturado.value)
    assert "svc-ia" not in texto and "s3nh@" not in texto
    assert capturado.value.__cause__ is None  # a exceção original, com a URL, não é encadeada


def test_pausa_depois_de_401():
    relogio = Relogio()
    c, sessao = cliente(RespostaFalsa(401), RespostaFalsa(200, {"value": []}), relogio=relogio)
    with pytest.raises(erros.FalhaAutenticacao):
        c.json("_apis/tfvc/changesets")
    relogio.agora += PAUSA_APOS_401 - 1
    with pytest.raises(erros.FalhaAutenticacao):
        c.json("_apis/tfvc/changesets")
    assert len(sessao.chamadas) == 1  # a segunda tentativa nem chegou ao TFS
    relogio.agora += 2
    assert c.json("_apis/tfvc/changesets") == {"value": []}
    assert len(sessao.chamadas) == 2


def test_conteudo_com_limite():
    c, sessao = cliente(RespostaFalsa(200, partes=[b"abc", b"def"]))
    assert c.conteudo("_apis/tfvc/items", {"path": "$/a.cs"}, limite=10) == b"abcdef"
    assert sessao.chamadas[0]["headers"]["Accept"] == "application/octet-stream"
    with pytest.raises(erros.ArquivoGrandeDemais):
        c.conteudo("_apis/tfvc/items", {"path": "$/a.cs"}, limite=4)


def test_sessao_real_usa_ntlm_e_o_proxy_sem_variaveis_de_ambiente():
    sessao = ClienteTfs(CONFIG)._sessao
    assert isinstance(sessao.auth, HttpNtlmAuth)
    assert sessao.proxies == {"http": "http://proxy:3128", "https": "http://proxy:3128"}
    assert sessao.trust_env is False
