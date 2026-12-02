# Tasks

Regras de todo grupo:
- Os testes do MCP rodam com `docker build --target teste docker/mcp-tfs`, e o grupo só termina com eles verdes. Não há Python no Windows: tudo o que é Python roda em container.
- O painel WPF não muda. Se algum grupo tocar em `src/`, a tarefa está errada.
- Tarefas marcadas com **[manual]** são feitas pelo usuário, numa máquina da rede da empresa, com acesso ao TFS e com a senha do usuário de serviço. Essa senha nunca vai para chat, commit ou log.

## 1. Spikes de viabilidade

- [ ] 1.1 **[manual]** Confirmar com a TI o usuário de serviço: pertence a um grupo do TFS só com leitura, tem senha longa e aleatória e não pode fazer logon interativo. Verificar com o `Invoke-RestMethod` de changesets na coleção `Projects` usando esse usuário (e não a credencial pessoal), que deve devolver um changeset
- [ ] 1.2 **[manual]** Testar o NTLM passando pelo Squid:
  - criar um `tfs.conf` provisório no proxy liberando um IP fixo de teste para `192.168.100.214:8080`;
  - subir um container temporário nesse IP, na rede `interna`;
  - rodar `curl --ntlm -u 'DATAVALE\usuario' -x http://proxy:3128 "<TFS_URL>/Projects/_apis/tfvc/changesets?$top=1&api-version=1.0"`.

  Verificar que volta 200, e não 401 em ciclo, e que o mesmo `curl` a partir do `datapilot-agente` é recusado com `TCP_DENIED` no log do proxy. Se o 200 não vier, aplicar o plano B do design (rede própria com saída direta para o `mcp-tfs`) e registrar o desvio no `design.md`
- [ ] 1.3 **[manual]** No mesmo container temporário, conferir na `api-version=1.0`:
  - o pedido que devolve os bytes de um arquivo numa versão de changeset (`Accept: application/octet-stream` ou o parâmetro de download);
  - que pedir a versão `id - 1` de um arquivo devolve a versão anterior ao changeset `id`;
  - que `changesets/{id}/changes` traz o caminho de origem numa renomeação.

  Registrar no `design.md` (decisão 7) as formas de pedido confirmadas

## 2. Projeto do MCP: imagem, configuração e acesso ao TFS

- [ ] 2.1 Criar `docker/mcp-tfs/` com:
  - `Dockerfile` em dois estágios (`teste` e final), a partir de `python:3.12-slim` com tag e digest fixos e usuário sem privilégios;
  - `requirements.in` e `requirements-teste.in` (SDK do MCP, `requests`, `requests_ntlm>=1.2`; `pytest`);
  - `requirements.txt` e `requirements-teste.txt` gerados com `pip-compile --generate-hashes` dentro de um container.

  Verificar que `docker build docker/mcp-tfs` e `docker build --target teste docker/mcp-tfs` passam com `pip install --require-hashes`, e que `docker run --rm <imagem> id -u` não devolve 0
- [ ] 2.2 Criar as camadas da decisão 12 do design (`mcp_tfs/tools`, `services`, `tfs` e `models`, e `servidor.py` e `configuracao.py` na raiz do pacote) e o teste de regra de dependências, que lê os `import` de cada pacote e falha se `services` importar `tools` ou o SDK do MCP, ou se `tfs` importar `services` ou `tools`. Verificar que o teste passa e que ele falha quando um `import` proibido é acrescentado de propósito
- [ ] 2.3 Implementar `configuracao.py`: `TFS_URL`, `TFS_COLECAO` e `TFS_USUARIO` do ambiente, e a senha de `/run/segredos/tfs_senha`. Com algo faltando, o servidor sobe, registra no log o que falta (sem valores) e toda função responde que o acesso ao TFS não está configurado. Verificar com testes para cada item ausente
- [ ] 2.4 Implementar `tfs/client.py` e `tfs/erros.py`:
  - uma `requests.Session` com NTLM, o proxy e um tempo limite;
  - URL sempre montada como base configurada mais caminho fixo, com os parâmetros em `params=`;
  - erros (tempo esgotado, falha de conexão, 401, 404, outros códigos) levantados como exceções de `tfs/erros.py`, sem corpo da resposta nem credencial;
  - pausa de 5 minutos nas chamadas depois de um 401.

  Verificar com testes em `tests/tfs/`, usando uma sessão falsa, para cada tipo de erro, para a pausa depois do 401 e para a ausência do usuário e da senha nas exceções
