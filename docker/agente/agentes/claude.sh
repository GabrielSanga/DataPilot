# Claude Code. Aceita o ID da sessao escolhido pelo painel ($1).

novo() {
  exec claude --session-id "$1"
}

# O Claude so grava a conversa depois da primeira mensagem. Se a retomada falha logo, a sessao foi fechada antes disso: inicia como nova, com o mesmo identificador.
retomar() {
  local inicio="${SECONDS}"
  local codigo

  claude --resume "$1"
  codigo=$?
  if (( codigo != 0 && SECONDS - inicio < 30 )); then
    echo 'A conversa ainda nao tem mensagens. Iniciando a sessao com o mesmo identificador.'
    novo "$1"
  fi
  exit "${codigo}"
}
