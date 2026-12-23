"""Única parte do MCP que fala HTTP com o TFS: só GET, sempre na base configurada, nunca em URLs vindas das respostas."""

import re
import threading
import time
from collections.abc import Callable
from typing import Any

import requests
from requests_ntlm import HttpNtlmAuth

from ..configuracao import Configuracao
from . import erros

VERSAO_API = "1.0"
PROXY = "http://proxy:3128"
TEMPO_LIMITE = 30
PAUSA_APOS_401 = 300

# Os caminhos vêm do próprio código; a regra impede que um parâmetro do agente vire caminho.
_CAMINHO_API = re.compile(r"^_apis/tfvc/[a-z]+(/[0-9]+(/[a-z]+)?)?$")


class ClienteTfs:
    def __init__(self, config: Configuracao | None, sessao: Any = None, relogio: Callable[[], float] = time.monotonic, proxy: str = PROXY):
        self._config = config
        self._relogio = relogio
        self._pausa_ate = 0.0
        # A autenticação NTLM vale por conexão, e a sessão não é segura entre threads.
        self._trava = threading.Lock()
        if config is not None and sessao is None:
            sessao = requests.Session()
            sessao.trust_env = False
            sessao.auth = HttpNtlmAuth(config.usuario, config.senha)
            sessao.proxies = {"http": proxy, "https": proxy}
        self._sessao = sessao

    def json(self, caminho: str, params: dict[str, Any] | None = None) -> dict[str, Any]:
        def ler(resposta: Any) -> dict[str, Any]:
            try:
                return resposta.json()
            except ValueError:
                raise erros.ErroDoServidor(resposta.status_code) from None

        return self._pedir(caminho, params, "application/json", ler)

    def conteudo(self, caminho: str, params: dict[str, Any], limite: int) -> bytes:
        def ler(resposta: Any) -> bytes:
            dados = bytearray()
            for parte in resposta.iter_content(65536):
                dados += parte
                if len(dados) > limite:
                    raise erros.ArquivoGrandeDemais()
            return bytes(dados)

        return self._pedir(caminho, params, "application/octet-stream", ler)

    def _pedir(self, caminho: str, params: dict[str, Any] | None, aceita: str, ler: Callable[[Any], Any]) -> Any:
        if not _CAMINHO_API.match(caminho):
            raise ValueError(f"Caminho de API fora do padrão: {caminho}")
        if self._config is None:
            raise erros.NaoConfigurado()

        with self._trava:
            if self._relogio() < self._pausa_ate:
                raise erros.FalhaAutenticacao()
            try:
                resposta = self._sessao.get(
                    f"{self._config.base}/{caminho}",
                    params={**(params or {}), "api-version": VERSAO_API},
                    headers={"Accept": aceita},
                    timeout=TEMPO_LIMITE,
                    stream=True,
                    allow_redirects=False,  # um redirecionamento levaria a um endereço vindo do servidor
                )
            except requests.RequestException:
                raise erros.SemResposta() from None

            with resposta:
                if resposta.status_code == 401:
                    # Sem a pausa, cada chamada do agente seria uma tentativa a mais contra a conta no AD.
                    self._pausa_ate = self._relogio() + PAUSA_APOS_401
                    raise erros.FalhaAutenticacao()
                if resposta.status_code == 404:
                    raise erros.NaoEncontrado()
                if resposta.status_code != 200:
                    raise erros.ErroDoServidor(resposta.status_code)
                try:
                    return ler(resposta)
                except requests.RequestException:
                    raise erros.SemResposta() from None
