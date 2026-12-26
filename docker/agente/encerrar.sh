#!/bin/bash
#
# Encerra os agentes das sessoes informadas. Fechar o terminal no Windows encerra so o "docker exec": o agente continuaria rodando aqui, com a conversa aberta.
#
# Uso:
#   encerrar.sh <guid>...
#
# O GUID e o --sessao com que o abrir.sh foi chamado, ou o da sessao que nasceu desse lancamento.

readonly STATUS='/status'
readonly FORMATO_GUID='^[0-9a-fA-F]{8}-([0-9a-fA-F]{4}-){3}[0-9a-fA-F]{12}$'
readonly TENTATIVAS=25 # de 0,2 s cada

# Escreve o GUID do lancamento de onde nasceu a sessao $1, se houver.
lancamento_da_sessao() {
  sed -n 's/.*"lancamento":"\([0-9a-fA-F-]*\)".*/\1/p' "${STATUS}/$1.json" 2>/dev/null
}

# Escreve as sessoes de terminal (sid) dos processos abertos com o GUID $1.
terminais_do_guid() {
  local processo
  for processo in $(grep -lsizx "DATAPILOT_SESSAO=$1" /proc/[0-9]*/environ | cut -d/ -f3); do
    ps -o sid= -p "${processo}"
  done | sort -u
}

# Avisa que o terminal $1 fechou (HUP), como o Linux faria, e so forca se o agente nao sair.
encerrar_terminal() {
  local tentativa
  pkill -HUP -s "$1"
  for (( tentativa = 0; tentativa < TENTATIVAS; tentativa++ )); do
    pgrep -s "$1" >/dev/null || return
    sleep 0.2
  done
  pkill -KILL -s "$1"
}

main() {
  local sessao guid terminal
  for sessao in "$@"; do
    [[ "${sessao}" =~ ${FORMATO_GUID} ]] || continue
    for guid in "${sessao}" $(lancamento_da_sessao "${sessao}"); do
      for terminal in $(terminais_do_guid "${guid}"); do
        encerrar_terminal "${terminal}"
      done
    done
  done
}

main "$@"
