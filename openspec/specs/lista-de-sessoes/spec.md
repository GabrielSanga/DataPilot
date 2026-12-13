# lista-de-sessoes Specification

## Purpose

Mostra numa única janela todas as sessões do Claude Code e do Codex e o estado de cada uma, para que o usuário veja de relance o que precisa dele sem percorrer as abas do terminal.

## Requirements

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

### Requirement: Texto dos arquivos exibido como texto simples
Os valores vindos dos arquivos de status SHALL ser exibidos como texto simples, sem caracteres de controle e limitados a 260 caracteres, com indicação de corte quando excederem.

#### Scenario: Pasta de trabalho muito longa
- **WHEN** o `cwd` de uma sessão tem mais de 260 caracteres
- **THEN** o texto exibido é cortado em 260 caracteres com indicação de corte, e a janela mantém o leiaute

#### Scenario: Pasta de trabalho com quebras de linha
- **WHEN** o `cwd` de uma sessão contém quebras de linha ou outros caracteres de controle
- **THEN** esses caracteres não aparecem no texto exibido

### Requirement: Aviso de pasta de status indisponível
Quando a pasta de status não puder ser lida, a janela SHALL mostrar um aviso que diga qual pasta está indisponível, em vez de uma lista vazia sem explicação.

#### Scenario: Pasta inexistente
- **WHEN** o painel é aberto numa máquina em que a pasta de status não existe
- **THEN** a janela mostra o aviso com o caminho da pasta

#### Scenario: Pasta existente e vazia
- **WHEN** a pasta de status existe e não há sessões
- **THEN** a janela indica que não há sessões, sem o aviso de pasta indisponível

### Requirement: Pasta de status definida na inicialização
O painel SHALL ler `C:\ProgramData\Painel\sessoes` por padrão e SHALL aceitar outra pasta informada pelo usuário na linha de comando ao iniciar. Se a pasta não existir, o painel SHALL criá-la antes de começar a ler; se não conseguir, SHALL mostrar o aviso de pasta indisponível. O painel SHALL NOT criar arquivos dentro dela.

#### Scenario: Início sem parâmetros
- **WHEN** o painel é iniciado sem parâmetros
- **THEN** ele lê `C:\ProgramData\Painel\sessoes`

#### Scenario: Pasta informada na linha de comando
- **WHEN** o painel é iniciado com `--pasta-status` seguido de um caminho
- **THEN** ele lê as sessões dessa pasta

#### Scenario: Pasta que não existe
- **WHEN** o painel é iniciado e a pasta de status não existe
- **THEN** a pasta é criada, vazia, e a janela indica que não há sessões

#### Scenario: Pasta que não pode ser criada
- **WHEN** a pasta de status não existe e o usuário não tem permissão para criá-la
- **THEN** a janela mostra o aviso de pasta indisponível

### Requirement: Ação de retomar na linha
A linha de uma sessão registrada SHALL oferecer "Retomar" com o repositório do registro. A linha de uma sessão de "Sessões" sem registro SHALL oferecer "Retomar" quando o identificador for um GUID canônico, pedindo o repositório antes. Com o arquivo de dados ilegível, nenhuma linha SHALL oferecer "Retomar".

#### Scenario: Sessão aberta pelo painel
- **WHEN** a lista mostra uma sessão do Claude cujo identificador está registrado no arquivo de dados
- **THEN** a linha oferece "Retomar", que abre no repositório do registro

#### Scenario: Sessão do Codex
- **WHEN** a lista mostra em "Sessões" uma sessão do Codex que o painel não registrou
- **THEN** a linha oferece "Retomar", que pede o repositório antes de abrir

#### Scenario: Sessão criada por /clear
- **WHEN** o usuário executa `/clear` numa sessão do Claude aberta pelo painel e surge uma sessão com outro identificador
- **THEN** a sessão nova aparece em "Sessões" com "Retomar", e a original continua com "Retomar" no seu lugar

#### Scenario: Arquivo de dados ilegível
- **WHEN** o arquivo de dados do painel não pode ser lido
- **THEN** nenhuma linha oferece "Retomar"

