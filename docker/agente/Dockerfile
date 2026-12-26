# Ambiente dos agentes do DataPilot

# SO Linux Debian Bookworm + Node.js 22
FROM node:22-bookworm

# Instalação do Claude Code e Codex
ARG CLAUDE_CODE_VERSION=2.1.332
ARG CODEX_VERSION=0.172.0

# Instalação de dependências do sistema, Claude Code e Codex
RUN apt-get update \
 && apt-get install -y --no-install-recommends git ripgrep ca-certificates nano \
 && rm -rf /var/lib/apt/lists/* \
 && npm install -g "@anthropic-ai/claude-code@${CLAUDE_CODE_VERSION}" "@openai/codex@${CODEX_VERSION}" \
 && npm cache clean --force

ENV EDITOR=nano

# Na montagem do Windows os arquivos aparecem com outro dono, e o git recusaria os repositorios.
RUN git config --system --add safe.directory '*'

# Scripts do painel: dono root, configuração do MCP, so leitura e execucao para o usuario dos agentes.
COPY abrir.sh encerrar.sh hook.mjs /opt/painel/
COPY agentes /opt/painel/agentes
COPY claude-managed-settings.json /etc/claude-code/managed-settings.json
COPY claude-managed-mcp.json /etc/claude-code/managed-mcp.json
COPY codex-requirements.toml /etc/codex/requirements.toml
COPY codex-config.toml /etc/codex/config.toml
RUN chown -R root:root /opt/painel /etc/claude-code /etc/codex \
 && chmod 0755 /opt/painel /etc/claude-code /etc/codex \
 && chmod 0555 /opt/painel/* \
 && chmod 0444 /opt/painel/agentes/* /etc/claude-code/managed-settings.json /etc/claude-code/managed-mcp.json /etc/codex/requirements.toml /etc/codex/config.toml \
 && install -d -o node -g node /home/node/.claude /home/node/.codex

# Regras padrao dos agentes. O Docker so as copia para um volume novo: depois disso, os arquivos sao do usuario.
COPY --chown=node:node --chmod=0644 regras-padrao.md /home/node/.claude/CLAUDE.md
COPY --chown=node:node --chmod=0644 regras-padrao.md /home/node/.codex/AGENTS.md

USER node
WORKDIR /workspace
CMD ["sleep", "infinity"]
