# vinculo-de-sessao Specification
## Purpose

Registra no arquivo de dados uma sessão que o painel não abriu com identificador próprio, como a do Codex aberta pelo card ou a retomada a partir de "Sessões", para que ela apareça no lugar certo e possa ser retomada, deixando passar do arquivo de status para os dados do painel apenas o mínimo necessário e sempre por uma ação do usuário.

## Requirements

### Requirement: Somente identificador e agente cruzam
No vínculo por lançamento e no registro ao retomar uma sessão sem registro, os únicos valores do arquivo de status gravados no arquivo de dados SHALL ser o identificador da sessão e o agente. A demanda, o repositório e o rótulo SHALL vir da escolha do usuário, feita ao abrir a sessão pelo card ou ao escolher o repositório em "Retomar". A pasta de trabalho, o lançamento, o status, o evento e as datas do arquivo de status SHALL NOT ser gravados.

#### Scenario: Pasta de trabalho diferente do repositório escolhido
- **WHEN** o usuário retoma uma sessão sem registro escolhendo o repositório `Faturamento` e o arquivo de status dela traz outra pasta de trabalho
- **THEN** a sessão é gravada em `Faturamento`, e a pasta de trabalho do arquivo de status não consta no arquivo de dados

#### Scenario: Conteúdo gravado
- **WHEN** uma sessão sem registro é registrada ao ser retomada
- **THEN** o registro dela no arquivo de dados tem o agente, o identificador e as datas, e nenhum outro valor vindo do arquivo de status

#### Scenario: Conteúdo gravado no vínculo por lançamento
- **WHEN** uma sessão é vinculada por um lançamento pendente
- **THEN** o registro dela tem o agente, o identificador, o rótulo do lançamento e datas geradas pelo painel, e não tem a pasta de trabalho nem a data de criação do arquivo de status

### Requirement: Somente GUID canônico pode ser vinculado
O painel SHALL registrar apenas sessões cujo identificador seja um GUID canônico (8-4-4-4-12 dígitos hexadecimais). Para as demais, "Retomar" SHALL ficar indisponível, com a indicação do motivo.

#### Scenario: Identificador fora do formato
- **WHEN** uma sessão de "Não vinculadas" tem um identificador que não é um GUID canônico
- **THEN** "Retomar" não está disponível para ela e o painel indica que o identificador não pode ser usado para retomar

### Requirement: Vínculo apenas por ação explícita
O painel SHALL NOT vincular nenhuma sessão que não tenha sido retomada pelo usuário nem corresponda a um lançamento pendente, registrado quando o usuário abriu uma sessão nova pelo painel.

#### Scenario: Codex aberto pelo painel
- **WHEN** o usuário abre uma sessão nova do Codex pelo card de um repositório e o arquivo de status dela surge depois disso
- **THEN** a sessão é registrada nesse repositório dessa demanda, sem outra ação do usuário

#### Scenario: Sessão não vinculada na pasta de um repositório da demanda
- **WHEN** existe uma sessão não vinculada cuja pasta de trabalho tem o mesmo nome de um repositório de uma demanda, e não há lançamento pendente nesse repositório
- **THEN** ela aparece somente em "Não vinculadas", e o card do repositório mostra apenas sessões registradas

### Requirement: Rastro do vínculo
Uma sessão vinculada por lançamento ou registrada ao ser retomada sem registro SHALL ser gravada com o campo `vinculadaEm`, com a data e hora do vínculo. Sessões registradas pelo painel no momento da abertura SHALL NOT ter esse campo.

#### Scenario: Sessão retomada sem registro
- **WHEN** o usuário retoma uma sessão de "Sessões" que não tinha registro
- **THEN** o registro dela no arquivo de dados tem `vinculadaEm`

#### Scenario: Sessão aberta pelo painel
- **WHEN** o usuário abre uma sessão nova do Claude pelo painel
- **THEN** o registro dela no arquivo de dados não tem `vinculadaEm`

#### Scenario: Sessão do Codex vinculada por lançamento
- **WHEN** o painel vincula uma sessão do Codex por um lançamento pendente
- **THEN** o registro dela no arquivo de dados tem `vinculadaEm`