### Requirement: Repositório cadastrado na linha de sessão registrada
A linha de uma sessão registrada SHALL indicar o repositório em que ela foi registrada e o rótulo, quando houver, vindos do arquivo de dados do painel.

#### Scenario: Sessão registrada com rótulo
- **WHEN** a lista mostra uma sessão registrada em `Faturamento` com o rótulo "implementação"
- **THEN** a linha indica `Faturamento` e "implementação" como dados do painel

#### Scenario: Pasta de trabalho divergente
- **WHEN** uma sessão registrada em `Faturamento` tem, no arquivo de status, um `cwd` que aponta para outra pasta
- **THEN** a linha indica `Faturamento` como o repositório em que "Retomar" vai abrir

### Requirement: Tela agrupada por demanda
A janela SHALL ter duas áreas: a lista, com os trabalhos e a entrada "Sessões", e o item selecionado. O trabalho selecionado SHALL mostrar o título e um card por repositório com a change e o progresso dele e as sessões registradas nele.

#### Scenario: Demanda com dois repositórios e os dois agentes
- **WHEN** o trabalho selecionado tem `Faturamento` com uma sessão do Claude e `Estoque` com uma sessão do Codex
- **THEN** a área do trabalho mostra dois cards, cada um com a sessão do seu repositório

#### Scenario: Demanda sem repositórios
- **WHEN** o trabalho selecionado não tem repositórios
- **THEN** a área do trabalho orienta o usuário a vincular um repositório

#### Scenario: Nenhuma demanda
- **WHEN** o arquivo de dados não tem trabalhos
- **THEN** a janela orienta o usuário a criar um trabalho ou a usar "Sessões"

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

### Requirement: Lançamento pendente no card
O card de um repositório SHALL mostrar, depois das sessões registradas, uma linha para cada lançamento pendente válido desse repositório, do mais recente para o mais antigo, com o agente, o rótulo quando houver, o texto "aguardando a primeira mensagem" e o tempo decorrido desde o lançamento. A linha SHALL oferecer as ações "Abrir" e "Cancelar", e nenhuma outra. Lançamentos vencidos e lançamentos de demanda arquivada SHALL NOT ser mostrados.

#### Scenario: Codex recém-aberto
- **WHEN** o usuário abre uma sessão nova do Codex no card `Faturamento`, com o rótulo `ajuste`, e ainda não enviou mensagem
- **THEN** o card `Faturamento` mostra uma linha do Codex com o rótulo `ajuste` e "aguardando a primeira mensagem", com "Abrir" e "Cancelar" e sem "Retomar"

#### Scenario: Primeira mensagem enviada
- **WHEN** o usuário envia a primeira mensagem e a sessão é vinculada pelo lançamento
- **THEN** a linha do lançamento deixa de aparecer e a sessão aparece no mesmo card, na mesma atualização da tela

#### Scenario: Lançamento vencido
- **WHEN** um lançamento pendente foi registrado há mais de 24 horas
- **THEN** o card não mostra linha para ele

#### Scenario: Demanda arquivada
- **WHEN** o usuário mostra as demandas arquivadas e seleciona uma que tem um lançamento pendente
- **THEN** o card não mostra linha para esse lançamento

#### Scenario: Dois lançamentos no mesmo card
- **WHEN** o usuário abre duas sessões novas do Codex no mesmo card e não envia mensagem em nenhuma
- **THEN** o card mostra duas linhas de lançamento, a mais recente primeiro

#### Scenario: Seleção mantida
- **WHEN** uma linha de lançamento surge, some ou é substituída pela sessão enquanto o usuário está com uma demanda selecionada
- **THEN** a mesma demanda continua selecionada

### Requirement: Lançamento pendente fora das contagens
Os lançamentos pendentes SHALL NOT entrar na quantidade de sessões de uma demanda nem na ordem da lista de demandas.

#### Scenario: Demanda só com lançamento pendente
- **WHEN** uma demanda tem um repositório, nenhuma sessão registrada e um lançamento pendente
- **THEN** o resumo dela indica 1 repositório e 0 sessões

