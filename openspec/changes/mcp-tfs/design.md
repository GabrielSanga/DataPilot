# Design

## Context

A motivação está em proposal.md, e os comportamentos estão nas specs `acesso-tfs` e `ambiente-container`. O desenho parte do seguinte estado e destas restrições:

- **Ambiente atual.** O `compose.yml` tem os serviços `agente` e `proxy`.
  - A rede `interna` é `internal: true`; o proxy está nela e na `externa`.
  - O agente usa `HTTP_PROXY=http://proxy:3128`, e o `NO_PROXY` só cobre `localhost` e `127.0.0.1`.
  - O `squid.conf` recusa primeiro tudo o que não é porta 443 (`http_access deny !portas_liberadas`) e depois libera a lista `liberados`.
  - Os scripts do painel ficam em `/opt/painel`, de `root`, só leitura. A configuração gerenciada do Claude Code fica em `/etc/claude-code`.
- **TFS, conferido com chamadas reais.**
  - Endereço `http://192.168.100.214:8080/tfs`, coleção `Projects`, só HTTP.
  - O servidor responde `WWW-Authenticate: NTLM`, sem Negotiate.
  - `GET {coleção}/_apis/tfvc/changesets?$top=1&api-version=1.0` funciona.
  - Os links nas respostas vêm como `http://localhost:8080/...`, porque a Public URL do servidor está configurada como localhost.
  - As datas vêm em UTC (`2026-12-01T18:34:38.907Z`).
- **TFS 2015.** Não tem PAT, nem Code Search, nem endpoint de diff para TFVC. Também não filtra changesets por comentário: os filtros são caminho, autor, período e faixa de números.
- **Uso no dia a dia.**
  - Não há branches no TFVC: todo check-in vai para a linha principal.
  - Não há shelvesets nem work items em uso.
  - O comentário segue o padrão `SL 123456 V 3.26.09.10`, às vezes com um complemento depois de ` - `.
  - Uma SL costuma ser um changeset num projeto só, mas pode ganhar outros changesets durante a revisão.
- **Máquina de desenvolvimento.** Não há Python instalado no Windows. Rodar, testar e travar as versões das dependências precisa acontecer dentro de containers.

## Goals / Non-Goals

**Goals:**
- O agente consegue revisar um changeset (achar pela SL, ver, comparar, ler contexto) só com as cinco funções.
- A credencial e a rota até o TFS existem só no container `mcp-tfs`. A saída dele é limitada ao TFS pelo mesmo proxy que já existe.
- Quem não configurar o TFS continua com o ambiente funcionando como hoje. Nem o agente nem o proxy deixam de subir por falta dessa configuração.
- O código do MCP é pequeno, com uma camada só de acesso ao TFS e testes que não precisam do TFS real.

**Non-Goals:**
- Cache de respostas. Um changeset não muda depois de criado, mas o volume de uso não justifica o cache por enquanto.
- Autenticação do agente perante o MCP: um token ficaria no próprio container do agente e não acrescentaria proteção.
- Mudanças no painel WPF.

## Decisions

### 1. Servidor MCP em Python, transporte HTTP, num container próprio

O servidor usa o SDK oficial do MCP para Python, versão 2.x, em que o antigo `FastMCP` se chama `MCPServer`. O transporte é *streamable HTTP* na porta 8000, caminho `/mcp`, sem estado entre chamadas, e atende todas as sessões ao mesmo tempo. A proteção contra DNS rebinding aceita só o Host `mcp-tfs`: um pedido feito pelo IP recebe 421. O SDK roda as funções síncronas numa thread, e uma trava no cliente serializa as requisições ao TFS, porque a sessão NTLM não é segura entre threads.

Alternativas consideradas:
- **stdio, com o agente iniciando o processo.** Rejeitada: o processo rodaria no container do agente, e a senha teria de estar lá.
- **.NET, a linguagem do time.** Rejeitada pelo prazo. Além disso, NTLM em `HttpClient` no Linux depende do pacote `gss-ntlmssp`.
- **Node, que já está na imagem do agente.** Rejeitada: as bibliotecas de NTLM para Node são pouco mantidas.

