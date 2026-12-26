#!/bin/bash
#
# Abre ou retoma uma sessao de um agente, dentro do container. O que muda de um agente para outro fica em agentes/<agente>.sh.
#
# Uso:
#   abrir.sh --agente claude --repo Faturamento --sessao <guid> --modo novo
#
# Parametros:
#   --agente   nome de um arquivo de agentes/, que e tambem o comando do agente: claude ou codex
#   --repo     pasta direta de /workspace
#   --caminho  no lugar de --repo: caminho completo no container, em Base64
#   --sessao   GUID da sessao, ou do lancamento pendente na sessao nova de um agente que cria o proprio ID
#   --modo     novo (padrao) ou retomar
#
# Codigos de saida (nos demais casos, o codigo e o do agente):
#   2  parametro invalido
#   3  repositorio nao encontrado
#   4  comando do agente nao encontrado

readonly PAINEL="${0%/*}"
readonly AGENTES="${PAINEL}/agentes"
readonly RAIZ='/workspace'
readonly OPENSPEC='/openspec/ERP'
readonly FORMATO_GUID='^[0-9a-fA-F]{8}-([0-9a-fA-F]{4}-){3}[0-9a-fA-F]{12}$'

readonly PARAMETRO_INVALIDO=2
readonly REPOSITORIO_NAO_ENCONTRADO=3
readonly COMANDO_NAO_ENCONTRADO=4

# Preenchidas por ler_parametros e definir_destino.
agente=''
repo=''
caminho=''
sessao=''
modo='novo'
destino=''

# Mostra a mensagem ($2) e termina com o codigo ($1).
recusar() {
  echo "$2" >&2
  exit "$1"
}

ler_parametros() {
  while (( $# > 0 )); do
    if (( $# < 2 )); then
      recusar "${PARAMETRO_INVALIDO}" 'Parametro sem valor ou desconhecido.'
    fi
    case "$1" in
      --agente) agente="$2" ;;
      --repo) repo="$2" ;;
      --caminho) caminho="$2" ;;
      --sessao) sessao="$2" ;;
      --modo) modo="$2" ;;
      *) recusar "${PARAMETRO_INVALIDO}" 'Parametro desconhecido: use --agente, --repo, --caminho, --sessao e --modo.' ;;
    esac
    shift 2
  done
}

validar_agente_e_modo() {
  if [[ ! "${agente}" =~ ^[a-z]+$ || ! -f "${AGENTES}/${agente}.sh" ]]; then
    recusar "${PARAMETRO_INVALIDO}" 'Parametro --agente invalido: agente desconhecido.'
  fi
  if [[ "${modo}" != 'novo' && "${modo}" != 'retomar' ]]; then
    recusar "${PARAMETRO_INVALIDO}" 'Parametro --modo invalido: use novo ou retomar.'
  fi
}

validar_sessao() {
  if [[ ! "${sessao}" =~ ${FORMATO_GUID} ]]; then
    recusar "${PARAMETRO_INVALIDO}" 'Parametro --sessao invalido: use um GUID no formato 00000000-0000-0000-0000-000000000000.'
  fi
}

# Nome de pasta simples, nunca formado apenas por pontos.
repo_valido() {
  [[ "${repo}" =~ ^[A-Za-z0-9_.-]+$ && ! "${repo}" =~ ^\.+$ ]]
}

# Dentro de um dos locais montados, sem caracteres de controle, "//", ".", ".." nem barra no fim.
destino_valido() {
  [[ "${destino}/" == "${RAIZ}"/* || "${destino}/" == "${OPENSPEC}"/* ]] \
    && [[ "${destino}" != *[[:cntrl:]]* && ! "${destino}/" =~ //|/\.\.?/ ]]
}

# Define a pasta da sessao a partir de --repo ou de --caminho.
definir_destino() {
  if [[ -n "${repo}" && -n "${caminho}" ]] || [[ -z "${repo}" && -z "${caminho}" ]]; then
    recusar "${PARAMETRO_INVALIDO}" 'Informe --repo ou --caminho (um dos dois).'
  fi

  if [[ -n "${repo}" ]]; then
    if ! repo_valido; then
      recusar "${PARAMETRO_INVALIDO}" 'Parametro --repo invalido: use apenas letras, digitos, "_", "." e "-".'
    fi
    destino="${RAIZ}/${repo}"
  elif ! destino="$(base64 -d <<<"${caminho}" 2>/dev/null)" || ! destino_valido; then
    recusar "${PARAMETRO_INVALIDO}" "Parametro --caminho invalido: use, em Base64, uma pasta de ${RAIZ} ou de ${OPENSPEC}."
  fi
}

validar_parametros() {
  local LC_ALL=C # as faixas A-Za-z valem so para ASCII

  validar_agente_e_modo
  definir_destino
  validar_sessao
}

# A pasta precisa existir e nao pode ser um atalho para outro lugar, nem passar por um.
entrar_no_destino() {
  if [[ ! -d "${destino}" || "$(realpath -- "${destino}")" != "${destino}" ]] || ! cd "${destino}"; then
    recusar "${REPOSITORIO_NAO_ENCONTRADO}" "Repositorio nao encontrado: ${destino}"
  fi
}

# Chama "novo" ou "retomar", do arquivo do agente. O "exec" de la entrega o terminal e os sinais ao agente.
iniciar_agente() {
  if ! command -v "${agente}" >/dev/null; then
    recusar "${COMANDO_NAO_ENCONTRADO}" "Comando nao encontrado: ${agente}"
  fi

  # Se o painel caiu sem fechar a aba, o agente anterior ainda segura a conversa.
  "${PAINEL}/encerrar.sh" "${sessao}"
  export DATAPILOT_SESSAO="${sessao}" # e por ela que o encerrar.sh acha o agente

  source "${AGENTES}/${agente}.sh"
  "${modo}" "${sessao}"
}

main() {
  ler_parametros "$@"
  validar_parametros
  entrar_no_destino
  iniciar_agente
}

main "$@"
