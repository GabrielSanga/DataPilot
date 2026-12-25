#!/bin/sh
# Mantem os hooks do Codex iguais ao modelo da imagem. So regrava quando o conteudo muda, porque a
# confianca dada em /hooks e ligada ao conteudo.
modelo=/opt/painel/codex-hooks.json
destino=$HOME/.codex/hooks.json

cmp -s "$modelo" "$destino" || install -m 0644 "$modelo" "$destino" ||
    echo "Aviso: nao foi possivel gravar $destino; o inicio das sessoes do Codex nao sera registrado." >&2

# Regras padrao dos agentes. So cria o que nao existe: depois de criado, o arquivo e do usuario.
for regras in "$HOME/.claude/CLAUDE.md" "$HOME/.codex/AGENTS.md"; do
    [ -e "$regras" ] || install -m 0644 /opt/painel/regras-padrao.md "$regras" ||
        echo "Aviso: nao foi possivel criar $regras; o agente vai iniciar sem as regras padrao." >&2
done

exec "$@"
