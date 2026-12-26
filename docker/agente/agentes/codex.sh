# Codex. Cria o proprio ID da sessao: em "novo", $1 e o ID do lancamento pendente do painel.
#
# --no-daemon: sem ele, um processo compartilhado entre as sessoes daria ao hook as variaveis de outro terminal e continuaria com a conversa aberta depois de o terminal fechar.

# O ID do lancamento vai para o hook, que o grava para o painel vincular a sessao.
novo() {
  export DATAPILOT_LANCAMENTO="$1"
  exec codex --no-daemon
}

retomar() {
  exec codex resume --no-daemon "$1"
}
