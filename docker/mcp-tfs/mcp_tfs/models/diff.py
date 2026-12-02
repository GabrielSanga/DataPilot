"""Formato das respostas de diff e de leitura de arquivo."""

from pydantic import BaseModel


class DiffArquivo(BaseModel):
    caminho: str
    caminho_anterior: str | None = None
    tipos: list[str]
    binario: bool = False
    diff: str | None = None  # diff unificado; vazio quando o conteúdo não mudou
    aviso: str | None = None


class ResultadoDiff(BaseModel):
    changeset: int
    total_arquivos: int
    arquivos: list[DiffArquivo]
    arquivos_restantes: list[str] = []
    continuar_a_partir_do_arquivo: int | None = None
    aviso: str | None = None


class TrechoArquivo(BaseModel):
    caminho: str
    changeset: int | None  # None = versão mais recente
    linha_inicial: int
    linha_final: int
    total_linhas: int
    conteudo: str  # linhas numeradas
    continuar_da_linha: int | None = None