- [ ] 2.5 Implementar em `tools/`:
  - `parametros.py`, com os tipos anotados de validação: número inteiro positivo, caminho `$/` sem `..` nem caracteres de controle e com até 400 caracteres, data `AAAA-MM-DD`, limites de quantidade e de contexto;
  - o envoltório comum das funções, que converte as exceções de `tfs/erros.py` em mensagem ao agente e registra uma linha JSON por chamada no stdout, com hora, função, parâmetros, resultado e duração.

  Verificar com testes que uma entrada inválida não chega ao `service`, que cada exceção vira a mensagem da spec e que a linha de registro não traz conteúdo nem senha
- [ ] 2.6 Implementar `servidor.py`: lê a configuração, cria o cliente e os `services` (injetando o cliente pelo construtor) e sobe o FastMCP em *streamable HTTP* na porta 8000, caminho `/mcp`, ainda sem funções. Verificar que o container responde ao `initialize` do MCP a partir de outro container na mesma rede

## 3. Ambiente: compose, proxy e arquivos locais

- [ ] 3.1 No `docker/compose.yml`:
  - sub-rede explícita na `interna`, com `ip_range` que exclui o IP fixo do MCP;
  - serviço `mcp-tfs` com build de `./mcp-tfs`, IP fixo, `read_only: true`, `tmpfs` em `/tmp`, `cap_drop: ALL` e `no-new-privileges`;
  - no `mcp-tfs`, as variáveis do TFS vindas do `.env` e `./segredos` montado em `/run/segredos` como somente leitura, sem `ports:`;
  - `mcp-tfs` acrescentado ao `NO_PROXY` e ao `no_proxy` do agente.

  Verificar com `docker compose config` e, com o ambiente no ar:
  - o IP do agente é diferente do IP do MCP;
  - `docker exec datapilot-agente ls /run/segredos` falha;
  - a porta 8000 não responde a partir do Windows
- [ ] 3.2 No `squid.conf`:
  - acrescentar `include /etc/squid/local/*.conf` antes de `http_access deny !portas_liberadas`;
  - remover o exemplo comentado do TFS na lista `liberados`.

  Criar `docker/proxy/local/` com um `.conf` versionado só de comentários e o `tfs.conf.exemplo` (ACLs de origem, destino e porta 8080, e o `http_access allow`), e montar a pasta no proxy. Verificar que:
  - o proxy sobe sem `tfs.conf`;
  - com `tfs.conf`, o `mcp-tfs` alcança o TFS;
  - o agente continua recusado (`TCP_DENIED`);
  - o `mcp-tfs` é recusado para `https://example.com`
- [ ] 3.3 No `.gitignore`, ignorar `docker/segredos/*` (exceto o `.gitkeep` versionado) e `docker/proxy/local/tfs.conf`. Verificar que, com `docker/.env`, `docker/segredos/tfs_senha` e `tfs.conf` criados, o `git status` não mostra nenhum deles
- [ ] 3.4 Em `docs/instalacao-container.md`:
  - trocar a seção "TFS com acesso somente leitura" pela configuração do `mcp-tfs`: usuário de serviço, `.env`, arquivo de senha, `tfs.conf` e `docker compose up -d --build`;
  - acrescentar à seção "Conferir o isolamento" os casos do TFS a partir do agente e da senha fora do container do agente.

  Atualizar a tabela do container em `docs/arquitetura.md` e a linha de segurança do `docs/PRD.md`, que passa a dizer que o agente alcança o TFS só pelo MCP. Verificar rodando os comandos da documentação exatamente como estão escritos

## 4. Funções de busca: changesets e histórico

- [ ] 4.1 Implementar `listar_changesets` (regra em `services/changesets.py`, modelos em `models/changeset.py`, função em `tools/changesets.py`):
  - período em dias de São Paulo, hoje por padrão, no máximo 31 dias;
  - consulta à API com um dia de folga de cada lado, paginada, depois filtrada pelo `createdDate` em UTC;
  - filtros de SL (casamento exato), texto, autor e caminho;
  - ordem do mais novo para o mais antigo, com data e hora em São Paulo;
  - teto de 2.000 changesets varridos e listas com padrão de 50 e máximo de 200.

  Verificar com testes do `service` com cliente falso, cobrindo os cenários da spec: hoje, check-in às 22:30, período longo, SL do dia, número contido em outro, comentário com exceção, SL com vários changesets, caminho e texto
- [ ] 4.2 Implementar `historico_arquivo` em `services/changesets.py` e `tools/changesets.py` (changesets que alteraram o caminho, do mais novo para o mais antigo, até a quantidade pedida). Verificar com teste do cenário "Últimas alterações"
- [ ] 4.3 Escrever a descrição de cada função voltada ao agente: quando usar, exemplo de pedido por SL, formato do caminho e das datas. Verificar com teste que as funções registradas no servidor até aqui são exatamente as esperadas

## 5. Funções de leitura: changeset, diff e arquivo

