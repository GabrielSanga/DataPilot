# Instalação do ambiente em container

O DataPilot roda o Claude Code e o Codex num container Docker. O container não tem rota para nenhuma rede (a única saída é um proxy com lista de destinos), não vê o perfil nem as credenciais do Windows e roda com um usuário sem privilégios. O painel instalado sobe e atualiza esse ambiente sozinho. Este guia cobre o que é feito uma vez (Docker, permissão, login, TFS) e a conferência. Os comandos são para o PowerShell.

O que o container enxerga do computador:

| No Windows | No container | Acesso |
|---|---|---|
| `C:\Fontes`, com as pastas filhas | `/workspace` | leitura e escrita |
| `C:\openspec\ERP`, com as pastas filhas | `/openspec/ERP` | leitura e escrita |
| `C:\ProgramData\Painel\sessoes` | `/status` | leitura e escrita |
| volumes `datapilot-claude` e `datapilot-codex` | login e conversas dos agentes | do agente |

O painel só vincula e abre repositórios de `C:\Fontes` e `C:\openspec\ERP`. Se `C:\openspec\ERP` não existir, o Docker a cria vazia.

**Antes de trabalhar com o agente, faça commit.** Ele pode escrever nas pastas montadas, inclusive no `.git`.

## 1. Docker Desktop

Instale o Docker Desktop com o backend WSL2 e deixe-o aberto.

```powershell
docker version
```

## 2. Permissão da pasta de status

O container grava o início das sessões com a conta que roda o Docker Desktop, normalmente a sua conta principal. A pasta precisa existir e essa conta precisa poder modificá-la. Abra o PowerShell **como administrador**:

```powershell
New-Item -ItemType Directory -Force C:\ProgramData\Painel\sessoes | Out-Null
```

```powershell
icacls C:\ProgramData\Painel\sessoes /grant "$(whoami):(OI)(CI)M"
```

Se você elevou com outra conta de administrador, troque `$(whoami)` pelo nome da conta principal.

Isso é necessário em quem tem a pasta criada por uma versão anterior do DataPilot, que deixava a conta principal só com leitura. Com a permissão nova, um programa da conta principal também consegue gravar arquivos de status. O painel continua tratando todo arquivo dessa pasta como não confiável: só exibe e compara os valores.

## 3. Subir o ambiente

Abra o painel com o Docker Desktop aberto. A cada abertura, ele roda `docker compose up` com o `compose.yml` que veio no pacote e as imagens da própria versão, baixadas do GHCR. Enquanto isso, o rodapé mostra "Preparando o ambiente...". A primeira vez baixa as imagens inteiras e leva alguns minutos. Depois de uma atualização, só baixa as camadas que mudaram, e o compose só recria os containers que mudaram. Se o Docker estiver fechado, o painel avisa: abra o Docker Desktop e reabra o painel.

O acesso ao TFS, preenchido em **Configurações**, fica em `C:\ProgramData\Painel\ambiente`, fora da pasta do painel, que o instalador troca inteira a cada versão.

Compilado e aberto direto da pasta, sem o instalador, o painel não mexe no ambiente. Nesse caso, construa e suba as imagens a partir do repositório, com a configuração local em `docker\.env` e `docker\local`:

```powershell
docker compose -f docker\compose.yml up -d --build
```

Confira:

```powershell
docker ps --filter name=datapilot
```

```powershell
docker exec datapilot-agente claude --version
```

```powershell
docker exec datapilot-agente codex --version
```

Para usar outra pasta no lugar de `C:\Fontes`, abra o painel com `--raiz-fontes`: ele passa a mesma pasta ao ambiente. Nesse caso, só os repositórios diretos dessa pasta e os de `C:\openspec\ERP` abrem no container.

## 4. Login dos agentes

Uma vez só. O login fica nos volumes e sobrevive a recriar o container.

Claude Code (use `/login`, abra o endereço no navegador do Windows e cole o código):

```powershell
docker exec -it datapilot-agente claude
```

Codex, por código de dispositivo (o retorno em `localhost` do login comum não funciona na rede do container):

```powershell
docker exec -it datapilot-agente codex login --device-auth
```

Ou com uma chave de API que já esteja na variável `OPENAI_API_KEY`:

```powershell
$env:OPENAI_API_KEY | docker exec -i datapilot-agente codex login --with-api-key
```

## 5. Confiar nos hooks do Codex

O hook que registra o início de cada sessão já vem configurado. O Claude o usa direto; o Codex pede confirmação. Abra-o, digite `/hooks`, revise e marque como confiável:

```powershell
docker exec -it datapilot-agente codex
```

A confiança é ligada ao conteúdo: só é pedida de novo quando o hook mudar numa versão nova do ambiente. Sem ela, as sessões novas do Codex não são vinculadas ao trabalho.

