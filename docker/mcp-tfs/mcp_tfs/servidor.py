"""Monta o servidor MCP de leitura do TFS e o sobe em HTTP na porta 8000, caminho /mcp."""

import sys

from mcp.server.transport_security import TransportSecuritySettings

from .configuracao import Configuracao, carregar
from .services.arquivos import ServicoArquivos
from .services.changesets import ServicoChangesets
from .services.diff import ServicoDiff
from .tfs.client import ClienteTfs
from .tools import arquivos as tools_arquivos
from .tools import changesets as tools_changesets
from .tools.registro import ServidorRegistrado

PORTA = 8000
NOME_NA_REDE = "mcp-tfs"

INSTRUCOES = (
    "Leitura somente do TFS da empresa (TFVC), para revisão de código depois do check-in. "
    "Fluxo típico: listar_changesets com a SL e o período, depois diff_changeset no número achado; "
    "ler_arquivo e historico_arquivo dão contexto. Nada aqui altera o TFS."
)


def criar(config: Configuracao | None, cliente: ClienteTfs | None = None) -> ServidorRegistrado:
    cliente = cliente or ClienteTfs(config)
    changesets = ServicoChangesets(cliente)
    arquivos = ServicoArquivos(cliente)
    servidor = ServidorRegistrado(name="tfs", instructions=INSTRUCOES)
    tools_changesets.registrar(servidor, changesets)
    tools_arquivos.registrar(servidor, ServicoDiff(changesets, arquivos), arquivos)
    return servidor


def main() -> None:
    config, faltas = carregar()
    if faltas:
        print("Acesso ao TFS não configurado. Falta: " + "; ".join(faltas), file=sys.stderr, flush=True)
    criar(config).run(
        "streamable-http",
        host="0.0.0.0",
        port=PORTA,
        streamable_http_path="/mcp",
        stateless_http=True,
        # Só aceita o nome do serviço na rede interna, contra DNS rebinding.
        transport_security=TransportSecuritySettings(allowed_hosts=[NOME_NA_REDE, f"{NOME_NA_REDE}:*"]),
    )


if __name__ == "__main__":
    main()