- [ ] 5.1 Implementar em `services/texto.py` a decodificação (BOM UTF-8/UTF-16, UTF-8 estrito, Windows-1252), a detecção de binário (byte nulo nos primeiros 8 KB sem BOM UTF-16) e o teto de 2 MB por arquivo. Verificar com testes para cada codificação, incluindo a linha `// Revisão do cálculo` em Windows-1252, e para um binário
- [ ] 5.2 Implementar `ver_changeset` (`services/changesets.py`, `tools/changesets.py`): autor, data em São Paulo, comentário inteiro e arquivos com o tipo de mudança e o caminho de origem nas renomeações, montados só com campos da lista fechada. Verificar com testes do changeset existente, do inexistente e de que nenhuma URL do TFS (`localhost:8080`) aparece na resposta
- [ ] 5.3 Implementar `diff_changeset` (regra em `services/diff.py`, modelos em `models/diff.py`, função em `tools/arquivos.py`):
  - versão anterior em `id - 1` (no caminho de origem, no caso de renomeação);
  - inclusão contra vazio e exclusão para vazio;
  - `difflib.unified_diff` com contexto padrão de 3 e máximo de 50;
  - filtro por arquivos;
  - teto de cerca de 60.000 caracteres, com continuação por `a_partir_do_arquivo` e corte com aviso num arquivo maior que o teto.

  Verificar com testes dos cenários da spec (editado, incluído, excluído, renomeado e editado, só alguns arquivos, binário, changeset com muitos arquivos)
- [ ] 5.4 Implementar `ler_arquivo` (`services/arquivos.py`, `tools/arquivos.py`): versão de um changeset ou a mais recente, linhas numeradas, intervalo de linhas e continuação ao passar do teto. Verificar com testes de "Contexto em volta do diff", "Arquivo que não existia na versão" e "Arquivo grande", e que as cinco funções registradas são exatamente as da spec

## 6. Registro do MCP nos agentes

- [ ] 6.1 Criar `docker/painel/claude-managed-mcp.json` com o servidor `tfs` do tipo `http` em `http://mcp-tfs:8000/mcp`, e copiá-lo no `Dockerfile` do agente para `/etc/claude-code/managed-mcp.json`, de `root`, modo 0444. Verificar que:
  - numa sessão do Claude Code 2.1.332 no container, `/mcp` mostra o servidor `tfs` conectado com as cinco funções;
  - `touch /etc/claude-code/managed-mcp.json` como `node` falha.

  Se o arquivo tiver controle exclusivo dos servidores MCP, registrar isso na documentação de instalação
- [ ] 6.2 No `abrir.sh`, passar `-c 'mcp_servers.tfs.url="http://mcp-tfs:8000/mcp"'` ao Codex ao abrir e ao retomar. Ajustar no `docker/testes/verificar.sh` os casos "codex novo: sem argumentos" e "codex retomar: resume" para os argumentos novos. Verificar que o `verificar.sh` termina com `Falhas: 0` e que, numa sessão do Codex 0.172.0 aberta pelo painel, o servidor `tfs` aparece com as cinco funções
- [ ] 6.3 Atualizar a linha de `painel/` na tabela do container em `docs/arquitetura.md` e a seção de atualização dos agentes em `docs/instalacao-container.md`: ao mudar a versão do Claude Code ou do Codex, conferir de novo o registro do MCP. Verificar que os dois documentos citam o `managed-mcp.json` e o `-c` do `abrir.sh`

## 7. Verificação integrada

- [ ] 7.1 **[manual]** Numa sessão do Claude Code aberta pelo painel, pedir "busque o changeset da SL <número real> de hoje e compare com a versão anterior". Verificar que o agente usa `listar_changesets` com a SL e depois `diff_changeset`, e que o diff confere com o "Compare with Previous Version" do Visual Studio para o mesmo changeset
- [ ] 7.2 **[manual]** Repetir a 7.1 numa sessão do Codex, e pedir também o histórico de um arquivo do changeset e um trecho dele com `ler_arquivo`. Verificar que os resultados batem com o Source Control Explorer
- [ ] 7.3 **[manual]** Rodar a seção "Conferir o isolamento" da documentação. Verificar que:
  - o TFS é recusado a partir do agente, pelo proxy e direto;
  - a senha não aparece no container do agente;
  - `docker logs` do `mcp-tfs` não mostra senha nem conteúdo de arquivos;
  - o proxy registra só o IP do MCP nas requisições ao TFS
- [ ] 7.4 **[manual]** Com o `tfs.conf` e a senha removidos, rodar `docker compose up -d`. Verificar que o agente e o proxy sobem normalmente, que o painel abre sessões e que as funções do MCP respondem que o acesso ao TFS não está configurado
