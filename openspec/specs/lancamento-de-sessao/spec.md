# lancamento-de-sessao Specification

## Purpose

Abre sessões novas e retoma sessões conhecidas do Claude Code e do Codex a partir do painel, em abas do Windows Terminal que rodam no container, usando apenas dados fornecidos pelo usuário principal.

## Requirements

### Requirement: Nova sessão
O painel SHALL oferecer a ação de abrir uma sessão nova no card de cada repositório de uma demanda e na área "Sessões", em que o usuário escolhe o agente e informa um rótulo; em "Sessões", escolhe também, no mesmo diálogo, a pasta do repositório. A ação SHALL abrir, numa aba do painel, um terminal que inicia o agente nesse repositório, dentro do container. Uma sessão nova do Claude SHALL ser registrada nesse repositório dessa demanda, ou da `sem-demanda`.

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

### Requirement: Identificador gerado pelo painel
Para cada sessão nova do Claude, o painel SHALL gerar um GUID novo e iniciar o agente com esse identificador.

#### Scenario: Identificador da sessão
- **WHEN** o usuário abre uma sessão nova do Claude
- **THEN** o arquivo de status que surge para essa sessão tem como nome o GUID que o painel gerou e registrou

### Requirement: Retomada de sessão registrada
O painel SHALL retomar uma sessão registrada abrindo, numa aba do painel, um terminal que retoma, dentro do container, a conversa de mesmo identificador, no repositório em que a sessão foi registrada. Se o terminal dessa sessão já estiver aberto e em execução no painel, SHALL mostrar a aba dele em vez de abrir outro.

#### Scenario: Retomar sessão do Claude
- **WHEN** o usuário aciona "Retomar" numa sessão do Claude registrada
- **THEN** abre uma aba com a conversa anterior, com o histórico, no repositório registrado

#### Scenario: Retomar sessão com o terminal aberto
- **WHEN** o usuário aciona "Retomar" numa sessão registrada cujo terminal está aberto e em execução no painel
- **THEN** a aba desse terminal fica à mostra e nenhum processo é iniciado

### Requirement: Somente dados do painel entram no comando
Os valores de agente, pasta e identificador usados no comando SHALL vir do arquivo de dados do painel ou da escolha do usuário na tela. Nenhum valor lido de um arquivo de status SHALL entrar em argumentos, no título ou na decisão de qual pasta usar.

#### Scenario: Pasta de trabalho divergente no arquivo de status
- **WHEN** uma sessão registrada em `Faturamento` tem, no arquivo de status, um `cwd` que aponta para outra pasta
- **THEN** a retomada usa `Faturamento` como `--repo`

### Requirement: Validação imediatamente antes de lançar
Antes de iniciar o terminal, o painel SHALL validar de novo o agente (`claude` ou `codex`), a pasta (regra do cadastro), o identificador (GUID canônico) e o nome do container (regra das configurações). Se algum valor for inválido, o painel SHALL NOT iniciar nenhum processo e SHALL informar o usuário.

#### Scenario: Valor inválido chega ao lançamento
- **WHEN** a pasta ou o identificador de uma sessão não passa na validação no momento de lançar
- **THEN** nenhum processo é iniciado e o painel mostra uma mensagem de erro

#### Scenario: Nome de container inválido no lançamento
- **WHEN** o nome do container em uso não passa na validação no momento de lançar uma sessão
- **THEN** nenhum processo é iniciado, nem mesmo a verificação do Docker, e o painel mostra uma mensagem de erro

### Requirement: Título da aba e rótulo
O título da aba SHALL ser o nome do agente, seguido de " - " e do rótulo quando houver, sem o trabalho nem o repositório, tanto nos trabalhos quanto em "Sessões". O rótulo SHALL ter no máximo 40 caracteres e SHALL NOT conter `;` nem caracteres de controle; um rótulo fora dessa regra SHALL ser recusado na tela.