#### Scenario: Ordem das demandas depois de um clique
- **WHEN** o usuário abre uma sessão nova do Codex numa demanda e ainda não enviou mensagem
- **THEN** a posição dessa demanda na lista não muda

### Requirement: Filtro de demandas
Um campo acima da lista SHALL filtrar os trabalhos exibidos pelo texto digitado, comparando com o título, os nomes dos repositórios e as changes deles, sem diferenciar maiúsculas nem acentos. "Sessões" SHALL continuar visível. Ctrl+F SHALL levar o foco ao campo e Esc, no campo, SHALL limpar o filtro. Filtrar SHALL NOT mudar o item selecionado.

#### Scenario: Filtro pelo repositório
- **WHEN** o usuário digita "estoque" no filtro
- **THEN** a lista mostra só os trabalhos que têm o repositório `Estoque` ou esse texto no título ou numa change, e "Sessões"

#### Scenario: Filtro sem acento
- **WHEN** o usuário digita "relatorio" e existe o trabalho "Relatório mensal"
- **THEN** esse trabalho aparece na lista

#### Scenario: Limpar o filtro
- **WHEN** o foco está no filtro e o usuário pressiona Esc
- **THEN** o filtro fica vazio e todos os trabalhos voltam a aparecer

#### Scenario: Demanda selecionada fora do filtro
- **WHEN** o usuário digita um texto que não casa com o trabalho selecionado
- **THEN** a área continua mostrando o trabalho selecionado

### Requirement: Filtro de sessões por rótulo
Um campo no topo de "Sessões" SHALL mostrar só as sessões e os lançamentos pendentes cujo rótulo contenha o texto digitado, sem diferenciar maiúsculas nem acentos. Sessões sem rótulo SHALL NOT aparecer enquanto houver texto no filtro. Esc, no campo, SHALL limpar o filtro. A quantidade de "Sessões" na lista SHALL continuar contando todas as sessões.

#### Scenario: Filtro pelo rótulo
- **WHEN** o usuário digita "implementacao" e há uma sessão com o rótulo "Implementação" e outra com "revisão"
- **THEN** só a sessão "Implementação" aparece

#### Scenario: Sessão sem rótulo
- **WHEN** há texto no filtro e uma sessão do Codex aberta fora do painel, sem rótulo
- **THEN** ela não aparece até o filtro ser limpo

#### Scenario: Nada casa
- **WHEN** nenhuma sessão nem lançamento tem o texto no rótulo
- **THEN** a área indica que não há sessão com esse rótulo, e a quantidade de "Sessões" na lista não muda

#### Scenario: Limpar o filtro
- **WHEN** o foco está no filtro de rótulo e o usuário pressiona Esc
- **THEN** o filtro fica vazio e todas as sessões voltam a aparecer

### Requirement: Nenhuma demanda selecionada
Com nenhuma demanda selecionada, a área da demanda SHALL mostrar só a orientação para selecionar ou criar uma demanda, sem ações, sem progresso e sem textos de uma demanda.

#### Scenario: Painel recém-aberto
- **WHEN** o painel abre e nenhuma demanda está selecionada
- **THEN** a área da demanda mostra só a orientação, sem botões, barra de progresso ou o texto de demanda sem repositórios

### Requirement: Ação principal e menu de ações
Sessões SHALL mostrar "Retomar" e "Excluir", e SHALL NOT ter menu. Lançamento pendente SHALL mostrar "Abrir" e, no menu, "Cancelar"; repositório, "Nova sessão" e, no menu, "Trocar change" e "Remover repositório"; trabalho, "Vincular repositório" e, no menu, "Editar" e "Arquivar" ou "Desarquivar".

#### Scenario: Linha de sessão registrada
- **WHEN** a lista mostra uma sessão registrada num trabalho
- **THEN** a linha mostra "Retomar" e o botão "Excluir", sem menu de mais ações

#### Scenario: Menu pelo teclado
- **WHEN** o foco está no cabeçalho de um repositório e o usuário pressiona Shift+F10
- **THEN** o menu de mais ações do repositório abre e pode ser percorrido pelas setas

