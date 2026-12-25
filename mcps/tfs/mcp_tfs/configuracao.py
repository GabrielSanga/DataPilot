"""Configuração do acesso ao TFS: endereço, coleção e usuário do ambiente; a senha de um arquivo montado só neste container."""

import os
import re
from collections.abc import Mapping
from dataclasses import dataclass, field
from pathlib import Path
from urllib.parse import quote

ARQUIVO_SENHA = Path("/run/segredos/tfs_senha")

_URL = re.compile(r"^https?://[^\s/?#]+(/[^\s?#]*)?$")
_COLECAO = re.compile(r"^[A-Za-z0-9_.-]{1,64}$")


@dataclass(frozen=True)
class Configuracao:
    url: str
    colecao: str
    usuario: str
    senha: str = field(repr=False)

    @property
    def base(self) -> str:
        """Endereço da coleção. Toda requisição parte daqui."""
        return f"{self.url.rstrip('/')}/{quote(self.colecao)}"


def carregar(ambiente: Mapping[str, str] | None = None, arquivo_senha: Path = ARQUIVO_SENHA) -> tuple[Configuracao | None, list[str]]:
    """Devolve a configuração, ou None e a lista do que falta. A lista traz só nomes, nunca valores."""
    ambiente = os.environ if ambiente is None else ambiente
    url = ambiente.get("TFS_URL", "").strip()
    colecao = ambiente.get("TFS_COLECAO", "").strip()
    usuario = ambiente.get("TFS_USUARIO", "").strip()
    try:
        # utf-8-sig: o Set-Content -Encoding utf8 do PowerShell 5.1 grava BOM, que viraria parte da senha.
        senha = arquivo_senha.read_text(encoding="utf-8-sig").rstrip("\r\n")
    except OSError:
        senha = ""

    faltas = []
    if not _URL.match(url):
        faltas.append("TFS_URL (ex.: http://servidor:8080/tfs)")
    if not _COLECAO.match(colecao):
        faltas.append("TFS_COLECAO (ex.: Projects)")
    if not usuario:
        faltas.append("TFS_USUARIO (ex.: DOMINIO\\usuario)")
    if not senha:
        faltas.append(f"senha em {arquivo_senha}")
    if faltas:
        return None, faltas
    return Configuracao(url, colecao, usuario, senha), []