#### Scenario: Sessão sem rótulo
- **WHEN** o usuário abre uma sessão do Claude em `Faturamento`, no trabalho "Ajuste NF-e", sem rótulo
- **THEN** a aba tem o título "Claude"

#### Scenario: Sessão com rótulo
- **WHEN** o usuário abre uma sessão do Claude em `Faturamento`, no trabalho "Ajuste NF-e", com o rótulo "implementação"
- **THEN** a aba tem o título "Claude - implementação"

#### Scenario: Sessão da demanda "Sem demanda"
- **WHEN** o usuário retoma uma sessão do Codex registrada em `Faturamento`, em "Sessões", com o rótulo "ajuste"
- **THEN** a aba tem o título "Codex - ajuste"

#### Scenario: Rótulo com ponto e vírgula
- **WHEN** o usuário informa um rótulo contendo `;`
- **THEN** o painel recusa o rótulo e não abre a aba

#### Scenario: Título do trabalho com ponto e vírgula
- **WHEN** o trabalho tem o título "Fase 1; ajustes"
- **THEN** a aba usa "Fase 1, ajustes" no lugar do título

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

### Requirement: Abrir de novo um lançamento pendente
O painel SHALL permitir abrir de novo o agente de um lançamento pendente, pela ação "Abrir" da linha dele, lançando uma sessão nova desse agente no repositório do lançamento, com o rótulo dele e sem registrar outro lançamento. A data do lançamento SHALL passar a ser a dessa abertura. Se o terminal não puder ser iniciado, a data anterior SHALL ser mantida e a falha SHALL ser informada. O comando SHALL ser composto como o de uma sessão nova, só com dados do arquivo de dados.

#### Scenario: Aba fechada sem mensagem
- **WHEN** o usuário abre uma sessão nova do Codex pelo card, fecha a aba sem enviar mensagem e aciona "Abrir" na linha do lançamento
- **THEN** abre uma aba do Codex nesse repositório, com o mesmo título, e o card continua com uma só linha para esse lançamento, com a data dele atualizada

#### Scenario: Primeira mensagem depois de abrir de novo
- **WHEN** o usuário envia a primeira mensagem na aba aberta por "Abrir"
- **THEN** a sessão é registrada no card com o rótulo do lançamento e a linha deixa de aparecer

#### Scenario: Terminal não inicia ao abrir de novo
- **WHEN** o usuário aciona "Abrir" e o terminal não pode ser iniciado
- **THEN** o painel informa a falha e o lançamento permanece no arquivo de dados com a data anterior

#### Scenario: Lançamento que não existe mais
- **WHEN** o usuário aciona "Abrir" num lançamento que outra janela do painel acabou de usar ou cancelar
- **THEN** nenhuma aba é aberta, o arquivo de dados não é alterado e a linha some na atualização seguinte

#### Scenario: Lançamento vencido
- **WHEN** o usuário aciona "Abrir" num lançamento que passou das 24 horas enquanto a tela estava aberta
- **THEN** nenhuma aba é aberta e o arquivo de dados não é alterado

### Requirement: Diálogo de nova sessão
Aberto do card de um repositório, o diálogo de nova sessão SHALL pedir só o agente e o rótulo, sem mostrar o trabalho nem o repositório. Aberto de "Sessões", SHALL pedir também a pasta do repositório, com um campo só de leitura e um botão que abre a escolha de pasta do Windows na raiz dos fontes. A pasta escolhida SHALL aparecer no campo e seguir a mesma regra de "Vincular repositório".

#### Scenario: Abrir o diálogo
- **WHEN** o usuário aciona "Nova sessão" no card `Faturamento` de um trabalho
- **THEN** o diálogo mostra a escolha do agente e o campo de rótulo, e nenhum texto com o trabalho ou o repositório

