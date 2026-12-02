"""Funções de leitura de conteúdo: diff de um changeset e trecho de um arquivo."""

from typing import Annotated

from mcp.server.mcpserver import MCPServer
from pydantic import Field

from ..models.diff import ResultadoDiff, TrechoArquivo
from ..services.arquivos import ServicoArquivos
from ..services.diff import ServicoDiff
from .parametros import Caminho, Contexto, Indice, Linha, NumeroChangeset
from .registro import ferramenta


def registrar(servidor: MCPServer, diff: ServicoDiff, arquivos: ServicoArquivos) -> None:
    @servidor.tool(description=(
        "Mostra o diff unificado de cada arquivo de um changeset do TFS contra a versão anterior do mesmo arquivo "
        "(no caminho antigo, se houve renomeação). Arquivo incluído aparece inteiro como acrescentado; excluído, inteiro como removido; "
        "binário só é marcado como alterado. Use `arquivos` para ver só alguns caminhos. Se a resposta disser que faltam arquivos, "
        "peça de novo com `a_partir_do_arquivo`."
    ))
    @ferramenta
    def diff_changeset(changeset: NumeroChangeset, arquivos: Annotated[list[Caminho], Field(max_length=50)] | None = None,
                       contexto: Contexto = 3, a_partir_do_arquivo: Indice = 0) -> ResultadoDiff:
        return diff.diff(changeset, arquivos, contexto, a_partir_do_arquivo)

    @servidor.tool(description=(
        "Lê um arquivo do TFVC ($/Projeto/...) na versão de um changeset, ou na mais recente se `changeset` não for informado, "
        "com as linhas numeradas. Use `linha_inicial` e `linha_final` para ver o contexto em volta de um diff. "
        "Se a resposta trouxer `continuar_da_linha`, peça de novo a partir dela."
    ))
    @ferramenta
    def ler_arquivo(caminho: Caminho, changeset: NumeroChangeset | None = None, linha_inicial: Linha = 1,
                    linha_final: Linha | None = None) -> TrechoArquivo:
        return arquivos.ler(caminho, changeset, linha_inicial, linha_final)
