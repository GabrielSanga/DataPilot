# Spec Delta

## MODIFIED Requirements

### Requirement: Vincular sessão não vinculada
O painel SHALL permitir vincular uma sessão de "Sessões" a uma demanda não arquivada, em um repositório dessa demanda ou em um repositório novo escolhido pelo usuário, com um rótulo opcional. Uma sessão já registrada em `sem-demanda` SHALL ser movida para a demanda escolhida. Depois de vinculada, a sessão SHALL constar no arquivo de dados, aparecer no card do repositório com o indicador de terminal aberto e poder ser retomada.

#### Scenario: Sessão do Codex
- **WHEN** o usuário vincula uma sessão do Codex de "Sessões" ao repositório `Faturamento` de um trabalho
- **THEN** a sessão passa a aparecer no card `Faturamento` desse trabalho e oferece "Retomar"

#### Scenario: Sessão com terminal aberto
- **WHEN** o usuário vincula uma sessão de "Sessões" cuja aba está em execução no painel
- **THEN** a sessão aparece no card do repositório escolhido com o indicador verde

#### Scenario: Sessão criada por /clear
- **WHEN** o usuário vincula a sessão que surgiu depois de um `/clear` numa sessão do Claude
- **THEN** a sessão nova passa a aparecer no trabalho escolhido e pode ser retomada

#### Scenario: Retomar sessão vinculada
- **WHEN** o usuário aciona "Retomar" numa sessão do Codex vinculada
- **THEN** abre uma aba com a conversa anterior do Codex, no repositório escolhido no vínculo

#### Scenario: Nenhuma demanda disponível
- **WHEN** o usuário aciona "Vincular a um trabalho" e não existe trabalho não arquivado
- **THEN** o painel orienta a criar um trabalho e não grava nada

### Requirement: Vínculo automático por lançamento pendente
O painel SHALL registrar, sem outra ação do usuário, uma sessão não registrada que corresponda a um lançamento pendente, na demanda e no repositório desse lançamento e com o rótulo dele. Há correspondência quando o agente é o do lançamento, o identificador é um GUID canônico, o último segmento da pasta de trabalho é o nome do repositório e o arquivo de status foi criado depois do lançamento. Cada lançamento SHALL vincular uma única sessão. A aba aberta pelo lançamento, se ainda estiver em execução, SHALL passar a ser a aba da sessão vinculada.

#### Scenario: Codex aberto pelo card
- **WHEN** o usuário abre uma sessão nova do Codex no card `Faturamento` de `CHG-142`, com o rótulo `ajuste`, e envia a primeira mensagem
- **THEN** a sessão passa a aparecer no card `Faturamento` de `CHG-142`, com o rótulo `ajuste`, o indicador verde e "Retomar", sem passar por "Não vinculadas"

#### Scenario: Retomar a sessão com a aba do lançamento aberta
- **WHEN** a sessão de um lançamento foi vinculada com a aba ainda em execução e o usuário aciona "Retomar" nela
- **THEN** o painel mostra essa mesma aba, sem abrir outra

#### Scenario: Antes da primeira mensagem
- **WHEN** o usuário abre uma sessão nova do Codex pelo card e ainda não enviou nenhuma mensagem
- **THEN** nenhuma sessão nova aparece no card e o lançamento continua pendente

#### Scenario: Sessão que já existia antes do clique
- **WHEN** existe uma sessão do Codex não vinculada na pasta `Faturamento`, criada antes do lançamento, e ela recebe uma mensagem depois dele
- **THEN** a sessão permanece em "Não vinculadas" e o lançamento continua pendente

#### Scenario: Agente diferente do lançamento
- **WHEN** surge uma sessão do Claude não registrada na pasta `Faturamento` e o único lançamento pendente nesse repositório é do Codex
- **THEN** a sessão não é registrada e aparece em "Não vinculadas"

#### Scenario: Pasta diferente do repositório
- **WHEN** surge uma sessão do Codex cuja pasta de trabalho termina em `Estoque` e só há lançamento pendente no repositório `Faturamento`
- **THEN** a sessão não é registrada e aparece em "Não vinculadas"

#### Scenario: Segunda sessão no mesmo terminal
- **WHEN** a sessão de um lançamento já foi vinculada e surge outra sessão do Codex na mesma pasta, sem novo lançamento
- **THEN** a segunda sessão aparece em "Não vinculadas"
