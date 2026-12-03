# ambiente-container Specification

## Purpose
Define o ambiente Docker em que o Claude Code e o Codex rodam: o que ele alcança na rede, o que ele vê da máquina e o que fica protegido do próprio agente, para que nenhuma sessão chegue aos servidores da empresa nem às credenciais de quem usa o painel.

## Requirements

### Requirement: Ambiente versionado e iniciado por um comando
O repositório SHALL conter, na pasta `docker`, tudo o que é preciso para construir e subir o ambiente: a imagem do agente com Claude Code, Codex, git e os scripts do painel, a imagem do servidor MCP do TFS e um compose com o serviço do agente, o serviço do proxy e o serviço `mcp-tfs`. O ambiente SHALL subir com `docker compose up -d` nessa pasta, e o container do agente SHALL ter o nome `datapilot-agente`.

#### Scenario: Primeira instalação
- **WHEN** o usuário executa `docker compose up -d` na pasta `docker` com o Docker Desktop em execução e a configuração do TFS preenchida
- **THEN** os containers do agente, do proxy e do `mcp-tfs` ficam em execução, e o do agente se chama `datapilot-agente`

#### Scenario: Agentes disponíveis
- **WHEN** o usuário executa `docker exec datapilot-agente claude --version` e `docker exec datapilot-agente codex --version`
- **THEN** os dois comandos mostram a versão instalada na imagem

### Requirement: Rede restrita a destinos liberados
O container do agente SHALL NOT ter rota direta para nenhuma rede. Todo acesso de saída SHALL passar pelo proxy, que SHALL permitir só os destinos da lista em `docker/proxy/squid.conf` e recusar os demais. A lista padrão SHALL conter só os destinos que o Claude Code e o Codex precisam para funcionar. O proxy SHALL liberar o endereço e a porta do TFS só para o container `mcp-tfs`, identificado pelo endereço de origem, e SHALL recusá-los para o container do agente.

#### Scenario: Servidor da empresa
- **WHEN** um processo dentro do container do agente tenta conectar a um servidor da rede da empresa, pelo proxy ou direto
- **THEN** a conexão é recusada

#### Scenario: TFS a partir do agente
- **WHEN** um processo dentro do container do agente tenta conectar ao endereço e à porta do TFS, pelo proxy ou direto
- **THEN** a conexão é recusada e o proxy registra a recusa no seu log

#### Scenario: TFS a partir do MCP
- **WHEN** o servidor MCP do TFS faz uma requisição ao TFS
- **THEN** a requisição passa pelo proxy e é atendida

#### Scenario: Outro destino a partir do MCP
- **WHEN** um processo dentro do container `mcp-tfs` tenta conectar a um site da internet ou a outro servidor da rede da empresa
- **THEN** a conexão é recusada

#### Scenario: API dos agentes
- **WHEN** o Claude Code ou o Codex faz uma requisição à API do seu fornecedor
- **THEN** a requisição passa pelo proxy e é atendida

#### Scenario: Destino fora da lista
- **WHEN** um processo dentro do container pede ao proxy um site que não está na lista
- **THEN** o proxy recusa a requisição e registra a recusa no seu log

### Requirement: Montagens mínimas
O container do agente SHALL ver, da máquina, só a raiz dos fontes em `/workspace` (leitura e escrita), a pasta `C:\openspec\ERP` em `/openspec/ERP` (leitura e escrita), a pasta de status em `/status` (escrita) e volumes próprios do Docker para a configuração e o login dos agentes. O container SHALL NOT ter acesso ao perfil do Windows de nenhum usuário, ao Credential Manager, a chaves SSH do Windows, ao socket do Docker nem ao arquivo com a senha do TFS.

#### Scenario: Repositório visível
- **WHEN** existe a pasta `C:\Fontes\Faturamento`
- **THEN** dentro do container ela aparece como `/workspace/Faturamento`, com o mesmo conteúdo

#### Scenario: Pasta do OpenSpec visível
- **WHEN** existe a pasta `C:\openspec\ERP\Faturamento`
- **THEN** dentro do container ela aparece como `/openspec/ERP/Faturamento`, com o mesmo conteúdo

#### Scenario: Perfil do Windows
- **WHEN** um processo dentro do container procura arquivos do perfil do usuário principal, como `.git-credentials` ou a pasta `.ssh`
- **THEN** nenhum desses arquivos existe dentro do container

#### Scenario: Socket do Docker
- **WHEN** um processo dentro do container procura `/var/run/docker.sock`
- **THEN** o arquivo não existe

#### Scenario: Senha do TFS
- **WHEN** um processo dentro do container do agente procura a senha do TFS em todo o sistema de arquivos
- **THEN** não a encontra

### Requirement: Agente sem privilégios no container
Os agentes SHALL rodar no container com um usuário que não é `root`, sem capabilities do Linux e sem poder ganhar privilégios (`no-new-privileges`).

