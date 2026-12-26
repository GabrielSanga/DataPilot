#!/bin/bash
# Verificacao dos scripts do container (abrir.sh, encerrar.sh, agentes/ e hook.mjs). Roda dentro do container:
#
#   docker cp docker/agente/testes/verificar.sh datapilot-agente:/tmp/verificar.sh
#   docker exec datapilot-agente bash /tmp/verificar.sh
#
# O primeiro parametro troca a pasta dos scripts (padrao: /opt/painel). Nenhum agente real e
# iniciado. Termina com codigo 0 se todos os casos passarem e 1 se algum falhar.
pasta_scripts=${1:-/opt/painel}
abrir=$pasta_scripts/abrir.sh
hook=$pasta_scripts/hook.mjs
id=0b6f1c2e-5d1a-4c8e-9f3a-2b7d4e6a8c10
total=0
falhas=0
unset DATAPILOT_LANCAMENTO
base=$(mktemp -d) || exit 1
trap 'rm -rf "$base"' EXIT

grupo() { printf '\n%s\n' "$1"; }

# conferir <nome> <comando de teste...>
conferir() {
    local nome=$1
    shift
    total=$((total + 1))
    if "$@"; then
        echo "  ok     $nome"
    else
        falhas=$((falhas + 1))
        echo "  FALHA  $nome"
    fi
}

nova_pasta() { mktemp -d "$base/XXXXXX"; }
contar() { ls -A "$1" | wc -l; }

grupo 'configuracao do Codex'
for arquivo in requirements.toml config.toml; do
    conferir "$arquivo nao pode ser alterado pelo agente" test -r /etc/codex/$arquivo -a ! -w /etc/codex/$arquivo -a ! -w /etc/codex
done