### 2. Acesso ao TFS: `requests` + `requests_ntlm`, uma sessão, URL montada só da configuração

- **Biblioteca.** `requests_ntlm` 1.2 ou mais nova, que usa o `pyspnego`. As versões antigas usavam o `ntlm-auth` e quebram com o OpenSSL 3 por causa do MD4.
- **Uma `requests.Session`** para o processo inteiro. O NTLM autentica a conexão, então reaproveitar a sessão evita refazer o aperto de mão a cada chamada.
- **Proxy explícito** (`http://proxy:3128`) e tempo limite em toda requisição.
- **URLs montadas pelo MCP.**
  - Toda URL é a base configurada mais um caminho fixo do código. Parâmetros, inclusive caminhos do TFVC, vão sempre em `params=`, que a biblioteca codifica.
  - Nenhum campo `url` ou `_links` da resposta é lido.
  - As respostas ao agente são montadas campo a campo a partir de uma lista fechada. Por construção, nenhum link do servidor chega ao agente.
- **Bloqueio depois de falha de autenticação.** Depois de um 401, o MCP para de chamar o TFS por 5 minutos e responde com a mensagem de falha de autenticação. Assim, uma senha errada não bloqueia a conta no AD por excesso de tentativas.

### 3. Rede: IP fixo do `mcp-tfs` e regra do Squid num arquivo local incluído

- **Endereços da `interna`.** A rede ganha uma sub-rede explícita, com uma faixa dinâmica (`ip_range`) que não inclui o endereço fixo do `mcp-tfs`. Assim o agente nunca recebe o IP do MCP.
- **Regra versionada no `squid.conf`.** O arquivo ganha `include /etc/squid/local/*.conf`, antes de `http_access deny !portas_liberadas`. A pasta `docker/proxy/local/` é montada no proxy.
- **Regra local (`docker/proxy/local/tfs.conf`, fora do git).** É ela que tem as ACLs de origem (IP do `mcp-tfs`), destino (IP do TFS) e porta (8080), e o `http_access allow` que junta as três. Um `tfs.conf.exemplo` versionado mostra o formato.
- **Arquivo sempre presente.** Um arquivo versionado só com comentários garante que o padrão do `include` sempre casa com algo. Sem o `tfs.conf`, o proxy sobe igual a hoje.
- **O exemplo antigo sai.** O exemplo do TFS liberado na lista `liberados` é removido.

Alternativa considerada: **saída direta do `mcp-tfs`** por uma rede não interna. Rejeitada como padrão: o container guarda a senha e roda dependências de terceiros, e com saída livre alcançaria a internet e toda a LAN. Fica como plano B se o NTLM não atravessar o Squid (veja Riscos).

### 4. Configuração e senha fora do git, sem impedir o ambiente de subir

- **Endereço, coleção e usuário** vêm do `docker/.env`, que o compose já lê para `RAIZ_FONTES` e `TZ` e que o `.gitignore` já ignora (`*.env`). Exemplos: `TFS_URL=http://192.168.100.214:8080/tfs`, `TFS_COLECAO=Projects`, `TFS_USUARIO=DATAVALE\usuario`.
- **A senha** fica em `docker/segredos/tfs_senha`. A pasta `docker/segredos/` entra no `.gitignore` com uma exceção para o `.gitkeep`, e é montada **só** no `mcp-tfs`, como somente leitura.

Alternativa considerada: o bloco `secrets:` do compose. Rejeitada porque o `docker compose up` falha quando o arquivo do secret não existe, e isso derrubaria o ambiente de quem não usa o TFS. Fora do Swarm, esse bloco também é só uma montagem de arquivo. A pasta montada dá o mesmo isolamento e deixa o MCP informar o que falta.

### 5. Registro do MCP nos agentes

- **Claude Code:** `/etc/claude-code/managed-mcp.json`, copiado na imagem como o `managed-settings.json`: de `root`, modo 0444. O servidor é do tipo `http`, com URL `http://mcp-tfs:8000/mcp`.
- **Codex:** o `abrir.sh` passa `-c mcp_servers.tfs.url="http://mcp-tfs:8000/mcp"` ao abrir e ao retomar. A configuração vem do script protegido, sem tocar no `config.toml` do usuário, que fica num volume gravável.
- **`NO_PROXY` e `no_proxy`** do agente ganham `mcp-tfs`.

