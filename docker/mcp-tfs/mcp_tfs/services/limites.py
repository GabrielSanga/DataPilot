"""Limites que protegem o contexto do agente e o próprio TFS."""

TETO_RESPOSTA = 60_000  # caracteres por resposta
TETO_ARQUIVO = 2 * 1024 * 1024  # bytes baixados por arquivo
PERIODO_MAXIMO_DIAS = 31
TETO_VARREDURA = 2_000  # changesets lidos numa listagem