grupo 'arquivos dos agentes'
for arquivo in "$pasta_scripts"/agentes/*.sh; do
    conferir "$(basename "$arquivo"): define novo e retomar" bash -c 'source "$1" && declare -F novo retomar >/dev/null' - "$arquivo"
    conferir "$(basename "$arquivo"): nao pode ser alterado pelo agente" test -r "$arquivo" -a ! -w "$arquivo" -a ! -w "$pasta_scripts/agentes"
done

# ----- hook.mjs ------------------------------------------------------------

# evento <nome> [id] [json com campos extras]
evento() {
    node -e '
        const [nome, id, extra] = process.argv.slice(1);
        process.stdout.write(JSON.stringify({
            session_id: id, transcript_path: "/home/node/.claude/projects/x/conversa.jsonl",
            cwd: "/workspace/Faturamento", hook_event_name: nome, ...JSON.parse(extra || "{}"),
        }));' "$1" "${2-$id}" "${3-}"
}

# rodar_hook <pasta> <entrada> [agente]
rodar_hook() {
    printf '%s' "$2" | node "$hook" "${3-claude}" "$1" >"$base/saida" 2>"$base/erro"
    codigo=$?
}

silencio() {
    conferir "$1: codigo 0" test "$codigo" -eq 0
    conferir "$1: sem saida padrao" test ! -s "$base/saida"
    conferir "$1: sem saida de erro" test ! -s "$base/erro"
}

# campo <pasta> <nome do campo>; "*" devolve os nomes dos campos
campo() {
    node -e '
        try {
            const o = JSON.parse(require("fs").readFileSync(process.argv[1], "utf8"));
            process.stdout.write(process.argv[2] === "*" ? Object.keys(o).join(",") : String(o[process.argv[2]] ?? ""));
        } catch {}' "$1/$id.json" "$2"
}

texto() { cat "$1/$id.json" 2>/dev/null; }

grupo 'hook: so o SessionStart cria o arquivo'
pasta=$(nova_pasta)
rodar_hook "$pasta" "$(evento SessionStart)"
silencio SessionStart
conferir 'exatamente os tres campos' test "$(campo "$pasta" '*')" = 'agente,session_id,cwd'
conferir 'agente claude' test "$(campo "$pasta" agente)" = claude
conferir 'session_id do evento' test "$(campo "$pasta" session_id)" = "$id"
conferir 'cwd do evento' test "$(campo "$pasta" cwd)" = /workspace/Faturamento
conferir 'so o arquivo da sessao na pasta' test "$(echo $(ls -A "$pasta"))" = "$id.json"
touch -d '3 days ago' "$pasta/$id.json"
antes="$(stat -c '%i %Y' "$pasta/$id.json") $(texto "$pasta")"
rodar_hook "$pasta" "$(evento SessionStart "$id" '{"cwd":"/workspace/Estoque"}')"
silencio 'SessionStart repetido'
conferir 'SessionStart repetido nao altera o arquivo' test "$(stat -c '%i %Y' "$pasta/$id.json") $(texto "$pasta")" = "$antes"
for nome in UserPromptSubmit PostToolUse PermissionRequest Notification Stop SessionEnd PreCompact toString; do
    pasta=$(nova_pasta)
    rodar_hook "$pasta" "$(evento "$nome")"
    silencio "$nome"
    conferir "$nome nao cria arquivo" test "$(contar "$pasta")" -eq 0
done
pasta=$(nova_pasta)
mkdir "$pasta/$id.json"
rodar_hook "$pasta" "$(evento SessionStart)"
silencio 'destino impossivel de gravar'
conferir 'destino impossivel de gravar: nada a mais na pasta' test "$(contar "$pasta")" -eq 1
pasta=$(nova_pasta)
rodar_hook "$pasta" "$(evento SessionStart)" codex
conferir 'agente codex' test "$(campo "$pasta" agente)" = codex
conferir 'sem lancamento: exatamente os tres campos' test "$(campo "$pasta" '*')" = 'agente,session_id,cwd'
lancamento=aaaaaaaa-1111-4111-8111-aaaaaaaaaaaa
pasta=$(nova_pasta)
DATAPILOT_LANCAMENTO=$lancamento rodar_hook "$pasta" "$(evento SessionStart)" codex
silencio 'SessionStart com lancamento'
conferir 'lancamento gravado' test "$(campo "$pasta" '*') $(campo "$pasta" lancamento)" = "agente,session_id,cwd,lancamento $lancamento"
for valor in '' abc "$lancamento;x" $'a\nb'; do
    pasta=$(nova_pasta)
    DATAPILOT_LANCAMENTO=$valor rodar_hook "$pasta" "$(evento SessionStart)" codex
    conferir "lancamento invalido '$valor': sessao gravada sem ele" test "$(campo "$pasta" '*')" = 'agente,session_id,cwd'
done
pasta=$(nova_pasta)
rodar_hook "$pasta" "$(evento SessionStart)" outro
silencio 'agente desconhecido'
conferir 'agente desconhecido nao grava' test "$(contar "$pasta")" -eq 0
rodar_hook "$pasta" "$(evento SessionStart)" ../agentes/claude
conferir 'agente com caminho nao grava' test "$(contar "$pasta")" -eq 0
pasta=$(nova_pasta)
for _ in 1 2 3 4 5 6 7 8; do
    printf '%s' "$(evento SessionStart)" | node "$hook" claude "$pasta" &
done
wait
conferir 'oito SessionStart em paralelo: um arquivo com JSON completo' test "$(contar "$pasta"),$(campo "$pasta" session_id)" = "1,$id"

grupo 'hook: entradas invalidas'
recusar_entrada() {
    local raiz pasta
    raiz=$(nova_pasta)
    pasta=$raiz/sessoes
    mkdir "$pasta"
    rodar_hook "$pasta" "$2"
    silencio "$1"
    conferir "$1: nenhum arquivo criado" test "$(contar "$pasta"),$(contar "$raiz")" = 0,1
}
recusar_entrada 'entrada que nao e JSON' 'isto nao e json'
recusar_entrada 'entrada vazia' ''
recusar_entrada 'entrada null' 'null'
recusar_entrada 'entrada que e uma lista' '[1,2,3]'
recusar_entrada 'session_id ausente' '{"hook_event_name":"SessionStart","cwd":"/workspace/x","transcript_path":"/x"}'
recusar_entrada 'sessao interna, sem arquivo de conversa' "$(evento SessionStart "$id" '{"transcript_path":null}')"
recusar_entrada 'transcript_path vazio' "$(evento SessionStart "$id" '{"transcript_path":""}')"
recusar_entrada 'session_id com barra' "$(evento SessionStart a/b)"
recusar_entrada 'session_id apontando para fora' "$(evento SessionStart ../fora)"
recusar_entrada 'session_id com barra invertida' "$(evento SessionStart 'a\b')"
recusar_entrada 'session_id com ponto' "$(evento SessionStart a.b)"
recusar_entrada 'session_id com quebra de linha no fim' "$(evento SessionStart $'abc\n')"
recusar_entrada 'session_id com 101 caracteres' "$(evento SessionStart "$(printf 'a%.0s' {1..101})")"
inexistente=$(nova_pasta)/nao-existe
rodar_hook "$inexistente" "$(evento SessionStart)"
silencio 'pasta de status ausente'
conferir 'pasta de status ausente: nada e criado' test ! -e "$inexistente"
pasta=$(nova_pasta)
rodar_hook "$pasta" "$(evento SessionStart "$id" '{"prompt":"SEGREDO-123","source":"startup"}')"
conferir 'evento com dados extras: arquivo gravado' test "$(campo "$pasta" session_id)" = "$id"
conferir 'evento com dados extras: conteudo do evento fora do arquivo' \
    test -z "$(grep -E 'SEGREDO|startup|conversa\.jsonl|transcript' "$pasta/$id.json")"
pasta=$(nova_pasta)
rodar_hook "$pasta" "$(evento UserPromptSubmit "$id" '{"prompt":"SEGREDO-123"}')"
conferir 'prompt confidencial: nenhum arquivo' test "$(contar "$pasta")" -eq 0

# ----- abrir.sh ------------------------------------------------------------

# claude e codex falsos, a frente no PATH: registram os argumentos e terminam com o codigo pedido.
falsos=$(nova_pasta)
cat >"$falsos/claude" <<'EOF'
#!/bin/bash
primeira=1
[ -f "$FAKE_LOG" ] && primeira=
[ -n "$primeira" ] && [ -n "$FAKE_ATRASO" ] && sleep "$FAKE_ATRASO"
echo "$*" >>"$FAKE_LOG"
echo "$PWD $(id -u)" >"$FAKE_LOG.info"
echo "$DATAPILOT_LANCAMENTO" >"$FAKE_LOG.lancamento"
[ -n "$primeira" ] && exit "${FAKE_CODIGO:-0}"
exit "${FAKE_CODIGO2:-0}"
EOF
cp "$falsos/claude" "$falsos/codex"
chmod +x "$falsos/claude" "$falsos/codex"
PATH=$falsos:$PATH
if [[ $(command -v claude) != "$falsos/claude" || $(command -v codex) != "$falsos/codex" ]]; then
    echo 'FALHA  os agentes falsos nao ficaram a frente no PATH; nada do abrir.sh foi testado.'
    exit 1
fi

# rodar_abrir <argumentos...>; deixa em "codigo", "saida" e "chamadas" o resultado.
rodar_abrir() {
    export FAKE_LOG=$(nova_pasta)/chamadas
    saida=$("$abrir" "$@" 2>&1 </dev/null)
    codigo=$?
    chamadas=$(cat "$FAKE_LOG" 2>/dev/null)
}

# recusa <nome> <codigo esperado> <argumentos...>
recusa() {
    local nome=$1 esperado=$2
    shift 2
    rodar_abrir "$@"
    conferir "$nome: codigo $esperado" test "$codigo" -eq "$esperado"
    conferir "$nome: nenhum agente iniciado" test ! -e "$FAKE_LOG"
}

grupo 'abrir: validacao do repositorio'
for repo in .. . ... 'a b' 'a;b' 'a&b' 'a|b' 'a\b' a/b ../etc $'a\n' 'Produção' ''; do
    recusa "--repo '$repo'" 2 --agente codex --repo "$repo" --sessao "$id" --modo novo
done
recusa 'sem --repo' 2 --agente codex --sessao "$id" --modo novo
recusa 'argumento solto' 2 --agente codex --repo a b --sessao "$id" --modo novo
recusa 'parametro desconhecido' 2 --agente codex --repo a --sessao "$id" --outro x
recusa 'parametro sem valor' 2 --agente codex --repo a --sessao "$id" --modo

grupo 'abrir: validacao do caminho'
b64() { printf '%s' "$1" | base64 -w0; }
for caminho in workspace/x / /home/node /workspacex /openspec /openspec/ERPx /workspace/ /workspace//x \
    /workspace/../etc /workspace/./x /openspec/ERP/.. $'/workspace/a\nb'; do
    recusa "--caminho '$caminho'" 2 --agente codex --caminho "$(b64 "$caminho")" --sessao "$id" --modo novo
done
recusa '--caminho fora de Base64' 2 --agente codex --caminho 'nao-e-base64!' --sessao "$id" --modo novo
recusa '--repo e --caminho juntos' 2 --agente codex --repo Faturamento --caminho "$(b64 /workspace/x)" --sessao "$id" --modo novo
recusa '--caminho inexistente' 3 --agente codex --caminho "$(b64 /openspec/ERP/painel-verificar-inexistente)" --sessao "$id" --modo novo

grupo 'abrir: validacao da sessao'
for sessao in '' ------------------------------------ zzzzzzzz-zzzz-zzzz-zzzz-zzzzzzzzzzzz \
    0b6f1c2e5-d1a-4c8e-9f3a-2b7d4e6a8c10 0b6f1c2e-5d1a-4c8e-9f3a-2b7d4e6a8c1; do
    recusa "--sessao '$sessao'" 2 --agente claude --repo Faturamento --sessao "$sessao" --modo retomar
done
recusa 'claude novo sem --sessao' 2 --agente claude --repo Faturamento --modo novo
recusa 'claude retomar sem --sessao' 2 --agente claude --repo Faturamento --modo retomar
recusa 'codex novo sem --sessao' 2 --agente codex --repo Faturamento --modo novo
recusa 'codex retomar sem --sessao' 2 --agente codex --repo Faturamento --modo retomar

grupo 'abrir: validacao do agente e do modo'
recusa 'agente desconhecido' 2 --agente outro --repo Faturamento --sessao "$id" --modo novo
recusa 'agente com maiuscula' 2 --agente Claude --repo Faturamento --sessao "$id" --modo novo
recusa 'agente com caminho' 2 --agente ../agentes/claude --repo Faturamento --sessao "$id" --modo novo
recusa 'sem --agente' 2 --repo Faturamento --sessao "$id" --modo novo
recusa 'modo desconhecido' 2 --agente claude --repo Faturamento --sessao "$id" --modo apagar
recusa 'sem parametros' 2

grupo 'abrir: repositorio inexistente'
recusa 'repositorio inexistente' 3 --agente codex --repo painel-verificar-inexistente --sessao "$id" --modo novo
conferir 'repositorio inexistente: mensagem' grep -q 'nao encontrado' <<<"$saida"

# A raiz e fixa no abrir.sh, entao os casos abaixo usam uma pasta existente em /workspace.
grupo 'abrir: inicio do agente'
repo=
for pasta in /workspace/*/; do
    nome=$(basename "$pasta")
    if [[ -d $pasta && ! -L ${pasta%/} && $nome =~ ^[A-Za-z0-9_.-]+$ ]]; then
        repo=$nome
        break
    fi