### Requirement: Sessão já registrada não é vinculada de novo
O painel SHALL recusar registrar, ao retomar, uma sessão cujo identificador já conste no arquivo de dados.

#### Scenario: Registro repetido
- **WHEN** o usuário retoma como sem registro uma sessão que outra janela do painel acabou de registrar
- **THEN** o registro é recusado com uma mensagem e o arquivo de dados não é alterado

### Requirement: Vínculo automático por lançamento pendente
O painel SHALL registrar, sem outra ação do usuário, uma sessão não registrada que corresponda a um lançamento pendente, na demanda e no repositório desse lançamento e com o rótulo dele. Há correspondência quando o arquivo de status traz em `lancamento` o identificador do lançamento, o agente é o dele e o identificador da sessão é um GUID canônico. A pasta de trabalho e as datas SHALL NOT participar da escolha. Cada lançamento SHALL vincular uma única sessão; se mais de uma trouxer o mesmo lançamento, vale a mais antiga, pela data de criação do arquivo de status. A aba aberta pelo lançamento, se ainda estiver em execução, SHALL passar a ser a aba da sessão vinculada.

#### Scenario: Codex aberto pelo card
- **WHEN** o usuário abre uma sessão nova do Codex no card `Faturamento` de `CHG-142`, com o rótulo `ajuste`, e envia a primeira mensagem
- **THEN** a sessão passa a aparecer no card `Faturamento` de `CHG-142`, com o rótulo `ajuste`, o indicador verde e "Retomar", sem passar por "Não vinculadas"

#### Scenario: Retomar a sessão com a aba do lançamento aberta
- **WHEN** a sessão de um lançamento foi vinculada com a aba ainda em execução e o usuário aciona "Retomar" nela
- **THEN** o painel mostra essa mesma aba, sem abrir outra

#### Scenario: Antes da primeira mensagem
- **WHEN** o usuário abre uma sessão nova do Codex pelo card e ainda não enviou nenhuma mensagem
- **THEN** nenhuma sessão nova aparece no card e o lançamento continua pendente

#### Scenario: Codex aberto à mão na mesma pasta
- **WHEN** há um lançamento pendente em `Faturamento` e surge nessa pasta uma sessão do Codex que não foi aberta pelo painel
- **THEN** a sessão aparece em "Não vinculadas" e o lançamento continua pendente

#### Scenario: Agente diferente do lançamento
- **WHEN** surge uma sessão do Claude não registrada na pasta `Faturamento` e o único lançamento pendente nesse repositório é do Codex
- **THEN** a sessão não é registrada e aparece em "Não vinculadas"

#### Scenario: Segunda sessão no mesmo terminal
- **WHEN** a sessão de um lançamento já foi vinculada e surge outra sessão do Codex no mesmo terminal, sem novo lançamento
- **THEN** a segunda sessão aparece em "Não vinculadas"

### Requirement: Limites do vínculo automático
O painel SHALL NOT vincular automaticamente por um lançamento registrado há mais de 24 horas, nem quando a demanda do lançamento estiver arquivada. Nesses casos a sessão SHALL permanecer em "Não vinculadas".

#### Scenario: Lançamento vencido
- **WHEN** surge uma sessão que corresponderia a um lançamento registrado há 25 horas
- **THEN** a sessão não é registrada e aparece em "Não vinculadas"

#### Scenario: Demanda arquivada
- **WHEN** surge uma sessão que corresponderia a um lançamento cuja demanda foi arquivada
- **THEN** a sessão não é registrada e aparece em "Não vinculadas"

#### Scenario: Repositório removido
- **WHEN** o repositório do lançamento foi removido da demanda antes de a sessão surgir
- **THEN** o lançamento não existe mais, a sessão não é registrada e aparece em "Não vinculadas"

### Requirement: Vários lançamentos pendentes
Com vários lançamentos pendentes, inclusive no mesmo repositório, cada sessão SHALL ser vinculada ao lançamento da aba em que foi aberta, em qualquer ordem de envio das primeiras mensagens.