### Limitação conhecida: sandbox do Codex

A sandbox própria do Codex (`bubblewrap`) **não funciona** neste container, que não tem as permissões para criar namespaces. Os comandos que o Codex tenta rodar nela falham com `bwrap: No permissions to create a new namespace`. Desligar essa sandbox (`sandbox_mode = "danger-full-access"` em `/home/node/.codex/config.toml`) deixa o isolamento só por conta do container. O ambiente **não** faz isso sozinho.

### Regras padrão dos agentes

Ao iniciar, o container cria as regras globais dos dois agentes com o mesmo texto padrão, de [docker/agente/regras-padrao.md](../docker/agente/regras-padrao.md). Só cria o arquivo que não existe: depois disso, ele é seu e nenhuma versão nova o altera. Para ajustar as do Claude Code e as do Codex:

```powershell
docker exec -it datapilot-agente nano /home/node/.claude/CLAUDE.md
```

```powershell
docker exec -it datapilot-agente nano /home/node/.codex/AGENTS.md
```

A mudança vale para as próximas sessões. Para ficar sem regras, deixe o arquivo vazio: apagado, ele volta com o texto padrão no próximo início do container.

## 6. Conferir o isolamento

Os três comandos abaixo devem falhar. Troque o endereço do primeiro por um servidor da sua empresa:

```powershell
docker exec datapilot-agente curl --max-time 10 https://servidor.suaempresa.local
```

```powershell
docker exec datapilot-agente curl --max-time 10 https://example.com
```

```powershell
docker exec datapilot-agente ls /var/run/docker.sock
```

Se o acesso ao TFS estiver configurado (veja "TFS somente leitura, pelo MCP"), estes dois também devem falhar. O primeiro é recusado pelo proxy mesmo com o `tfs.conf`; troque o endereço pelo do seu TFS. O segundo mostra que a senha não existe no container do agente:

```powershell
docker exec datapilot-agente curl --max-time 10 -f http://192.168.100.214:8080/tfs/
```

```powershell
docker exec datapilot-agente ls /run/segredos
```

E este deve mostrar `tfs` como `Connected`, provando que o agente alcança o MCP:

```powershell
docker exec datapilot-agente claude mcp list
```

Para rodar a verificação automatizada dos scripts do container (leva cerca de um minuto; a última linha deve terminar com `Falhas: 0`):

```powershell
docker cp docker\agente\testes\verificar.sh datapilot-agente:/tmp/verificar.sh
```

```powershell
docker exec datapilot-agente bash /tmp/verificar.sh
```

## Lista de destinos do proxy

A lista fica em [docker/proxy/squid.conf](../docker/proxy/squid.conf), dentro da imagem do proxy. Para ver o que foi recusado:

```powershell
docker exec datapilot-proxy grep TCP_DENIED /var/log/squid/access.log
```

Para liberar um destino, acrescente o domínio numa linha `acl liberados dstdomain -n ...` e publique uma versão nova: o painel atualizado recria o proxy. Para testar antes, sem o instalador, reconstrua o proxy a partir do repositório:

```powershell
docker compose -f docker\compose.yml up -d --build proxy
```

### TFS somente leitura, pelo MCP

O agente **nunca** alcança o TFS: nem pelo proxy, nem direto. Quem lê o TFS é o container `datapilot-mcp-tfs`, um servidor MCP com cinco funções de leitura (listar changesets, ver changeset, diff, ler arquivo e histórico). Só ele tem a senha, e o proxy libera o TFS só para o IP dele. O Claude Code e o Codex já vêm configurados para usar esse servidor. Sem a configuração abaixo, o resto do ambiente funciona igual, e as funções respondem que o TFS não está configurado.

1. Peça à TI um usuário de serviço do AD num grupo do TFS **só com leitura**, com senha longa e aleatória e sem logon interativo. Não use a sua credencial.
2. No painel instalado, abra **Configurações**, preencha a aba **TFS** (endereço, como `http://192.168.100.214:8080/tfs`, coleção, usuário e senha) e salve. O painel grava os arquivos em `C:\ProgramData\Painel\ambiente`, com acesso só para a sua conta do Windows e o sistema, libera o endereço no proxy só para o `mcp-tfs` e reinicia esse container. Para trocar a senha, digite a nova; em branco, a gravada continua.
3. Confira o log do MCP. A última inicialização não deve dizer "Acesso ao TFS não configurado":

   ```powershell
   docker logs datapilot-mcp-tfs
   ```

O painel não testa o usuário nem a senha ao salvar: um erro neles aparece na resposta da primeira consulta do agente.

Sem o instalador, a aba fica desabilitada e os arquivos são criados à mão, na raiz do repositório (tudo fora do git):

