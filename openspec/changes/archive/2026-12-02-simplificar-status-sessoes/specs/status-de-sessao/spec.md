# Spec Delta

## MODIFIED Requirements

### Requirement: Arquivo de status por sessão
O hook SHALL criar, no `SessionStart`, um arquivo por sessão em `C:\ProgramData\Painel\sessoes\<session_id>.json`, contendo um objeto JSON com exatamente os campos `agente`, `session_id` e `cwd`. O arquivo SHALL ser criado uma única vez: se ele já existir, o hook SHALL NOT alterá-lo. Qualquer outro evento SHALL ser ignorado sem criar nem alterar arquivos.

#### Scenario: Primeiro evento da sessão
- **WHEN** o hook recebe `SessionStart` de uma sessão que ainda não tem arquivo
- **THEN** o arquivo `<session_id>.json` é criado com os três campos preenchidos

#### Scenario: Sessão retomada
- **WHEN** o hook recebe `SessionStart` de uma sessão que já tem arquivo, como na retomada
- **THEN** o arquivo permanece inalterado, inclusive a data de criação

#### Scenario: Evento seguinte da mesma sessão
- **WHEN** o hook recebe `UserPromptSubmit`, `Stop`, `Notification` ou qualquer evento diferente de `SessionStart`
- **THEN** nenhum arquivo é criado ou alterado

#### Scenario: Sessão nova depois de /clear
- **WHEN** o usuário executa `/clear` e o hook recebe `SessionStart` com um identificador novo
- **THEN** surge um arquivo para o identificador novo, e o da sessão anterior continua como estava

### Requirement: Identificação do agente
O campo `agente` SHALL ser `claude` para sessões do Claude Code e `codex` para sessões do Codex, conforme o agente que disparou o hook.

#### Scenario: Sessão do Codex
- **WHEN** o `SessionStart` é disparado por uma sessão do Codex
- **THEN** o arquivo da sessão registra `agente` igual a `codex`

### Requirement: Hook silencioso e não bloqueante
O hook SHALL NOT escrever na saída padrão e SHALL terminar com código de saída 0 em qualquer circunstância, inclusive entrada inválida, evento desconhecido ou falha ao gravar.

#### Scenario: Entrada que não é JSON
- **WHEN** o hook recebe na entrada padrão um texto que não é JSON válido
- **THEN** ele termina com código 0, sem saída padrão e sem criar ou alterar arquivos

#### Scenario: Pasta de status indisponível
- **WHEN** a pasta de status não existe ou não aceita escrita
- **THEN** o hook termina com código 0 e sem saída padrão

#### Scenario: Evento de início de sessão
- **WHEN** o hook processa `SessionStart`
- **THEN** nenhum texto é adicionado ao contexto do agente

### Requirement: Arquivo de status sem conteúdo sensível
O arquivo de status SHALL NOT conter texto de prompts, entradas ou saídas de ferramentas, caminhos de transcrição ou qualquer dado do evento além dos três campos do contrato.

#### Scenario: Prompt com conteúdo confidencial
- **WHEN** o hook recebe `UserPromptSubmit` com o texto do prompt no evento
- **THEN** nenhum arquivo da pasta de status contém esse texto

#### Scenario: Evento com caminho de transcrição
- **WHEN** o hook recebe `SessionStart` com o caminho da transcrição e a origem do início no evento
- **THEN** o arquivo de status não contém esses valores

### Requirement: Status das sessões no container
O hook do container SHALL gravar na pasta de status, que o container vê como `/status`, com o contrato do arquivo de status. O `cwd` SHALL ser o caminho dentro do container, como `/workspace/Faturamento`.

#### Scenario: Sessão no container
- **WHEN** o hook do container recebe `SessionStart` de uma sessão aberta em `/workspace/Faturamento`
- **THEN** surge `C:\ProgramData\Painel\sessoes\<session_id>.json` com os três campos e `cwd` igual a `/workspace/Faturamento`

#### Scenario: Associação ao repositório
- **WHEN** o painel lê um arquivo de status com `cwd` igual a `/workspace/Faturamento`
- **THEN** a sessão é associada ao repositório `Faturamento`

#### Scenario: Repositório cadastrado por caminho completo
- **WHEN** o painel lê um arquivo de status com `cwd` igual a `/openspec/ERP/Faturamento` e há o repositório `C:\openspec\ERP\Faturamento`
- **THEN** a sessão é associada a esse repositório

## REMOVED Requirements

### Requirement: Mapa de evento para status
**Reason**: O painel deixa de mostrar status; o andamento da sessão se vê no terminal embutido.
**Migration**: Só o `SessionStart` é tratado, para registrar o início da sessão. O indicador da linha mostra se o terminal da sessão está aberto no painel.

### Requirement: Notificações filtradas por tipo
**Reason**: Sem status, não há mais "precisa de atenção" a registrar.
**Migration**: Nenhuma. Pedidos de permissão aparecem no próprio terminal da sessão.

### Requirement: Eventos fora de ordem não regridem o status
**Reason**: O arquivo é criado uma única vez, por um evento síncrono; não há mais eventos concorrentes para ordenar.
**Migration**: Nenhuma.

### Requirement: Escrita atômica
**Reason**: O arquivo deixa de ser substituído. Ele é criado uma vez, com poucos bytes, e o painel ignora um arquivo incompleto até a leitura seguinte.
**Migration**: Nenhuma.

### Requirement: Marcador de criação no container
**Reason**: Como o arquivo não é mais substituído, a data de criação do próprio `<session_id>.json` é a do início da sessão.
**Migration**: O painel lê a data de criação do `<session_id>.json`. Os marcadores `.criado` antigos ficam na pasta e são ignorados.