Alternativa considerada para o Codex: o `entrypoint.sh` gravar o servidor no `~/.codex/config.toml`. Rejeitada porque sobrescreveria a configuração do usuário, num arquivo que o próprio agente pode alterar.

### 6. Busca por SL e período: janela larga na API, filtro e fuso no MCP

- **Período.** O MCP transforma o período pedido (dias no fuso `America/Sao_Paulo`, por padrão hoje, no máximo 31 dias) num intervalo UTC exato.
- **Consulta com folga.** O MCP pede à API uma janela com um dia de folga de cada lado (`searchCriteria.fromDate` e `toDate`, mais autor e `itemPath` quando houver), paginando com `$top` e `$skip`. Depois filtra pelo `createdDate` em UTC. Assim o resultado não depende de como o TFS interpreta o fuso nas datas do filtro.
- **SL e texto filtrados no MCP.** A SL casa com `(?<![A-Za-z0-9])SL\s*<n>(?![0-9])`, sem diferenciar maiúsculas de minúsculas, e o texto casa como trecho contido no comentário.
- **Teto de varredura.** Se a janela passar de 2.000 changesets, a função para e pede um período ou caminho menor.

### 7. Diff: versão anterior pelo número do changeset menos um

- **Arquivos do changeset.** Vêm de `changesets/{id}/changes`, paginado.
- **As duas versões.** A versão nova é o item no changeset `id`. A anterior é o item na versão de changeset `id - 1`, que o TFS resolve como a última versão até ali. Isso dispensa consultar o histórico.
- **Por tipo de mudança:**

| Tipo | Versão anterior | Versão nova |
|---|---|---|
| edit | caminho, `id - 1` | caminho, `id` |
| add | vazia | caminho, `id` |
| delete | caminho, `id - 1` | vazia |
| rename (com ou sem edit) | caminho de origem, `id - 1` | caminho novo, `id` |

- **Formato.** O diff é gerado com `difflib.unified_diff`, com contexto padrão de 3 linhas e máximo de 50, e os cabeçalhos mostram caminho e versão. Como não há branches, os tipos `branch` e `merge` não são tratados à parte. Se aparecerem, caem na regra de `add` e de `edit`.

### 8. Decodificação e binários

Em ordem:
1. BOM de UTF-8, UTF-16 LE ou UTF-16 BE.
2. UTF-8 estrito.
3. Windows-1252.

Sem BOM de UTF-16, um byte nulo nos primeiros 8 KB marca o arquivo como binário. Arquivos acima de 2 MB não são baixados para diff: a resposta diz que o arquivo é grande demais e sugere ler um intervalo de linhas.

### 9. Orçamento de tamanho

- **Teto por resposta:** cerca de 60.000 caracteres.
- **`diff_changeset`:** entrega os arquivos em ordem até o teto e informa os que faltaram e o parâmetro de continuação (`a_partir_do_arquivo`). Um único arquivo maior que o teto é cortado com aviso.
- **`ler_arquivo`:** entrega as linhas até o teto e informa a linha onde continuar.
- **Listas:** padrão de 50 itens, máximo de 200.

### 10. Validação, erros e registro

- **Validação.**
  - Números (changeset, SL) são inteiros positivos.
  - Caminho: `^\$/`, até 400 caracteres, sem caracteres de controle e sem trecho `..`.
  - Datas em `AAAA-MM-DD`.
  - Contexto e quantidades dentro dos limites.
- **Erros.** Tempo esgotado, falha de conexão, 401, 404 e outros códigos viram mensagens curtas. Exceções inesperadas são registradas no log do container e respondidas com uma mensagem genérica.
- **Registro.** Uma linha JSON por chamada no stdout (`docker logs`), com hora, função, parâmetros, resultado e duração. Sem conteúdo e sem credencial.

### 11. Imagem e testes