#### Scenario: Tentativa de virar root
- **WHEN** um processo do agente tenta executar `sudo` ou `su`
- **THEN** a tentativa falha

### Requirement: Scripts do painel protegidos dentro da imagem
O script de abertura e o hook de status SHALL ficar em `/opt/painel`, dentro da imagem, pertencendo a `root` e só com leitura e execução para o usuário dos agentes. Uma versão nova dos scripts SHALL chegar ao container só pela reconstrução da imagem.

#### Scenario: Agente tenta alterar o hook
- **WHEN** um processo do agente tenta modificar ou excluir um arquivo em `/opt/painel`
- **THEN** a operação é negada

#### Scenario: Versão nova dos scripts
- **WHEN** um script em `docker/painel` muda e o usuário executa `docker compose up -d --build`
- **THEN** o container passa a usar a versão nova

### Requirement: Hooks configurados pelo ambiente
O hook de `SessionStart` do Claude Code e do Codex SHALL vir configurado no ambiente, apontando para o hook em `/opt/painel`, sem passo manual além da confirmação de confiança que o Codex exige. Nenhum outro evento de hook SHALL ser configurado pelo ambiente. A configuração do Claude Code SHALL ficar num local que o usuário dos agentes não pode alterar. O hook do container SHALL cumprir o contrato do arquivo de status, da validação do identificador e do silêncio definidos em `status-de-sessao`.

#### Scenario: Sessão nova no container
- **WHEN** uma sessão do Claude Code é aberta no container
- **THEN** surge em `C:\ProgramData\Painel\sessoes` o arquivo de status dessa sessão, com `agente`, `session_id` e `cwd`

#### Scenario: Agente tenta desligar os hooks do Claude
- **WHEN** um processo do agente tenta alterar a configuração de hooks do Claude Code definida pelo ambiente
- **THEN** a operação é negada e os hooks continuam valendo

#### Scenario: Primeira sessão do Codex
- **WHEN** o Codex é aberto pela primeira vez no container, ou pela primeira vez depois de a configuração de hooks do painel mudar
- **THEN** ele pede para confiar nos hooks do painel e, depois de confirmados, registra o início das sessões seguintes sem nova confirmação

### Requirement: Login persistente
O login e o histórico de conversas dos agentes SHALL ficar em volumes do Docker e SHALL sobreviver a reiniciar, parar ou recriar o container.

#### Scenario: Container recriado
- **WHEN** o usuário fez login no Claude Code e no Codex e recria o container com `docker compose up -d --force-recreate`
- **THEN** os dois agentes continuam autenticados, e as conversas anteriores podem ser retomadas

### Requirement: Container do MCP isolado e sem privilégios
O container `mcp-tfs` SHALL ficar só na rede interna, sem porta publicada na máquina, sem montagens da máquina além do arquivo com a senha do TFS. O processo SHALL rodar com um usuário que não é `root`, sem capabilities do Linux e sem poder ganhar privilégios.

#### Scenario: Porta do MCP fora do container
- **WHEN** o usuário tenta acessar a porta do servidor MCP pelo Windows ou por outra máquina da rede
- **THEN** a conexão não é atendida

#### Scenario: Tentativa de virar root no MCP
- **WHEN** um processo dentro do container `mcp-tfs` tenta executar `sudo` ou `su`
- **THEN** a tentativa falha

### Requirement: Servidor MCP do TFS configurado pelo ambiente
O Claude Code e o Codex SHALL encontrar o servidor MCP do TFS já configurado ao abrir, sem passo manual. A configuração do Claude Code SHALL ficar num local que o usuário dos agentes não pode alterar, e o Codex SHALL recebê-la do script de abertura protegido. A conexão do agente ao MCP SHALL NOT passar pelo proxy.

#### Scenario: Sessão nova com o MCP
- **WHEN** uma sessão do Claude Code ou do Codex é aberta pelo painel no container
- **THEN** as funções do servidor MCP do TFS estão disponíveis na sessão

#### Scenario: Agente tenta remover a configuração do MCP do Claude
- **WHEN** um processo do agente tenta alterar ou excluir a configuração do MCP definida pelo ambiente
- **THEN** a operação é negada

### Requirement: Configuração do TFS fora do repositório
O endereço do TFS, a coleção e o usuário de serviço SHALL ser lidos de um arquivo de configuração local, e a senha de um arquivo de senha local, nenhum dos dois versionado no git. Sem essa configuração, o `mcp-tfs` SHALL informar o que falta no seu log e as funções SHALL responder que o acesso ao TFS não está configurado.

#### Scenario: Configuração ausente
- **WHEN** o ambiente sobe sem o arquivo de senha do TFS
- **THEN** o log do `mcp-tfs` diz que a senha não foi configurada, e uma chamada de função responde que o acesso ao TFS não está configurado

#### Scenario: Arquivos locais fora do git
- **WHEN** o usuário cria o arquivo de configuração e o arquivo de senha na pasta `docker`
- **THEN** o `git status` não mostra nenhum dos dois