done
if [[ -z $repo ]]; then
    echo '  AVISO  sem pasta valida em /workspace: casos de inicio do agente pulados'
else
    # PATH so com o que o abrir.sh usa antes de procurar o agente.
    mkdir "$base/sem-agentes" && ln -s "$(command -v realpath)" "$base/sem-agentes/"
    PATH=$base/sem-agentes "$abrir" --agente codex --repo "$repo" --sessao "$id" --modo novo >/dev/null 2>&1 </dev/null
    conferir 'agente ausente: codigo 4' test $? -eq 4

    rodar_abrir --agente claude --repo "$repo" --sessao "$id" --modo novo
    conferir 'claude novo: --session-id' test "$chamadas" = "--session-id $id"
    conferir 'claude novo: pasta do repositorio e usuario sem privilegios' \
        test "$(cat "$FAKE_LOG.info")" = "/workspace/$repo $(id -u)" -a "$(id -u)" -ne 0
    conferir 'claude novo: sem lancamento' test -z "$(cat "$FAKE_LOG.lancamento")"
    for local in "/workspace/$repo" /workspace /openspec/ERP; do
        rodar_abrir --agente codex --caminho "$(b64 "$local")" --sessao "$id" --modo novo
        conferir "--caminho $local: agente iniciado na pasta" test "$codigo $(cat "$FAKE_LOG.info" 2>/dev/null)" = "0 $local $(id -u)"
    done
    rodar_abrir --agente codex --repo "$repo" --sessao "$id" --modo novo
    conferir 'codex novo: sem o processo compartilhado' test "$codigo,$chamadas" = 0,--no-daemon
    conferir 'codex novo: lancamento entregue ao hook' test "$(cat "$FAKE_LOG.lancamento")" = "$id"
    rodar_abrir --agente codex --repo "$repo" --sessao "$id" --modo retomar
    conferir 'codex retomar: resume, sem lancamento' test "$chamadas,$(cat "$FAKE_LOG.lancamento")" = "resume --no-daemon $id,"

    export FAKE_CODIGO=0 FAKE_CODIGO2=0 FAKE_ATRASO=
    rodar_abrir --agente claude --repo "$repo" --sessao "$id" --modo retomar
    conferir 'claude retomar com sucesso: uma chamada' test "$codigo,$chamadas" = "0,--resume $id"

    FAKE_CODIGO=1
    rodar_abrir --agente claude --repo "$repo" --sessao "$id" --modo retomar
    conferir 'claude retomar falha logo: segunda chamada com --session-id' \
        test "$chamadas" = "--resume $id"$'\n'"--session-id $id"
    conferir 'claude retomar falha logo: codigo 0 da segunda' test "$codigo" -eq 0
    conferir 'claude retomar falha logo: avisa' grep -q 'nao tem mensagens' <<<"$saida"
    FAKE_CODIGO2=7
    rodar_abrir --agente claude --repo "$repo" --sessao "$id" --modo retomar
    conferir 'claude retomar falha logo: codigo 7 da segunda' test "$codigo" -eq 7

    FAKE_CODIGO=5 FAKE_ATRASO=31
    rodar_abrir --agente claude --repo "$repo" --sessao "$id" --modo retomar
    conferir 'claude retomar falha depois de 30 s: sem segunda chamada' test "$codigo,$chamadas" = "5,--resume $id"

    FAKE_CODIGO=1 FAKE_ATRASO=
    rodar_abrir --agente codex --repo "$repo" --sessao "$id" --modo retomar
    conferir 'codex retomar falha: sem segunda chamada' test "$codigo,$chamadas" = "1,resume --no-daemon $id"
