"""Falsos do TFS para os testes: um cliente em memória e uma sessão HTTP falsa."""

import re
from typing import Any

from mcp_tfs.tfs import erros

URL_DO_SERVIDOR = "http://localhost:8080/tfs/Projects/_apis/tfvc/changesets/1"


def item(id: int, comentario: str, criado_utc: str, autor: str = "Fulano de Tal", caminhos: tuple[str, ...] = ("$/Compras/Pedido.cs",)) -> dict[str, Any]:
    """Changeset como o TFS devolve, inclusive os links com localhost que nunca podem chegar ao agente."""
    return {
        "changesetId": id,
        "url": URL_DO_SERVIDOR,
        "author": {"displayName": autor, "uniqueName": f"DATAVALE\\{autor.split()[0].lower()}", "url": URL_DO_SERVIDOR, "imageUrl": URL_DO_SERVIDOR},
        "checkedInBy": {"displayName": autor, "url": URL_DO_SERVIDOR},
        "createdDate": criado_utc,
        "comment": comentario,
        "_caminhos": caminhos,
    }


def mudanca(caminho: str, tipo: str, origem: str | None = None) -> dict[str, Any]:
    dados = {"item": {"path": caminho, "version": 1, "url": URL_DO_SERVIDOR}, "changeType": tipo}
    if origem:
        dados["sourceServerItem"] = origem
    return dados


class ClienteFalso:
    def __init__(self, changesets: list[dict] | None = None, mudancas: dict[int, list[dict]] | None = None,
                 arquivos: dict[tuple[str, int | None], bytes] | None = None, erro: Exception | None = None):
        self.changesets = changesets or []
        self.mudancas = mudancas or {}
        self.arquivos = arquivos or {}
        self.erro = erro
        self.pedidos: list[tuple[str, dict]] = []

    def json(self, caminho: str, params: dict | None = None) -> dict:
        params = dict(params or {})
        self.pedidos.append((caminho, params))
        if self.erro:
            raise self.erro
        if caminho == "_apis/tfvc/changesets":
            itens = sorted(self.changesets, key=lambda i: i["changesetId"], reverse=True)  # ordem padrão do TFS
            if "searchCriteria.itemPath" in params:
                prefixo = params["searchCriteria.itemPath"].casefold()
                itens = [i for i in itens if any(c.casefold().startswith(prefixo) for c in i["_caminhos"])]
            salto, topo = int(params.get("$skip", 0)), int(params.get("$top", 100))
            return {"value": [self._limpo(i) for i in itens[salto:salto + topo]]}
        achado = re.fullmatch(r"_apis/tfvc/changesets/(\d+)(/changes)?", caminho)
        if achado:
            id = int(achado.group(1))
            if achado.group(2):
                if id not in self.mudancas:
                    raise erros.NaoEncontrado()
                salto, topo = int(params.get("$skip", 0)), int(params.get("$top", 100))
                return {"value": self.mudancas[id][salto:salto + topo]}
            for i in self.changesets:
                if i["changesetId"] == id:
                    return self._limpo(i)
            raise erros.NaoEncontrado()
        raise AssertionError(f"caminho inesperado: {caminho}")

    def conteudo(self, caminho: str, params: dict, limite: int) -> bytes:
        self.pedidos.append((caminho, dict(params)))
        if self.erro:
            raise self.erro
        versao = int(params["version"]) if "version" in params else None
        chave = (params["path"], versao)
        if chave not in self.arquivos:
            # Na versão de um changeset, vale a última versão até ele.
            anteriores = [v for (p, v) in self.arquivos if p == params["path"] and v is not None and versao is not None and v <= versao]
            if not anteriores:
                raise erros.NaoEncontrado()
            chave = (params["path"], max(anteriores))
        dados = self.arquivos[chave]
        if len(dados) > limite:
            raise erros.ArquivoGrandeDemais()
        return dados

    @staticmethod
    def _limpo(i: dict) -> dict:
        return {k: v for k, v in i.items() if not k.startswith("_")}


class RespostaFalsa:
    def __init__(self, status: int = 200, corpo: Any = None, partes: list[bytes] | None = None):
        self.status_code = status
        self._corpo = corpo
        self._partes = partes or []

    def json(self) -> Any:
        if isinstance(self._corpo, Exception):
            raise self._corpo
        return self._corpo

    def iter_content(self, tamanho: int):
        yield from self._partes

    def __enter__(self):
        return self

    def __exit__(self, *_):
        return False


class SessaoFalsa:
    def __init__(self, *respostas: Any):
        self.respostas = list(respostas)
        self.chamadas: list[dict] = []

    def get(self, url: str, **kwargs: Any) -> Any:
        self.chamadas.append({"url": url, **kwargs})
        resposta = self.respostas.pop(0) if len(self.respostas) > 1 else self.respostas[0]
        if isinstance(resposta, Exception):
            raise resposta
        return resposta