#### Scenario: Mesmo repositório em dois trabalhos
- **WHEN** o usuário abre o Codex em `Faturamento` de `CHG-100`, depois em `Faturamento` de `CHG-142`, e envia a primeira mensagem na aba de `CHG-100`
- **THEN** a sessão é registrada em `CHG-100`, e o lançamento de `CHG-142` continua pendente

#### Scenario: Lançamento abandonado em outra demanda
- **WHEN** há um lançamento pendente das 10:00 em `Faturamento` de `CHG-100`, sem sessão, e o usuário abre às 10:30 uma sessão do Codex em `Faturamento` de `CHG-142` e envia uma mensagem
- **THEN** a sessão é registrada em `CHG-142`, e o lançamento de `CHG-100` continua pendente

#### Scenario: Dois lançamentos no mesmo card
- **WHEN** o usuário abre duas sessões novas do Codex no mesmo card e envia uma mensagem em cada uma
- **THEN** as duas sessões ficam registradas nesse card, uma por lançamento

### Requirement: Registro removido não é refeito
Uma sessão excluída pelo usuário SHALL NOT ser vinculada automaticamente por nenhum lançamento nem voltar a aparecer no painel.

#### Scenario: Usuário remove uma sessão vinculada por lançamento
- **WHEN** o usuário exclui uma sessão que havia sido vinculada automaticamente e o arquivo de status dela continua existindo
- **THEN** a sessão não aparece em nenhum trabalho nem em "Sessões", e não é vinculada de novo

### Requirement: Cancelar lançamento pendente
O painel SHALL permitir cancelar um lançamento pendente pela linha dele no card, removendo-o do arquivo de dados sem pedir confirmação e sem fechar a aba aberta. Uma sessão que surja depois do cancelamento SHALL NOT ser vinculada por esse lançamento. Cancelar um lançamento que não existe mais SHALL NOT alterar o arquivo de dados.

#### Scenario: Aba fechada sem mensagem
- **WHEN** o usuário abre uma sessão nova do Codex, fecha a aba sem enviar mensagem e aciona "Cancelar" na linha do lançamento
- **THEN** a linha deixa de aparecer e o lançamento não consta mais no arquivo de dados

#### Scenario: Cancelar com a aba aberta
- **WHEN** o usuário cancela o lançamento e depois envia a primeira mensagem na aba que continuou aberta
- **THEN** a sessão aparece em "Não vinculadas"

#### Scenario: Outro lançamento no mesmo card
- **WHEN** o card tem dois lançamentos pendentes e o usuário cancela um deles
- **THEN** o outro continua pendente e aparecendo no card

#### Scenario: Lançamento já usado por outra janela
- **WHEN** o usuário aciona "Cancelar" num lançamento que outra janela do painel acabou de usar para vincular uma sessão
- **THEN** o arquivo de dados não é alterado, a sessão vinculada permanece e a linha some na atualização seguinte

### Requirement: Retomar sessão não registrada
"Retomar" numa sessão de "Sessões" sem registro SHALL pedir o repositório entre as pastas diretas da raiz dos fontes, pré-selecionando a que tem o nome do último segmento da pasta de trabalho, e então SHALL registrar a sessão na demanda `sem-demanda`, nesse repositório, com `vinculadaEm`, e retomá-la. Só identificadores GUID canônicos SHALL ser aceitos.

#### Scenario: Retomar uma sessão do Codex aberta à mão
- **WHEN** o usuário aciona "Retomar" numa sessão do Codex sem registro, cuja pasta de trabalho termina em `Faturamento`, e confirma o repositório pré-selecionado
- **THEN** a sessão fica registrada em `Faturamento` em "Sessões" e abre uma aba com a conversa dela

#### Scenario: Repositório escolhido diferente
- **WHEN** o usuário escolhe `Estoque` para uma sessão cuja pasta de trabalho termina em `Faturamento`
- **THEN** o painel avisa que a retomada pode não encontrar a conversa e só registra e retoma se o usuário confirmar

#### Scenario: Escolha cancelada
- **WHEN** o usuário cancela a escolha do repositório
- **THEN** nada é registrado e nenhuma aba é aberta
