# Spec Delta

## ADDED Requirements

### Requirement: Indicador de terminal aberto
A linha de uma sessão SHALL ter o indicador verde enquanto uma aba de terminal deste painel estiver em execução para ela, e neutro, em cinza, nos demais casos. A linha de um lançamento pendente SHALL seguir a mesma regra para a aba aberta por ele. Com o indicador verde, "terminal aberto" SHALL estar na dica da linha e no nome acessível do indicador.

#### Scenario: Sessão aberta pelo painel
- **WHEN** o usuário aciona "Retomar" numa sessão e a aba dela entra em execução
- **THEN** o indicador da linha fica verde, e a dica e o nome acessível trazem "terminal aberto"

#### Scenario: Aba fechada
- **WHEN** o usuário fecha a aba de uma sessão
- **THEN** o indicador da linha volta a ser cinza

#### Scenario: Processo do terminal terminou
- **WHEN** o agente termina e a aba continua visível, sem processo em execução
- **THEN** o indicador da linha é cinza

#### Scenario: Sessão sem aba neste painel
- **WHEN** uma sessão não tem aba em execução neste painel, mesmo que esteja aberta em outro lugar
- **THEN** o indicador da linha é cinza

#### Scenario: Lançamento do Codex aberto
- **WHEN** o usuário abre uma sessão nova do Codex num card e ainda não enviou mensagem
- **THEN** a linha do lançamento tem o indicador verde

### Requirement: Indicador de terminal aberto no trabalho
O item de um trabalho na lista, e a entrada "Sessões", SHALL mostrar o indicador verde quando alguma sessão ou lançamento pendente dele tiver o indicador verde, e nenhum indicador nos demais casos.

#### Scenario: Trabalho com uma sessão aberta
- **WHEN** um trabalho tem três sessões e uma delas tem aba em execução
- **THEN** o item dele na lista mostra o indicador verde

#### Scenario: Todas as abas do trabalho fechadas
- **WHEN** o usuário fecha a última aba em execução de um trabalho
- **THEN** o item dele na lista deixa de mostrar o indicador

### Requirement: Ordem das sessões
As sessões de um card de repositório e as de "Sessões" SHALL ser ordenadas da que começou mais recentemente para a mais antiga. Abrir ou fechar um terminal SHALL NOT mudar a ordem.

#### Scenario: Duas sessões no mesmo card
- **WHEN** um card tem uma sessão iniciada ontem e outra iniciada hoje
- **THEN** a de hoje aparece acima da de ontem

#### Scenario: Terminal aberto numa sessão antiga
- **WHEN** o usuário retoma a sessão mais antiga de um card
- **THEN** ela continua na mesma posição, com o indicador verde

### Requirement: Ordem e resumo das demandas pela sessão mais recente
Cada demanda da lista SHALL mostrar a quantidade de repositórios e a quantidade de sessões. A lista SHALL ser ordenada pela data de início da sessão mais recente de cada demanda; demandas sem sessões SHALL vir depois, e as arquivadas por último.

#### Scenario: Demanda com sessão recente
- **WHEN** uma demanda tem uma sessão iniciada hoje e outra demanda tem a sessão mais recente iniciada ontem
- **THEN** a demanda com a sessão de hoje aparece acima da outra

#### Scenario: Demanda sem sessões
- **WHEN** uma demanda tem um repositório e nenhuma sessão
- **THEN** o resumo indica 1 repositório e 0 sessões

## MODIFIED Requirements

### Requirement: Lista de sessões
A janela SHALL mostrar cada sessão conhecida com o agente, o nome da pasta (último segmento da pasta de trabalho), o indicador de terminal aberto e o tempo decorrido desde o início da sessão. O início SHALL ser a data de criação do registro no arquivo de dados, para sessões registradas, ou a data de criação do arquivo de status, para as demais. Sessões registradas SHALL aparecer no card do seu repositório, dentro da sua demanda; as demais SHALL aparecer em "Não vinculadas". A pasta de trabalho completa e o identificador da sessão SHALL estar disponíveis para consulta na própria linha.

#### Scenario: Sessão do Claude em andamento
- **WHEN** existe uma sessão do Claude com pasta de trabalho `/workspace/Faturamento`, iniciada há 2 minutos e com a aba em execução no painel
- **THEN** a linha dela mostra agente Claude, pasta `Faturamento`, o indicador verde e a indicação de 2 minutos

#### Scenario: Sessões dos dois agentes
- **WHEN** uma demanda tem sessões do Claude e do Codex registradas
- **THEN** todas aparecem na mesma demanda, cada uma identificada pelo seu agente

#### Scenario: Início com data no futuro
- **WHEN** a data de início de uma sessão é posterior à hora atual da máquina
- **THEN** o tempo decorrido é indicado como "agora"

### Requirement: Sessões antigas ocultas por padrão
Em "Não vinculadas", sessões cuja data de início tenha mais de 3 dias SHALL ficar ocultas, a menos que o usuário ative a opção de mostrar sessões antigas ou que a sessão tenha terminal aberto. Sessões ocultas SHALL NOT entrar na contagem de "Não vinculadas".

