"""Regra das camadas: as dependências só descem (tools -> services -> tfs; todos podem usar models)."""

import ast
from pathlib import Path

PACOTE = Path(__file__).resolve().parent.parent / "mcp_tfs"

PROIBIDOS = {
    "services": ("mcp_tfs.tools", "mcp"),
    "tfs": ("mcp_tfs.services", "mcp_tfs.tools", "mcp"),
    "models": ("mcp_tfs.services", "mcp_tfs.tools", "mcp_tfs.tfs", "mcp"),
}


def _importados(arquivo: Path, raiz: Path) -> set[str]:
    partes = ["mcp_tfs", *arquivo.relative_to(raiz).with_suffix("").parts]
    nomes = set()
    for no in ast.walk(ast.parse(arquivo.read_text(encoding="utf-8"))):
        if isinstance(no, ast.Import):
            nomes.update(a.name for a in no.names)
        elif isinstance(no, ast.ImportFrom):
            if no.level:
                base = partes[: len(partes) - no.level]
                nomes.add(".".join(base + ([no.module] if no.module else [])))
            else:
                nomes.add(no.module or "")
    return nomes


def violacoes(raiz: Path = PACOTE) -> list[str]:
    encontradas = []
    for camada, proibidos in PROIBIDOS.items():
        for arquivo in sorted((raiz / camada).rglob("*.py")):
            for nome in _importados(arquivo, raiz):
                if any(nome == p or nome.startswith(p + ".") for p in proibidos):
                    encontradas.append(f"{arquivo.relative_to(raiz)} importa {nome}")
    return encontradas


def test_camadas_respeitam_as_dependencias():
    assert violacoes() == []


def test_import_proibido_e_detectado(tmp_path):
    for camada in PROIBIDOS:
        (tmp_path / camada).mkdir()
    (tmp_path / "services" / "ruim.py").write_text("from ..tools import registro\nimport mcp.server\n", encoding="utf-8")
    (tmp_path / "tfs" / "ruim.py").write_text("from ..services.diff import ServicoDiff\n", encoding="utf-8")
    assert sorted(violacoes(tmp_path)) == [
        "services/ruim.py importa mcp.server",
        "services/ruim.py importa mcp_tfs.tools",
        "tfs/ruim.py importa mcp_tfs.services.diff",
    ]