#### Scenario: Sessão não vinculada
- **WHEN** a lista mostra uma sessão em "Sessões"
- **THEN** a linha mostra "Retomar" e "Excluir", sem menu de mais ações

#### Scenario: Retomar indisponível
- **WHEN** uma sessão de "Sessões" tem identificador fora do formato GUID
- **THEN** "Retomar" fica indisponível, o motivo aparece em texto na linha e "Excluir" continua disponível

### Requirement: Entrada "Sessões"
A lateral SHALL ter, acima dos trabalhos e sempre à vista, a entrada "Sessões", com a quantidade de sessões. Ela SHALL reunir as sessões registradas na demanda `sem-demanda`, com o repositório de cada uma, os lançamentos pendentes dela e as sessões da pasta de status não registradas em nenhuma demanda nem excluídas. A área SHALL oferecer "Nova sessão", que pede a pasta do repositório antes do agente.

#### Scenario: Sessão do Codex aberta fora do painel
- **WHEN** existe uma sessão do Codex na pasta de status que o painel não registrou
- **THEN** ela aparece em "Sessões", com "Retomar" e "Excluir"

#### Scenario: Sessão aberta sem trabalho
- **WHEN** o usuário aciona "Nova sessão" em "Sessões", escolhe a pasta `Faturamento` e o Claude
- **THEN** a sessão abre no terminal e aparece em "Sessões", indicando `Faturamento`

#### Scenario: Nenhuma sessão fora de trabalhos
- **WHEN** todas as sessões estão em trabalhos ou foram excluídas
- **THEN** "Sessões" indica zero sessões e orienta a usar "Nova sessão"

#### Scenario: Muitos trabalhos
- **WHEN** há mais trabalhos do que cabem na lateral e o usuário rola a lista até o fim
- **THEN** "Sessões" continua à vista, acima dos trabalhos

#### Scenario: Voltar para "Sessões" com um terminal à mostra
- **WHEN** "Sessões" está selecionada, um terminal está à mostra e o usuário aciona "Sessões" com o mouse, Enter ou Espaço
- **THEN** a aba "Trabalho" fica à mostra com as sessões

### Requirement: Linha da sessão
A linha de uma sessão SHALL mostrar, nesta ordem, o indicador redondo de terminal aberto, o agente, o rótulo, o tempo decorrido e as ações. Sem rótulo, o lugar dele SHALL ficar em branco.

#### Scenario: Sessão sem rótulo
- **WHEN** a lista mostra uma sessão sem rótulo
- **THEN** o lugar do rótulo fica vazio, sem texto como "sem rótulo"

#### Scenario: Sessão com rótulo
- **WHEN** a lista mostra uma sessão com o rótulo "implementação"
- **THEN** a linha mostra o indicador, o agente, "implementação", o tempo e as ações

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

### Requirement: Disposição dos cards de repositório
Os cards de repositório de um trabalho SHALL ocupar a largura da área em uma coluna e SHALL passar a duas colunas quando a área for larga o bastante para a linha da sessão caber inteira em cada uma. A ordem dos cards SHALL ser a mesma nos dois casos, da esquerda para a direita e de cima para baixo. A área SHALL NOT ter rolagem horizontal, e as ações das linhas SHALL continuar visíveis em qualquer largura permitida da janela.

#### Scenario: Janela no tamanho padrão
- **WHEN** o painel abre no tamanho padrão e o trabalho selecionado tem dois repositórios
- **THEN** os cards ficam um abaixo do outro, na largura da área

#### Scenario: Janela larga
- **WHEN** o usuário maximiza a janela num monitor de 1920 de largura, a 100%
- **THEN** os dois cards ficam lado a lado, com o primeiro repositório à esquerda

#### Scenario: Janela volta a ficar estreita
- **WHEN** a janela com duas colunas é reduzida ao tamanho padrão
- **THEN** os cards voltam a uma coluna, sem corte e sem rolagem horizontal

#### Scenario: Rótulo longo
- **WHEN** uma sessão tem um rótulo que não cabe na linha
- **THEN** o rótulo termina em reticências, e o tempo e as ações continuam visíveis