#### Scenario: Sessão encerrada há uma semana
- **WHEN** uma sessão não vinculada foi encerrada há 7 dias, não tem terminal aberto e a opção de mostrar antigas está desativada
- **THEN** ela não aparece em "Não vinculadas"

#### Scenario: Usuário pede para ver as antigas
- **WHEN** o usuário ativa a opção de mostrar sessões antigas
- **THEN** as sessões não vinculadas iniciadas há mais de 3 dias passam a aparecer

#### Scenario: Sessão encerrada ontem
- **WHEN** uma sessão não vinculada foi iniciada e encerrada há 1 dia
- **THEN** ela aparece em "Não vinculadas", mesmo com a opção de mostrar antigas desativada

#### Scenario: Sessão antiga retomada
- **WHEN** uma sessão não vinculada começou há 7 dias e está com a aba em execução no painel
- **THEN** ela aparece em "Não vinculadas", com o indicador verde

### Requirement: Sessões registradas sempre visíveis na demanda
Toda sessão registrada SHALL aparecer no card do seu repositório, independentemente da idade e de existir arquivo de status para ela, e SHALL oferecer a ação de retomar.

#### Scenario: Sessão encerrada há uma semana
- **WHEN** uma sessão registrada foi encerrada há 7 dias
- **THEN** ela continua aparecendo no card do repositório, com a ação de retomar

#### Scenario: Sessão sem arquivo de status
- **WHEN** uma sessão está registrada no arquivo de dados e não existe arquivo de status para ela
- **THEN** ela aparece no card do repositório, com o tempo contado do registro, e pode ser retomada

### Requirement: Seleção preservada nas atualizações
A demanda selecionada e a posição da lista SHALL ser mantidas quando a tela é atualizada por abertura ou fechamento de terminal, por releitura periódica ou por alteração de outra demanda.

#### Scenario: Status muda com uma demanda selecionada
- **WHEN** a aba de uma sessão é fechada enquanto o usuário está com uma demanda selecionada
- **THEN** a mesma demanda continua selecionada e a linha da sessão mostra o indicador cinza

#### Scenario: Demanda selecionada muda de posição
- **WHEN** a ordem das demandas muda porque outra demanda ganhou uma sessão mais recente
- **THEN** a demanda que estava selecionada continua selecionada

### Requirement: Lançamento pendente fora das contagens
Os lançamentos pendentes SHALL NOT entrar na quantidade de sessões de uma demanda nem na ordem da lista de demandas.

#### Scenario: Demanda só com lançamento pendente
- **WHEN** uma demanda tem um repositório, nenhuma sessão registrada e um lançamento pendente
- **THEN** o resumo dela indica 1 repositório e 0 sessões

#### Scenario: Ordem das demandas depois de um clique
- **WHEN** o usuário abre uma sessão nova do Codex numa demanda e ainda não enviou mensagem
- **THEN** a posição dessa demanda na lista não muda

### Requirement: Linha da sessão
A linha de uma sessão SHALL mostrar, nesta ordem, o indicador redondo de terminal aberto, o agente, o rótulo, o tempo decorrido e as ações. Sem rótulo, o lugar dele SHALL ficar em branco.

#### Scenario: Sessão sem rótulo
- **WHEN** a lista mostra uma sessão sem rótulo
- **THEN** o lugar do rótulo fica vazio, sem texto como "sem rótulo"

#### Scenario: Sessão com rótulo
- **WHEN** a lista mostra uma sessão com o rótulo "implementação"
- **THEN** a linha mostra o indicador, o agente, "implementação", o tempo e as ações

## REMOVED Requirements

### Requirement: Status exibido com regra de inatividade
**Reason**: O painel deixa de mostrar status; o andamento da sessão se vê no terminal embutido.
**Migration**: Use o indicador de terminal aberto e a própria aba da sessão.

### Requirement: Cores por status
**Reason**: Sem status, as cores por status perdem o sentido.
**Migration**: Substituído por "Indicador de terminal aberto": verde com a aba em execução, cinza sem.

### Requirement: Ordem por urgência
**Reason**: A urgência vinha do status.
**Migration**: Substituído por "Ordem das sessões", da mais recente para a mais antiga.

### Requirement: Resumo e ordem das demandas
**Reason**: O resumo e a ordem usavam o status mais urgente de cada demanda.
**Migration**: Substituído por "Ordem e resumo das demandas pela sessão mais recente".

### Requirement: Resumo no cabeçalho
**Reason**: As contagens eram por status.
**Migration**: Nenhuma. O cabeçalho deixa de mostrar contagens de sessões.

### Requirement: Alerta do que precisa do usuário
**Reason**: "Precisa de atenção" e "aguardando você" vinham dos hooks de status, que saem.
**Migration**: Pedidos de permissão e respostas aparecem no terminal da sessão.

### Requirement: Ir para a próxima sessão que precisa do usuário
**Reason**: Depende do alerta, que sai.
**Migration**: Para ir a uma sessão aberta, use a aba dela, inclusive com Ctrl+Tab.

### Requirement: Destaque das sessões que precisam do usuário
**Reason**: A faixa era por status.
**Migration**: Substituído pelo indicador verde de terminal aberto, na linha e no item do trabalho.
