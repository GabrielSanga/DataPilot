# Proposal

## Why

A revisão de código depois do check-in exige que o agente leia changesets e diffs do TFS 2015 (TFVC) da empresa. Hoje o container não alcança o TFS, e a única receita documentada para liberar o acesso (PAT e o servidor liberado no Squid) não funciona no TFS 2015, que não tem PAT. Além disso, ela colocaria o TFS e a credencial ao alcance do próprio agente. Esta change dá aos agentes uma leitura do TFS por funções fixas de um servidor MCP isolado. O agente nunca recebe a credencial e nunca tem um caminho de rede até o TFS.

## What Changes

- **Novo serviço `mcp-tfs` no compose.** É um servidor MCP em Python, num container próprio, ligado só à rede `interna`. A única saída dele é o proxy, que deixa esse container (e só ele) chegar ao endereço e à porta do TFS. Ele se autentica no TFS por NTLM com um usuário do AD que está num grupo somente leitura. A senha fica num arquivo local montado só no container do MCP.
- **Funções para revisão de código, todas somente leitura:**
  - listar changesets de um período, com filtro pelo número da SL no comentário (`SL 819234 V 3.26.10.10`), por texto, autor e caminho;
  - ver um changeset;
  - ver o diff de cada arquivo de um changeset contra a versão anterior;
  - ler um arquivo numa versão;
  - ver o histórico de um arquivo.
- **O agente continua sem rota para o TFS.** O proxy segue recusando o TFS para o agente, pelo proxy ou direto. O MCP é a única forma de leitura. O servidor MCP vem registrado no Claude Code e no Codex por configuração que o usuário dos agentes não altera, e o endereço do MCP passa a não usar o proxy no container do agente.
- **Configuração local fora do git:** o endereço do TFS, a coleção, o usuário e a senha ficam no `.env` e num arquivo de senha local, nenhum dos dois versionado.
- **BREAKING (documentação):** sai a receita "TFS com acesso somente leitura" (PAT e o servidor liberado no Squid para o agente) de `docs/instalacao-container.md` e o exemplo correspondente em `docker/proxy/squid.conf`. Entra a configuração do `mcp-tfs`.

## Capabilities

### New Capabilities

- `acesso-tfs`: a leitura do TFS pelos agentes por meio do servidor MCP. Cobre as funções e os parâmetros, a validação das entradas, o filtro pela SL e pelo período, o diff contra a versão anterior, os limites de tamanho, as respostas sem links do servidor, a credencial isolada e o fato de só fazer leitura.

### Modified Capabilities

- `ambiente-container`:
  - o ambiente passa a ter três serviços (agente, proxy e `mcp-tfs`);
  - a regra de rede ganha a exceção do `mcp-tfs` para o TFS, mas o agente continua recusado;
  - as montagens deixam claro que o agente não vê a senha do TFS;
  - a configuração do MCP nos agentes passa a vir do ambiente, num local que o agente não altera.

## Impact

- **Container (`docker/`):**
  - `compose.yml`: serviço `mcp-tfs`, IP fixo na rede `interna`, pasta da senha montada só nele, `NO_PROXY` do agente;
  - `proxy/squid.conf`: regra por IP de origem para o TFS, e sai o exemplo do TFS liberado ao agente;
  - nova pasta `docker/mcp-tfs/` com o código Python, o `Dockerfile`, as dependências com hash e os testes;
  - `Dockerfile` do agente: configuração gerenciada do MCP para o Claude Code;
  - `painel/abrir.sh`: registro do MCP ao abrir o Codex;
  - `testes/verificar.sh`: os casos do Codex mudam de argumentos.
- **Painel WPF:** nenhuma mudança. O comando do `docker exec` e o `abrir.sh` continuam com os mesmos parâmetros.
- **Dependências novas (só no container `mcp-tfs`):** SDK oficial do MCP para Python, `requests` e `requests_ntlm` (>= 1.2), fixadas por versão e hash.
- **Documentação:**
  - `docs/instalacao-container.md`: configuração do `.env`, do arquivo de senha e verificação do isolamento;
  - `docs/arquitetura.md`: tabela do container;
  - `docs/PRD.md`: o agente não alcança o TFS, só o MCP alcança.
- **Sistemas externos:** o TFS 2015 em `http://192.168.100.214:8080/tfs`, coleção `Projects`, passa a receber leitura do usuário de serviço do AD.
- **Fora do escopo:**
  - shelvesets, labels, branches e merges;
  - work items;
  - busca no conteúdo do código (o TFS 2015 não tem Code Search);
  - restrição por projeto (todos os projetos ficam legíveis);
  - qualquer escrita no TFS;
  - diff combinado de vários changesets de uma SL (cada changeset é comparado com a sua versão anterior).