- **Imagem.** `python:3.12-slim` com tag e digest fixos, usuário sem privilégios e sistema de arquivos somente leitura (`read_only: true`, com `tmpfs` em `/tmp`). No compose, `cap_drop: ALL` e `no-new-privileges`. As dependências são instaladas com `pip install --require-hashes -r requirements.txt`; o `requirements.txt` é gerado com `pip-compile --generate-hashes` dentro de um container.
- **Testes.**
  - Ficam em pytest, no estágio `teste` do Dockerfile (`docker build --target teste docker/mcp-tfs`), para que as dependências de teste não entrem na imagem final.
  - O acesso ao TFS é trocado por respostas gravadas: um changeset real anonimizado, cada tipo de mudança, Windows-1252, binário, 401, 404 e tempo esgotado.
  - A rede e o registro nos agentes são conferidos por roteiro manual, como a seção "Conferir o isolamento" da documentação de instalação.

### 12. Código em camadas

O projeto é dividido em quatro camadas, para que cada arquivo tenha um papel só e a leitura vá de cima para baixo:

```
  cliente MCP (Claude Code / Codex)
          | HTTP
          v
  +------------------+   adaptador MCP: recebe e valida os parametros,
  | tools/           |   chama o service, converte erro em mensagem,
  +--------+---------+   registra a chamada
           v
  +------------------+   regra de negocio: periodo e fuso, filtro de SL,
  | services/        |   versoes do diff, decodificacao, orcamento de tamanho
  +--------+---------+
           v
  +------------------+   infraestrutura: sessao NTLM, proxy, URL, api-version,
  | tfs/client.py    |   erros HTTP viram excecoes proprias
  +------------------+

  models/  (Pydantic): Changeset, Mudanca, DiffArquivo... usados pelas tres camadas
```

```
docker/mcp-tfs/
  Dockerfile, requirements*.in, requirements*.txt
  mcp_tfs/
    servidor.py          monta tudo: le a configuracao, cria o cliente, os services e o MCPServer
    configuracao.py      variaveis do TFS e arquivo da senha
    tools/
      parametros.py      tipos anotados que validam caminho, numero, data e limites
      registro.py        falha conhecida -> ToolError; uma linha de registro por chamada
      changesets.py      listar_changesets, ver_changeset, historico_arquivo
      arquivos.py        diff_changeset, ler_arquivo
    services/
      changesets.py      periodo em Sao Paulo, janela com folga, filtros, ordem
      diff.py            versao anterior (id - 1), difflib, continuacao
      arquivos.py        leitura por intervalo de linhas, continuacao
      texto.py           decodificacao e deteccao de binario
      limites.py         tetos de resposta, de arquivo, de periodo e de varredura
      erros.py           PedidoInvalido: regra recusada, com a mensagem ao agente
    tfs/
      client.py          a unica parte que fala HTTP
      erros.py           ErroTfs e derivados (autenticacao, nao encontrado, sem resposta)
    models/
      changeset.py       Changeset, ListaChangesets, Mudanca, DetalheChangeset
      diff.py            DiffArquivo, ResultadoDiff, TrechoArquivo
  tests/                 falsos.py (cliente e sessao falsos); espelha services/ e tfs/; tools/ pelas chamadas ao servidor
```

Regras:
- **Dependências só para baixo**: `tools` usa `services`; `services` usa `tfs`; todos usam `models`. Os `services` não conhecem o MCP, e o `tfs` não conhece os `services`. Um teste lê os `import` de cada pacote e falha se essa regra for quebrada.
- **Validação na entrada.** Os parâmetros das funções usam os tipos de `tools/parametros.py` (`Annotated` com `Field` e validadores do Pydantic). O `MCPServer` valida antes de chamar a função, e a entrada inválida nunca chega ao `service`. O `ServidorRegistrado` (subclasse do `MCPServer` em `tools/registro.py`) sobrescreve `call_tool` para registrar também as chamadas recusadas na validação.
- **Erros.** O `tfs/client.py` levanta exceções de `tfs/erros.py`, e só o `tools` as converte em mensagem ao agente.
- **Saída.** Os `models` definem o formato das respostas. Como as respostas são montadas campo a campo, nenhum campo do TFS fora do modelo passa adiante, e isso garante que nenhuma URL chegue ao agente.
- **Injeção simples.** O `servidor.py` cria o cliente e passa para os `services` pelo construtor, sem framework de injeção. Nos testes, os `services` recebem um cliente falso.
- **Nomes.** As pastas seguem o exemplo do usuário (`tools`, `services`, `tfs`, `models`). Funções, campos e mensagens ficam em português, como o resto do repositório.

