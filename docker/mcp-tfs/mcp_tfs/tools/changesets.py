"""Funções de busca: listar changesets, ver um changeset e o histórico de um arquivo."""

from mcp.server.mcpserver import MCPServer

from ..models.changeset import DetalheChangeset, ListaChangesets
from ..services.changesets import ServicoChangesets
from .parametros import Caminho, Data, Indice, NumeroChangeset, NumeroSl, Quantidade, Texto
from .registro import ferramenta


def registrar(servidor: MCPServer, servico: ServicoChangesets) -> None:
    @servidor.tool(description=(
        "Lista os changesets do TFS (TFVC) num período, do mais novo para o mais antigo. "
        "Sem datas, usa o dia de hoje (fuso de São Paulo); o período máximo é de 31 dias. "
        "Para achar o changeset de uma solicitação do helpdesk, passe o número da SL em `sl`: "
        "o comentário segue o padrão 'SL 819234 V 3.26.10.10' e o número tem de ser exato. "
        "Também filtra por um texto do comentário, pelo autor e por um caminho do TFVC ($/Projeto/...). "
        "Depois use ver_changeset ou diff_changeset com o número encontrado."
    ))
    @ferramenta
    def listar_changesets(de: Data | None = None, ate: Data | None = None, sl: NumeroSl | None = None,
                          texto: Texto | None = None, autor: Texto | None = None, caminho: Caminho | None = None,
                          quantidade: Quantidade = 50) -> ListaChangesets:
        return servico.listar(de, ate, sl, texto, autor, caminho, quantidade)

    @servidor.tool(description=(
        "Mostra um changeset do TFS: autor, data, comentário inteiro e os arquivos alterados com o tipo de mudança "
        "(add, edit, delete, rename; na renomeação, o caminho anterior). Se a lista for cortada, peça de novo com "
        "`a_partir_do_arquivo` indicado na resposta."
    ))
    @ferramenta
    def ver_changeset(changeset: NumeroChangeset, a_partir_do_arquivo: Indice = 0) -> DetalheChangeset:
        return servico.ver(changeset, a_partir_do_arquivo)

    @servidor.tool(description=(
        "Lista os changesets que alteraram um arquivo ou pasta do TFVC ($/Projeto/...), do mais novo para o mais antigo, "
        "com o comentário de cada um. Útil para saber se um trecho já foi mexido antes e em qual SL."
    ))
    @ferramenta
    def historico_arquivo(caminho: Caminho, quantidade: Quantidade = 20) -> ListaChangesets:
        return servico.historico(caminho, quantidade)
