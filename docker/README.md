# Ambiente dos agentes

Três containers, que sobem juntos pelo [compose.yml](compose.yml):

| Container | Pasta | Para que serve | Rede |
|---|---|---|---|
| `datapilot-agente` | [agente/](agente) | Roda o Claude Code e o Codex | Só o proxy e o `mcp-tfs` |
| `datapilot-proxy` | [proxy/](proxy) | Única saída para fora, com lista de destinos | Externa |
| `datapilot-mcp-tfs` | [../mcps/tfs/](../mcps/tfs) | Lê o TFS para os agentes | Só o TFS, pelo proxy |

```text
agente ──────────────> proxy ──> Anthropic e OpenAI
   └─────> mcp-tfs ──> proxy ──> TFS
```

O painel instalado sobe tudo sozinho. Para construir e subir a partir do repositório:

```powershell
docker compose -f docker\compose.yml up -d --build
```

## O que é só da sua máquina

Fica fora do git. No painel instalado, a tela **Configurações** grava esses arquivos em `C:\ProgramData\Painel\ambiente`, com o `tfs.json` no lugar do `.env`.

| No repositório | O que é |
|---|---|
| `.env` | Variáveis do compose, a partir do [.env.example](.env.example) |
| `local/segredos/tfs_senha` | Senha do usuário de serviço do TFS |
| `local/proxy/tfs.conf` | Regra que libera o TFS no proxy |

O passo a passo está em [instalacao-container.md](../docs/instalacao-container.md).