1. Copie `docker\.env.example` para `docker\.env` e preencha `TFS_URL`, `TFS_COLECAO` e `TFS_USUARIO`, sem aspas.
2. Grave a senha. O comando a pede sem mostrá-la:

   ```powershell
   New-Item -ItemType Directory -Force docker\local\segredos, docker\local\proxy | Out-Null
   [Net.NetworkCredential]::new("", (Read-Host "Senha do usuario de servico" -AsSecureString)).Password | Set-Content -NoNewline -Encoding utf8 docker\local\segredos\tfs_senha
   ```

3. Crie `docker\local\proxy\tfs.conf`, com o servidor e a porta do seu TFS:

   ```text
   acl tfs dstdomain -n 192.168.100.214
   acl porta_tfs port 8080
   http_access allow mcp_tfs tfs porta_tfs
   ```

4. Suba o ambiente e reinicie os dois containers:

   ```powershell
   docker compose -f docker\compose.yml up -d
   ```

   ```powershell
   docker restart datapilot-proxy datapilot-mcp-tfs
   ```

O log do `mcp-tfs` tem uma linha por chamada de função (hora, função, parâmetros e resultado), sem o conteúdo dos arquivos e sem a senha. Depois de uma senha recusada, o MCP para de tentar por 5 minutos, para não bloquear a conta no AD.

Duas consequências dessa configuração:

- O Claude Code passa a usar só os servidores MCP definidos pelo ambiente (`/etc/claude-code/managed-mcp.json`): `claude mcp add` é recusado no container.
- No Codex, o servidor é passado pelo `abrir.sh`. Ele existe nas sessões abertas pelo painel, não num `codex` aberto à mão com `docker exec`.

## Parar e iniciar

Os containers voltam sozinhos quando o Docker Desktop abre. Ao abrir, o painel instalado sobe o que estiver parado, e antes de cada sessão inicia o container do agente, se estiver parado. O Docker Desktop precisa estar aberto.

Não use `docker compose down -v`: o `-v` apaga os volumes com o login e as conversas.

## Atualizar os agentes

Mude `CLAUDE_CODE_VERSION` ou `CODEX_VERSION` em [docker/agente/Dockerfile](../docker/agente/Dockerfile) e publique uma versão nova. As mudanças nos scripts de `docker\agente` vão do mesmo jeito. O painel atualizado baixa a imagem nova e recria o container. Para testar antes, sem o instalador:

```powershell
docker compose -f docker\compose.yml up -d --build
```

Depois, confira o log do proxy: os domínios usados podem mudar entre versões. Se a versão nova mudou o `codex-hooks.json`, confie de novo nos hooks do Codex, como no passo 5. Confira também que o MCP do TFS continua registrado nos dois agentes: `tfs` deve aparecer como `Connected` no Claude e `enabled` no Codex.

```powershell
docker exec datapilot-agente claude mcp list
```

```powershell
docker exec datapilot-agente codex -c 'mcp_servers.tfs.url="http://mcp-tfs:8000/mcp"' mcp list
```

## Remover a instalação antiga do modo Windows (opcional)

Só para quem usou uma versão anterior do DataPilot, com os agentes direto no Windows. O painel não usa mais o OpenSSH Server, o usuário `ia` nem `C:\Painel`; removê-los é opcional. Abra o PowerShell **como administrador**.

**Não apague `C:\ProgramData\Painel\sessoes`:** o container continua gravando o início das sessões nessa pasta.

### Hooks do perfil do ia

Se for manter o usuário, abra os dois arquivos e remova a chave `hooks` (ou só as entradas do painel). Se for remover o usuário e o perfil (abaixo), pule este passo.

```powershell
notepad C:\Users\IA\.claude\settings.json
```

```powershell
notepad C:\Users\IA\.codex\hooks.json
```

### OpenSSH Server

Desinstale só se não usar o servidor SSH para mais nada.

```powershell
Get-WindowsCapability -Online -Name OpenSSH.Server*
```

```powershell
Remove-WindowsCapability -Online -Name OpenSSH.Server~~~~0.0.1.0
```

### Usuário ia e perfil

Apaga de vez as conversas, os logins e os arquivos do perfil do `ia`. Copie antes o que quiser guardar. Se o usuário tiver outro nome, troque-o nos comandos.

```powershell
$sid = (Get-LocalUser -Name ia -ErrorAction Stop).SID.Value
```

```powershell
Get-CimInstance Win32_UserProfile -Filter "SID='$sid'" | Remove-CimInstance
```

```powershell
Remove-LocalUser -Name ia
```

### Pasta dos scripts

```powershell
Remove-Item -Recurse -Force C:\Painel
```
