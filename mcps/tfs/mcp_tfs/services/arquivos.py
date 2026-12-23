"""Leitura de um arquivo do TFVC numa versão, por intervalo de linhas."""

from typing import Any

from ..models.diff import TrechoArquivo
from ..tfs import erros
from .erros import PedidoInvalido
from .limites import TETO_ARQUIVO, TETO_RESPOSTA
from .texto import decodificar


class ServicoArquivos:
    def __init__(self, cliente: Any):
        self._cliente = cliente

    def baixar(self, caminho: str, changeset: int | None) -> bytes:
        """Bytes do arquivo na versão do changeset (None = mais recente). Levanta NaoEncontrado e ArquivoGrandeDemais."""
        params: dict[str, Any] = {"path": caminho}
        if changeset is not None:
            # shortcut: manda os nomes da 1.0 e os das versões novas da API; deixar só os confirmados no spike 1.3.
            params |= {"versionType": "Changeset", "version": str(changeset),
                       "versionDescriptor.versionType": "Changeset", "versionDescriptor.version": str(changeset)}
        return self._cliente.conteudo("_apis/tfvc/items", params, TETO_ARQUIVO)

    def ler(self, caminho: str, changeset: int | None, linha_inicial: int, linha_final: int | None) -> TrechoArquivo:
        versao = f"na versão do changeset {changeset}" if changeset else "na versão mais recente"
        try:
            dados = self.baixar(caminho, changeset)
        except erros.NaoEncontrado:
            raise PedidoInvalido(f"O arquivo {caminho} não existe {versao}.") from None
        except erros.ArquivoGrandeDemais:
            raise PedidoInvalido(f"O arquivo {caminho} passa de {TETO_ARQUIVO // (1024 * 1024)} MB e não é lido pelo MCP.") from None
        texto = decodificar(dados)
        if texto is None:
            raise PedidoInvalido(f"O arquivo {caminho} é binário.")

        linhas = texto.splitlines()
        total = len(linhas)
        fim = min(linha_final or total, total)
        if linha_inicial > max(total, 1) or (linha_final is not None and linha_final < linha_inicial):
            raise PedidoInvalido(f"Intervalo de linhas inválido: o arquivo tem {total} linhas.")

        saida, usado, proxima = [], 0, None
        for numero in range(linha_inicial, fim + 1):
            linha = f"{numero:>6}  {linhas[numero - 1]}"
            if saida and usado + len(linha) + 1 > TETO_RESPOSTA:
                proxima = numero
                break
            saida.append(linha[: TETO_RESPOSTA])
            usado += len(linha) + 1
        ultima = proxima - 1 if proxima else fim
        return TrechoArquivo(caminho=caminho, changeset=changeset, linha_inicial=linha_inicial, linha_final=ultima,
                             total_linhas=total, conteudo="\n".join(saida), continuar_da_linha=proxima)
