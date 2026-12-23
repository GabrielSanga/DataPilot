"""Tipos dos parâmetros das funções. O servidor MCP valida com eles antes de chamar a função: entrada inválida nunca chega ao service."""

import re
from datetime import date
from typing import Annotated

from pydantic import AfterValidator, Field

_DATA = re.compile(r"^\d{4}-\d{2}-\d{2}$")


def _caminho(valor: str) -> str:
    if any(ord(c) < 32 or ord(c) == 127 for c in valor):
        raise ValueError("o caminho tem caractere de controle")
    if ".." in valor:
        raise ValueError("o caminho não pode ter '..'")
    return valor


def _data(valor: str) -> date:
    if not _DATA.match(valor):
        raise ValueError("use o formato AAAA-MM-DD")
    return date.fromisoformat(valor)  # recusa datas que não existem, como 2026-02-30


NumeroChangeset = Annotated[int, Field(ge=1, le=2_147_483_647, description="Número do changeset, ex.: 130629.")]
NumeroSl = Annotated[int, Field(ge=1, le=999_999_999, description="Número da SL do helpdesk, como aparece no comentário 'SL 819234 V 3.26.10.10'.")]
Caminho = Annotated[str, Field(min_length=3, max_length=400, pattern=r"^\$/", description="Caminho no TFVC, começando com $/, ex.: $/Compras/Pedido.cs."), AfterValidator(_caminho)]
Data = Annotated[str, Field(description="Data no formato AAAA-MM-DD."), AfterValidator(_data)]
Texto = Annotated[str, Field(min_length=1, max_length=200)]
Quantidade = Annotated[int, Field(ge=1, le=200)]
Contexto = Annotated[int, Field(ge=0, le=50, description="Linhas de contexto em volta de cada mudança.")]
Indice = Annotated[int, Field(ge=0, description="Posição do arquivo onde continuar, como a resposta anterior indicou.")]
Linha = Annotated[int, Field(ge=1)]
