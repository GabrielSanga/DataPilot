"""Regras de busca de changesets: período no fuso de São Paulo, filtros feitos aqui (o TFS 2015 não filtra comentário) e ordem."""

import re
from collections.abc import Callable
from datetime import date, datetime, time, timedelta, timezone
from typing import Any
from zoneinfo import ZoneInfo

from ..models.changeset import Changeset, DetalheChangeset, ListaChangesets, Mudanca
from ..tfs import erros
from .erros import PedidoInvalido
from .limites import PERIODO_MAXIMO_DIAS, TETO_RESPOSTA, TETO_VARREDURA

FUSO = ZoneInfo("America/Sao_Paulo")
PAGINA = 100

_FRACAO = re.compile(r"\.(\d{6})\d+")


def _hoje() -> date:
    return datetime.now(FUSO).date()


def data_utc(texto: str) -> datetime:
    # O TFS pode mandar mais de seis casas na fração de segundo, que o fromisoformat não aceita.
    return datetime.fromisoformat(_FRACAO.sub(r".\1", texto).replace("Z", "+00:00"))


def para_changeset(item: dict[str, Any]) -> Changeset:
    autor = item.get("author") or {}
    return Changeset(
        id=item["changesetId"],
        autor=str(autor.get("displayName", "")),
        autor_login=str(autor.get("uniqueName", "")),
        data=data_utc(item["createdDate"]).astimezone(FUSO).strftime("%Y-%m-%d %H:%M"),
        comentario=str(item.get("comment") or ""),
    )


def padrao_sl(sl: int) -> re.Pattern[str]:
    """`SL 123` casa com `SL 123 V ...` e `sl123`, mas não com `SL 1234` nem `XSL 123`."""
    return re.compile(rf"(?<![A-Za-z0-9])SL\s*{sl}(?![0-9])", re.IGNORECASE)


class ServicoChangesets:
    def __init__(self, cliente: Any, hoje: Callable[[], date] = _hoje):
        self._cliente = cliente
        self._hoje = hoje

    def listar(self, de: date | None, ate: date | None, sl: int | None, texto: str | None, autor: str | None, caminho: str | None, quantidade: int) -> ListaChangesets:
        ate = ate or self._hoje()
        de = de or ate
        if de > ate:
            raise PedidoInvalido("A data inicial é depois da data final.")
        if (ate - de).days + 1 > PERIODO_MAXIMO_DIAS:
            raise PedidoInvalido(f"O período máximo é de {PERIODO_MAXIMO_DIAS} dias. Peça um período menor.")

        inicio = datetime.combine(de, time.min, FUSO).astimezone(timezone.utc)
        fim = datetime.combine(ate + timedelta(days=1), time.min, FUSO).astimezone(timezone.utc)
        # Um dia de folga de cada lado: o resultado não depende de como o TFS interpreta o fuso do filtro.
        criterios = {
            "searchCriteria.fromDate": (de - timedelta(days=1)).isoformat(),
            "searchCriteria.toDate": (ate + timedelta(days=2)).isoformat(),
        }
        if autor:
            criterios["searchCriteria.author"] = autor
        if caminho:
            criterios["searchCriteria.itemPath"] = caminho

        regra_sl = padrao_sl(sl) if sl is not None else None
        trecho = texto.casefold() if texto else None
        achados = []
        for item in self._varrer(criterios):
            comentario = str(item.get("comment") or "")
            if not inicio <= data_utc(item["createdDate"]) < fim:
                continue
            if regra_sl and not regra_sl.search(comentario):
                continue
            if trecho and trecho not in comentario.casefold():
                continue
            achados.append(para_changeset(item))

        achados.sort(key=lambda c: c.id, reverse=True)
        aviso = None
        if len(achados) > quantidade:
            aviso = f"Mostrando os {quantidade} mais novos de {len(achados)}. Use filtros ou aumente a quantidade (máximo 200)."
        return ListaChangesets(changesets=achados[:quantidade], total_encontrado=len(achados), aviso=aviso)

    def historico(self, caminho: str, quantidade: int) -> ListaChangesets:
        try:
            dados = self._cliente.json("_apis/tfvc/changesets", {"searchCriteria.itemPath": caminho, "$top": quantidade})
        except erros.NaoEncontrado:
            raise PedidoInvalido(f"O caminho {caminho} não existe no TFS.") from None
        itens = sorted((para_changeset(i) for i in dados.get("value", [])), key=lambda c: c.id, reverse=True)
        return ListaChangesets(changesets=itens[:quantidade], total_encontrado=len(itens))

    def ver(self, id: int, a_partir_do_arquivo: int) -> DetalheChangeset:
        try:
            base = para_changeset(self._cliente.json(f"_apis/tfvc/changesets/{id}"))
        except erros.NaoEncontrado:
            raise PedidoInvalido(f"O changeset {id} não foi encontrado.") from None
        mudancas = self.mudancas(id)

        arquivos, usado, proximo = [], 0, None
        for indice in range(a_partir_do_arquivo, len(mudancas)):
            tamanho = len(mudancas[indice].model_dump_json())
            if arquivos and usado + tamanho > TETO_RESPOSTA:
                proximo = indice
                break
            arquivos.append(mudancas[indice])
            usado += tamanho
        aviso = None
        if proximo is not None:
            aviso = f"Lista cortada no arquivo {proximo} de {len(mudancas)}. Peça de novo com a_partir_do_arquivo={proximo}."
        return DetalheChangeset(**base.model_dump(), total_arquivos=len(mudancas), arquivos=arquivos, continuar_a_partir_do_arquivo=proximo, aviso=aviso)

    def mudancas(self, id: int) -> list[Mudanca]:
        """Todos os arquivos do changeset, na ordem do TFS."""
        resultado, salto = [], 0
        while True:
            pagina = self._cliente.json(f"_apis/tfvc/changesets/{id}/changes", {"$top": PAGINA, "$skip": salto}).get("value", [])
            for mudanca in pagina:
                tipos = [t.strip() for t in str(mudanca.get("changeType", "")).split(",") if t.strip()]
                anterior = mudanca.get("sourceServerItem") if "rename" in tipos else None
                resultado.append(Mudanca(caminho=mudanca["item"]["path"], tipos=tipos, caminho_anterior=anterior))
            if len(pagina) < PAGINA:
                return resultado
            salto += PAGINA

    def _varrer(self, criterios: dict[str, Any]) -> list[dict[str, Any]]:
        itens, salto = [], 0
        while True:
            pagina = self._cliente.json("_apis/tfvc/changesets", {**criterios, "$top": PAGINA, "$skip": salto}).get("value", [])
            itens.extend(pagina)
            if len(itens) > TETO_VARREDURA:
                raise PedidoInvalido(f"O período tem mais de {TETO_VARREDURA} changesets. Use um período, caminho ou autor mais restrito.")
            if len(pagina) < PAGINA:
                return itens
            salto += PAGINA
