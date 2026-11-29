# Spec Delta

## MODIFIED Requirements

### Requirement: Nova sessão
O painel SHALL oferecer a ação de abrir uma sessão nova no card de cada repositório de uma demanda e na área "Sessões", em que o usuário escolhe o agente e, opcionalmente, um rótulo; em "Sessões", escolhe antes a pasta do repositório. A ação SHALL abrir, numa aba do painel, um terminal que inicia o agente nesse repositório, dentro do container. Uma sessão nova do Claude SHALL ser registrada nesse repositório dessa demanda, ou da `sem-demanda`.

#### Scenario: Nova sessão do Claude
- **WHEN** o usuário aciona "Nova sessão" no card `Faturamento` de um trabalho, escolhe o agente Claude e confirma
- **THEN** abre uma aba do painel com o Claude Code iniciado dentro do container, em `/workspace/Faturamento`, e a sessão fica registrada em `Faturamento` dentro desse trabalho

#### Scenario: Nova sessão do Codex
- **WHEN** o usuário aciona "Nova sessão" no card `Faturamento`, escolhe o agente Codex e confirma
- **THEN** abre uma aba do painel com o Codex iniciado dentro do container, em `/workspace/Faturamento`

#### Scenario: Nenhum repositório cadastrado
- **WHEN** o trabalho selecionado não tem repositórios vinculados
- **THEN** nenhuma ação de "Nova sessão" é oferecida no trabalho e o painel orienta a vincular um repositório

#### Scenario: Demanda arquivada
- **WHEN** o usuário visualiza um trabalho arquivado
- **THEN** os cards dele não oferecem "Nova sessão"

#### Scenario: Nova sessão em "Sessões"
- **WHEN** o usuário aciona "Nova sessão" em "Sessões", escolhe a pasta `Estoque` e o Claude
- **THEN** o repositório `Estoque` é vinculado à `sem-demanda`, se ainda não estiver, e a sessão abre e fica registrada nele

### Requirement: Retomada de sessão registrada
O painel SHALL retomar uma sessão registrada abrindo, numa aba do painel, um terminal que retoma, dentro do container, a conversa de mesmo identificador, no repositório em que a sessão foi registrada. Se o terminal dessa sessão já estiver aberto e em execução no painel, SHALL mostrar a aba dele em vez de abrir outro.

#### Scenario: Retomar sessão do Claude
- **WHEN** o usuário aciona "Retomar" numa sessão do Claude registrada
- **THEN** abre uma aba com a conversa anterior, com o histórico, no repositório registrado

#### Scenario: Retomar sessão com o terminal aberto
- **WHEN** o usuário aciona "Retomar" numa sessão registrada cujo terminal está aberto e em execução no painel
- **THEN** a aba desse terminal fica à mostra e nenhum processo é iniciado

### Requirement: Falha ao iniciar o terminal
Se o terminal do painel não puder ser criado, o painel SHALL mostrar uma mensagem que diga o que falhou e SHALL continuar funcionando. Se a aba for criada e o processo não iniciar, a aba SHALL dizer que o terminal não iniciou e o que fazer.

#### Scenario: Terminal não pode ser criado
- **WHEN** o usuário aciona "Nova sessão" e o terminal do painel não pode ser criado
- **THEN** o painel mostra a mensagem de erro na faixa da janela, não fecha, e a lista de sessões continua atualizando

#### Scenario: Processo que não inicia
- **WHEN** a aba do terminal é criada e o processo do `docker` não inicia
- **THEN** a aba mostra que o terminal não iniciou e orienta a conferir o Docker Desktop, e o restante do painel continua funcionando

#### Scenario: Windows Terminal ausente
- **WHEN** o usuário aciona "Nova sessão" numa máquina sem o Windows Terminal
- **THEN** o terminal abre normalmente numa aba do painel, e nenhum `wt.exe` é iniciado

### Requirement: Composição do comando no container
O painel SHALL iniciar, num terminal do painel, o `docker` com os argumentos, nesta ordem e cada um separado: `exec`, `--interactive`, `--tty`, o nome do container, `/opt/painel/abrir.sh`, `--agente`, o agente, `--repo` e a pasta (ou, para um repositório cadastrado por caminho completo, `--caminho` e o caminho no container em Base64), `--sessao` e o identificador quando houver, `--modo` e o modo. Nenhum shell SHALL intermediar a chamada.

#### Scenario: Nova sessão do Claude no container
- **WHEN** o painel abre a sessão nova `0b6f1c2e-5d1a-4c8e-9f3a-2b7d4e6a8c10` do Claude em `Faturamento`, com o container `datapilot-agente`
- **THEN** o comando é `docker` seguido de `exec`, `--interactive`, `--tty`, `datapilot-agente`, `/opt/painel/abrir.sh`, `--agente`, `claude`, `--repo`, `Faturamento`, `--sessao`, `0b6f1c2e-5d1a-4c8e-9f3a-2b7d4e6a8c10`, `--modo`, `novo`

#### Scenario: Nova sessão do Codex no container
- **WHEN** o painel abre uma sessão nova do Codex em `Faturamento` no container
- **THEN** os argumentos terminam em `--agente`, `codex`, `--repo`, `Faturamento`, `--modo`, `novo`, sem `--sessao`

#### Scenario: Retomada do Claude no container
- **WHEN** o painel retoma a sessão `0b6f1c2e-5d1a-4c8e-9f3a-2b7d4e6a8c10` do Claude em `Faturamento`
- **THEN** os argumentos terminam em `--agente`, `claude`, `--repo`, `Faturamento`, `--sessao`, `0b6f1c2e-5d1a-4c8e-9f3a-2b7d4e6a8c10`, `--modo`, `retomar`

#### Scenario: Abas reunidas
- **WHEN** o painel abre duas sessões
- **THEN** os dois terminais ficam em abas da faixa da janela principal do painel, e nenhuma janela do Windows Terminal é aberta

## ADDED Requirements

### Requirement: Argumentos do comando sem espaço nem aspas
Nenhum argumento do comando do terminal SHALL conter espaço, outro caractere de espaço em branco ou aspas. Se algum contiver no momento de lançar, o painel SHALL NOT iniciar processo, SHALL desfazer o registro feito para essa abertura e SHALL informar o usuário.

#### Scenario: Argumento com espaço no lançamento
- **WHEN** um argumento do comando chega ao lançamento com um espaço
- **THEN** nenhum processo é iniciado, nada fica registrado e o painel mostra uma mensagem de erro

## REMOVED Requirements

### Requirement: Aviso de sessão possivelmente aberta
**Reason**: Com o terminal dentro do painel, o painel sabe quais sessões estão abertas nele e mostra a aba existente em vez de abrir outra (requisito "Uma aba por sessão", em `terminais-do-painel`). O código já não pedia essa confirmação desde a remoção da validação de reabrir sessão já aberta.
**Migration**: Nenhuma ação do usuário. "Retomar" numa sessão aberta no painel mostra a aba dela. Uma sessão aberta fora do painel, como num `docker exec` manual, é retomada sem confirmação, como o código já faz hoje.