O Pydantic não é dependência nova: já vem com o SDK do MCP. Alternativa considerada: um arquivo por função, com tudo dentro (fatia vertical, como no painel WPF). Rejeitada a pedido do usuário. Além disso, as cinco funções compartilham quase toda a regra (período, versões e decodificação), o que favorece camadas.

## Risks / Trade-offs

- **[NTLM pode não atravessar o Squid em HTTP puro]** → O NTLM exige a mesma conexão do começo ao fim do aperto de mão, e o Squid fixa a conexão por padrão. É a primeira tarefa da implementação, antes de qualquer função. Se falhar, plano B: o `mcp-tfs` ganha uma rede própria com saída direta, as dependências ficam travadas por hash e o desvio é registrado neste design.
- **[Versões fixadas do Claude Code e do Codex podem não aceitar a forma de registro escolhida]** → Verificar `managed-mcp.json` com tipo `http` no Claude Code 2.1.332 e `-c mcp_servers.<nome>.url` no Codex 0.172.0 logo no começo. Confirmado na implementação: os dois funcionam, e o `managed-mcp.json` tem controle exclusivo (`claude mcp add` é recusado no container). Isso foi aceito e registrado na documentação de instalação.
- **[Forma de baixar o conteúdo bruto de um item na `api-version=1.0`]** → Conferir no spike inicial qual pedido devolve os bytes do arquivo para uma versão de changeset. Enquanto isso, o cliente pede com `Accept: application/octet-stream` e manda a versão com os nomes da 1.0 (`versionType`, `version`) e das versões novas (`versionDescriptor.*`); o spike 1.3 decide quais ficam (comentário `shortcut:` em `services/arquivos.py`).
- **[Todos os projetos legíveis]** → Decisão do usuário. Tudo o que o usuário de serviço lê pode chegar ao provedor do modelo, inclusive o histórico de arquivos com segredos antigos. O MCP não filtra.
- **[TFS em HTTP]** → O NTLM não expõe a senha, mas a troca pode ser capturada e atacada fora da rede. O usuário de serviço deve ter uma senha longa e aleatória. O conteúdo dos arquivos já trafega sem criptografia hoje, no Visual Studio de cada dev.
- **[Senha do usuário de serviço expira]** → As funções respondem com a mensagem de falha de autenticação, e a documentação pede à TI uma política de troca da senha.
- **[Comentários e código do TFS chegam ao modelo]** → Podem conter texto que tenta instruir o agente. O impacto é limitado porque o MCP só lê, e as respostas vão como dados.
- **[Carga no TFS]** → Teto de 31 dias, teto de 2.000 changesets por varredura, listas limitadas e uma sessão só.

## Migration Plan

1. Rodar o spike: subir só o proxy e um container temporário com o IP do `mcp-tfs` para confirmar o NTLM pelo Squid, o download de um item e o registro nos agentes.
2. Pedir à TI a confirmação do usuário de serviço: grupo somente leitura, senha longa e logon interativo negado.
3. Implementar o MCP e os testes. Ajustar o compose, o Squid, o Dockerfile do agente, o `abrir.sh` e o `verificar.sh`.
4. Em cada máquina:
   - preencher o `docker/.env` e o `docker/segredos/tfs_senha`;
   - copiar o `tfs.conf.exemplo` para `tfs.conf`;
   - rodar `docker compose up -d --build`.
5. **Volta atrás:** remover o `tfs.conf` e parar o `mcp-tfs`. O agente e o proxy continuam como antes. Como o painel não muda, não há versão do app para voltar.
