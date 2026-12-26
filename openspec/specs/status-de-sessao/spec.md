# status-de-sessao Specification

## Purpose

Registra o status de cada sessão do Claude Code e do Codex em arquivos que o Painel de Demandas lê, para que o usuário veja o que está executando, aguardando ou pedindo atenção sem interpretar a tela do terminal.

## Requirements

### Requirement: Arquivo de status por sessão
O hook SHALL criar, no `SessionStart`, um arquivo por sessão em `C:\ProgramData\Painel\sessoes\<session_id>.json`, contendo um objeto JSON com exatamente os campos `agente`, `session_id` e `cwd` e, na sessão nova do Codex aberta pelo painel, também `lancamento`, com o identificador do lançamento pendente recebido do script de abertura. Se esse valor não for um GUID canônico, o arquivo SHALL ser criado sem ele. O arquivo SHALL ser criado uma única vez: se ele já existir, o hook SHALL NOT alterá-lo. Qualquer outro evento SHALL ser ignorado sem criar nem alterar arquivos. Um `SessionStart` sem arquivo de conversa (`transcript_path`) SHALL ser ignorado também: é uma sessão interna do agente, que não pode ser retomada.

#### Scenario: Primeiro evento da sessão
- **WHEN** o hook recebe `SessionStart` de uma sessão que ainda não tem arquivo
- **THEN** o arquivo `<session_id>.json` é criado com os três campos preenchidos

#### Scenario: Sessão nova do Codex aberta pelo painel
- **WHEN** o hook recebe `SessionStart` de uma sessão do Codex aberta com o lançamento `aaaaaaaa-1111-4111-8111-aaaaaaaaaaaa`
- **THEN** o arquivo traz também `lancamento` igual a `aaaaaaaa-1111-4111-8111-aaaaaaaaaaaa`

#### Scenario: Sessão retomada
- **WHEN** o hook recebe `SessionStart` de uma sessão que já tem arquivo, como na retomada
- **THEN** o arquivo permanece inalterado, inclusive a data de criação

#### Scenario: Evento seguinte da mesma sessão
- **WHEN** o hook recebe `UserPromptSubmit`, `Stop`, `Notification` ou qualquer evento diferente de `SessionStart`
- **THEN** nenhum arquivo é criado ou alterado

#### Scenario: Conversa interna do Codex
- **WHEN** o Codex abre uma conversa interna, como a que gera o título da sessão, e o hook recebe o `SessionStart` dela sem `transcript_path`
- **THEN** nenhum arquivo é criado, e o painel mostra só a sessão do usuário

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

### Requirement: Validação do identificador de sessão
O hook SHALL gravar apenas quando `session_id` casar com `^[A-Za-z0-9_-]{1,100}$`. Para qualquer outro valor, o hook SHALL NOT criar nem alterar arquivos.

#### Scenario: Identificador com separador de caminho
- **WHEN** o hook recebe um evento cujo `session_id` contém `\`, `/` ou `.`
- **THEN** nenhum arquivo é criado ou alterado, dentro ou fora da pasta de status

#### Scenario: Identificador ausente
- **WHEN** o hook recebe um evento sem `session_id`
- **THEN** nenhum arquivo é criado ou alterado

### Requirement: Arquivo de status sem conteúdo sensível
O arquivo de status SHALL NOT conter texto de prompts, entradas ou saídas de ferramentas, caminhos de transcrição ou qualquer dado do evento além dos campos do contrato.

#### Scenario: Prompt com conteúdo confidencial
- **WHEN** o hook recebe `UserPromptSubmit` com o texto do prompt no evento
- **THEN** nenhum arquivo da pasta de status contém esse texto

#### Scenario: Evento com caminho de transcrição
- **WHEN** o hook recebe `SessionStart` com o caminho da transcrição e a origem do início no evento
- **THEN** o arquivo de status não contém esses valores

### Requirement: Permissões da pasta de status
A pasta de status SHALL ser, junto com a raiz dos fontes e `C:\openspec\ERP`, a única pasta do Windows em que o container pode gravar, e o painel SHALL continuar tratando todo arquivo dela como não confiável.

#### Scenario: Usuário principal tenta escrever
- **WHEN** um processo do usuário principal grava um arquivo na pasta de status
- **THEN** o painel trata esse arquivo como qualquer outro da pasta: só exibe e compara os valores, sem confiar neles

#### Scenario: Usuário principal lê o status
- **WHEN** um processo do usuário principal lê um arquivo de status gravado pelo container
- **THEN** a leitura é bem-sucedida

#### Scenario: Container tenta gravar fora das montagens
- **WHEN** um processo dentro do container tenta criar um arquivo numa pasta do Windows fora de `/workspace`, `/openspec/ERP` e `/status`
- **THEN** essa pasta não existe dentro do container e nada é gravado no Windows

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
