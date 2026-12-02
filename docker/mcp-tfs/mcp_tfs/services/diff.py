"""Diff de cada arquivo de um changeset contra a versão anterior: a versão no changeset `id - 1`, no caminho de origem quando houve renomeação."""

import difflib

from ..models.changeset import Mudanca
from ..models.diff import DiffArquivo, ResultadoDiff
from ..tfs import erros
from .arquivos import ServicoArquivos
from .changesets import ServicoChangesets
from .erros import PedidoInvalido
from .limites import TETO_ARQUIVO, TETO_RESPOSTA
from .texto import decodificar

_LISTA_RESTANTES = 100
_SEM_VERSAO_ANTERIOR = {"add", "branch", "undelete"}


class ServicoDiff:
    def __init__(self, changesets: ServicoChangesets, arquivos: ServicoArquivos):
        self._changesets = changesets
        self._arquivos = arquivos

    def diff(self, id: int, arquivos: list[str] | None, contexto: int, a_partir_do_arquivo: int) -> ResultadoDiff:
        try:
            mudancas = self._changesets.mudancas(id)
        except erros.NaoEncontrado:
            raise PedidoInvalido(f"O changeset {id} não foi encontrado.") from None

        avisos = []
        if arquivos:
            # Caminhos do TFVC não diferenciam maiúsculas de minúsculas.
            pedidos = {a.casefold(): a for a in arquivos}
            mudancas = [m for m in mudancas if m.caminho.casefold() in pedidos]
            fora = sorted(set(pedidos) - {m.caminho.casefold() for m in mudancas})
            if fora:
                avisos.append("Não fazem parte do changeset: " + ", ".join(pedidos[f] for f in fora))

        resultado, usado, proximo = [], 0, None
        for indice in range(a_partir_do_arquivo, len(mudancas)):
            item = self._diff_arquivo(id, mudancas[indice], contexto)
            tamanho = len(item.diff or "")
            if resultado and usado + tamanho > TETO_RESPOSTA:
                proximo = indice
                break
            if tamanho > TETO_RESPOSTA:
                item.diff = item.diff[: item.diff.rfind("\n", 0, TETO_RESPOSTA) + 1]
                item.aviso = "Diff cortado por ser grande demais. Use ler_arquivo com um intervalo de linhas para ver o resto."
                tamanho = len(item.diff)
            resultado.append(item)
            usado += tamanho

        restantes = [m.caminho for m in mudancas[proximo:]] if proximo is not None else []
        if proximo is not None:
            avisos.append(f"Faltam {len(restantes)} arquivos. Peça de novo com a_partir_do_arquivo={proximo}.")
        return ResultadoDiff(changeset=id, total_arquivos=len(mudancas), arquivos=resultado,
                             arquivos_restantes=restantes[:_LISTA_RESTANTES], continuar_a_partir_do_arquivo=proximo,
                             aviso=" ".join(avisos) or None)

    def _diff_arquivo(self, id: int, mudanca: Mudanca, contexto: int) -> DiffArquivo:
        saida = DiffArquivo(caminho=mudanca.caminho, caminho_anterior=mudanca.caminho_anterior, tipos=mudanca.tipos)
        anterior_caminho = mudanca.caminho_anterior or mudanca.caminho
        try:
            antes = b"" if _SEM_VERSAO_ANTERIOR & set(mudanca.tipos) else self._baixar(anterior_caminho, id - 1)
            depois = b"" if "delete" in mudanca.tipos else self._baixar(mudanca.caminho, id)
        except erros.ArquivoGrandeDemais:
            saida.aviso = f"Arquivo maior que {TETO_ARQUIVO // (1024 * 1024)} MB: o diff não foi gerado. Use ler_arquivo com um intervalo de linhas."
            return saida

        texto_antes, texto_depois = decodificar(antes), decodificar(depois)
        if texto_antes is None or texto_depois is None:
            saida.binario = True
            saida.aviso = "Arquivo binário alterado; o conteúdo não é mostrado."
            return saida

        linhas = difflib.unified_diff(texto_antes.splitlines(), texto_depois.splitlines(),
                                      fromfile=f"{anterior_caminho};C{id - 1}", tofile=f"{mudanca.caminho};C{id}",
                                      n=contexto, lineterm="")
        saida.diff = "\n".join(linhas)
        if not saida.diff:
            saida.aviso = "Sem diferença de conteúdo."
        return saida

    def _baixar(self, caminho: str, changeset: int) -> bytes:
        try:
            return self._arquivos.baixar(caminho, changeset)
        except erros.NaoEncontrado:
            return b""  # o arquivo não existia na versão: o diff mostra tudo como incluído ou excluído