#### Scenario: Escolher a pasta no diálogo
- **WHEN** o usuário aciona "Nova sessão" em "Sessões", aciona "Escolher..." e escolhe a pasta `Estoque`
- **THEN** o diálogo continua aberto e mostra o caminho de `Estoque` no campo da pasta

#### Scenario: Pasta fora dos locais do container
- **WHEN** o usuário escolhe, no diálogo, uma pasta que o container não enxerga
- **THEN** o motivo aparece abaixo do campo da pasta, o agente e o rótulo continuam como estavam e nenhuma sessão é aberta

#### Scenario: Confirmar sem pasta
- **WHEN** o usuário confirma o diálogo aberto de "Sessões" sem escolher a pasta
- **THEN** o diálogo continua aberto e pede a pasta do repositório

#### Scenario: Cancelar a escolha de pasta
- **WHEN** o usuário cancela a escolha de pasta do Windows
- **THEN** o diálogo continua aberto, com a pasta que já estava no campo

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

### Requirement: Locais disponíveis no container
O container SHALL oferecer dois locais: `C:\Fontes`, visto como `/workspace`, e `C:\openspec\ERP`, visto como `/openspec/ERP`, cada um com todas as pastas filhas. Para uma sessão num repositório fora desses locais, como um cadastrado por uma versão anterior, o painel SHALL NOT registrar nada nem iniciar processo, e SHALL informar quais são os locais.

#### Scenario: Subpasta da raiz dos fontes
- **WHEN** o painel abre uma sessão no repositório `C:\Fontes\Grupo\Faturamento`
- **THEN** o comando leva `--caminho` com o Base64 de `/workspace/Grupo/Faturamento`

#### Scenario: Pasta do OpenSpec
- **WHEN** o painel abre uma sessão no repositório `C:\openspec\ERP`
- **THEN** o comando leva `--caminho` com o Base64 de `/openspec/ERP`

#### Scenario: Pasta fora dos locais
- **WHEN** o usuário abre uma sessão no repositório `D:\Projetos\Faturamento`, cadastrado por uma versão anterior
- **THEN** nada é registrado, nenhum processo é iniciado e o painel informa os locais disponíveis no container, sem sugerir outro ambiente

### Requirement: Ambiente do container indisponível
Antes de abrir ou retomar uma sessão, o painel SHALL verificar se o Docker responde e se o container existe. Se o container existir parado, o painel SHALL iniciá-lo e seguir. Se o Docker não responder, o container não existir ou não puder ser iniciado, o painel SHALL NOT abrir a aba, SHALL desfazer o registro feito para essa abertura e SHALL mostrar uma mensagem que diga o que falhou e o que fazer. A verificação SHALL ter tempo limite e SHALL NOT travar a janela.

#### Scenario: Docker Desktop fechado
- **WHEN** o usuário abre uma sessão nova com o Docker Desktop fechado
- **THEN** nenhuma aba abre, nada fica registrado e o painel orienta a abrir o Docker Desktop

#### Scenario: Container parado
- **WHEN** o container `datapilot-agente` existe e está parado, e o usuário abre uma sessão nova nele
- **THEN** o painel inicia o container e a aba abre

#### Scenario: Container inexistente
- **WHEN** não existe container com o nome configurado
- **THEN** nenhuma aba abre, nada fica registrado e o painel orienta a subir o ambiente com `docker compose up -d`, sem sugerir outro ambiente

### Requirement: Argumentos do comando sem espaço nem aspas
Nenhum argumento do comando do terminal SHALL conter espaço, outro caractere de espaço em branco ou aspas. Se algum contiver no momento de lançar, o painel SHALL NOT iniciar processo, SHALL desfazer o registro feito para essa abertura e SHALL informar o usuário.

#### Scenario: Argumento com espaço no lançamento
- **WHEN** um argumento do comando chega ao lançamento com um espaço
- **THEN** nenhum processo é iniciado, nada fica registrado e o painel mostra uma mensagem de erro
