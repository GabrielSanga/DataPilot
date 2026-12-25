"""Envoltório comum das funções: falha conhecida vira mensagem ao agente, e cada chamada vira uma linha de registro."""

import functools
import json
import sys
import time
from collections.abc import Callable
from datetime import datetime
from typing import Any, TypeVar

from mcp.server.mcpserver import MCPServer
from mcp.server.mcpserver.exceptions import ToolError, UnexpectedToolError

from ..services.erros import PedidoInvalido
from ..services.limites import TETO_ARQUIVO
from ..tfs import erros

F = TypeVar("F", bound=Callable[..., Any])

_TETO_PARAMETROS = 2_000


def mensagem(erro: erros.ErroTfs) -> str:
    match erro:
        case erros.NaoConfigurado():
            return "O acesso ao TFS não está configurado neste ambiente. Quem administra o DataPilot precisa preencher o docker/.env e a senha do mcp-tfs."
        case erros.FalhaAutenticacao():
            return "O MCP não conseguiu se autenticar no TFS (usuário de serviço sem acesso, senha errada ou expirada). Novas tentativas ficam suspensas por 5 minutos."
        case erros.NaoEncontrado():
            return "O TFS não encontrou o que foi pedido."
        case erros.SemResposta():
            return "O TFS não respondeu. Tente de novo mais tarde."
        case erros.ArquivoGrandeDemais():
            return f"O arquivo passa de {TETO_ARQUIVO // (1024 * 1024)} MB e não é lido pelo MCP."
        case erros.ErroDoServidor(status=status):
            return f"O TFS devolveu um erro (HTTP {status}). Tente de novo mais tarde."
    return "Falha ao consultar o TFS."


def ferramenta(funcao: F) -> F:
    """Converte as falhas conhecidas em ToolError, que o agente lê; o resto o SDK trata como erro inesperado."""

    @functools.wraps(funcao)
    def envolvida(*args: Any, **kwargs: Any) -> Any:
        try:
            return funcao(*args, **kwargs)
        except PedidoInvalido as e:
            raise ToolError(str(e)) from e
        except erros.ErroTfs as e:
            raise ToolError(mensagem(e)) from e

    return envolvida  # type: ignore[return-value]


def registrar(funcao: str, parametros: dict[str, Any], resultado: str, inicio: float, saida: Any = None) -> None:
    """Uma linha JSON por chamada. Nunca leva o conteúdo da resposta nem a credencial."""
    texto_parametros = json.dumps(parametros, ensure_ascii=False, default=str)
    if len(texto_parametros) > _TETO_PARAMETROS:
        texto_parametros = texto_parametros[:_TETO_PARAMETROS] + "..."
    linha = {
        "hora": datetime.now().astimezone().isoformat(timespec="seconds"),
        "funcao": funcao,
        "parametros": texto_parametros,
        "resultado": resultado,
        "duracao_ms": round((time.monotonic() - inicio) * 1000),
    }
    print(json.dumps(linha, ensure_ascii=False), file=saida or sys.stdout, flush=True)


class ServidorRegistrado(MCPServer):
    """MCPServer que registra toda chamada de função, inclusive as recusadas na validação dos parâmetros."""

    async def call_tool(self, name: str, arguments: dict[str, Any], context: Any = None) -> Any:
        inicio, resultado = time.monotonic(), "ok"
        try:
            return await super().call_tool(name, arguments, context)
        except UnexpectedToolError:
            resultado = "erro inesperado"
            raise
        except ToolError as e:
            # O SDK envolve o ToolError da função em outro; o tipo útil é a primeira causa que não é ToolError.
            causa: BaseException = e
            while isinstance(causa, ToolError) and causa.__cause__ is not None:
                causa = causa.__cause__
            resultado = "recusado" if isinstance(causa, ToolError) else type(causa).__name__
            raise
        finally:
            registrar(name, arguments, resultado, inicio)
