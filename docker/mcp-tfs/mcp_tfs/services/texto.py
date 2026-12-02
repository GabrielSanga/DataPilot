"""Decodificação dos arquivos legados do TFS e detecção de binário."""

import codecs

_AMOSTRA_BINARIO = 8192


def decodificar(dados: bytes) -> str | None:
    """Texto do arquivo, ou None se ele for binário. Ordem: BOM, UTF-8 estrito, Windows-1252."""
    if dados.startswith(codecs.BOM_UTF8):
        return dados[len(codecs.BOM_UTF8):].decode("utf-8", errors="replace")
    if dados.startswith((codecs.BOM_UTF16_LE, codecs.BOM_UTF16_BE)):
        return dados.decode("utf-16", errors="replace")
    if b"\x00" in dados[:_AMOSTRA_BINARIO]:
        return None
    try:
        return dados.decode("utf-8")
    except UnicodeDecodeError:
        # Windows-1252 deixa cinco bytes sem caractere; eles viram o caractere de substituição.
        return dados.decode("cp1252", errors="replace")
