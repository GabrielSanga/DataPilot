"""Formato das respostas sobre changesets. Só estes campos chegam ao agente: nenhuma URL do TFS passa adiante."""

from pydantic import BaseModel


class Changeset(BaseModel):
    id: int
    autor: str
    autor_login: str
    data: str  # "AAAA-MM-DD HH:MM", no fuso de São Paulo
    comentario: str


class ListaChangesets(BaseModel):
    changesets: list[Changeset]
    total_encontrado: int
    aviso: str | None = None


class Mudanca(BaseModel):
    caminho: str
    tipos: list[str]  # como o TFS informa: add, edit, delete, rename, encoding...
    caminho_anterior: str | None = None  # só na renomeação


class DetalheChangeset(Changeset):
    total_arquivos: int
    arquivos: list[Mudanca]
    continuar_a_partir_do_arquivo: int | None = None
    aviso: str | None = None