fi

# ----- encerrar.sh ---------------------------------------------------------

encerrar=$pasta_scripts/encerrar.sh
sessao_a=aaaaaaaa-1111-4111-8111-000000000001
lancamento_a=aaaaaaaa-1111-4111-8111-000000000002
sessao_b=aaaaaaaa-1111-4111-8111-000000000003

# agente_falso <guid> [comando]; roda noutro terminal, com um filho, e deixa em "pid" o processo
agente_falso() {
    DATAPILOT_SESSAO=$1 setsid bash -c "${2:-:}; sleep 300 & wait" >/dev/null 2>&1 &
    pid=$!
    sleep 0.3
}
rodando() { pgrep -s "$1" >/dev/null; }
parado() { ! rodando "$1"; }

grupo 'encerrar: agente que ficou no container'
agente_falso "$sessao_a"; a=$pid
agente_falso "$sessao_b"; b=$pid
"$encerrar" nao-e-guid '.*' ''
conferir 'GUID invalido: ninguem e encerrado' rodando "$a"
"$encerrar" "$sessao_a"
conferir 'encerra o agente da sessao e os filhos dele' parado "$a"
conferir 'nao encerra o de outra sessao' rodando "$b"
agente_falso "$sessao_a"; a=$pid
"$encerrar" "$sessao_a" "$sessao_b"
conferir 'aceita varias sessoes' test "$(rodando "$a" || rodando "$b"; echo $?)" = 1
agente_falso "$sessao_a" "trap '' HUP"; a=$pid
"$encerrar" "$sessao_a"
conferir 'forca o agente que ignora o aviso' parado "$a"
if [[ -w /status ]]; then
    agente_falso "$lancamento_a"; a=$pid
    echo "{\"agente\":\"codex\",\"session_id\":\"$sessao_a\",\"lancamento\":\"$lancamento_a\"}" >"/status/$sessao_a.json"
    "$encerrar" "$sessao_a"
    rm -f "/status/$sessao_a.json"
    conferir 'acha pelo lancamento a sessao que nasceu dele' parado "$a"
fi
if [[ -n $repo ]]; then
    agente_falso "$id"; a=$pid
    FAKE_CODIGO=0 rodar_abrir --agente claude --repo "$repo" --sessao "$id" --modo novo
    conferir 'abrir encerra o anterior e inicia o novo' test "$(rodando "$a"; echo $?),$codigo" = 1,0
fi

printf '\nCasos: %s   Falhas: %s\n' "$total" "$falhas"
((falhas == 0))
