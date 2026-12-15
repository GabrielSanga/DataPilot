# Spec Delta

## MODIFIED Requirements

### Requirement: Tela agrupada por demanda
A seção "Trabalhos" SHALL mostrar a lista de trabalhos. Acionar um trabalho da lista SHALL mostrar o detalhe dele, com o link "Todos os trabalhos" para voltar à lista, o título e um card por repositório com a change e o progresso dele e as sessões registradas nele. Acionar "Trabalhos" na lateral SHALL mostrar a lista, mesmo com um detalhe à mostra.

#### Scenario: Demanda com dois repositórios e os dois agentes
- **WHEN** o usuário entra no trabalho que tem `Faturamento` com uma sessão do Claude e `Estoque` com uma sessão do Codex
- **THEN** o detalhe mostra dois cards, cada um com a sessão do seu repositório

#### Scenario: Demanda sem repositórios
- **WHEN** o usuário entra num trabalho sem repositórios
- **THEN** o detalhe orienta o usuário a vincular um repositório

#### Scenario: Nenhuma demanda
- **WHEN** o arquivo de dados não tem trabalhos e o usuário aciona "Trabalhos"
- **THEN** a lista orienta o usuário a criar um trabalho ou a usar "Sessões"

#### Scenario: Voltar para a lista
- **WHEN** o detalhe de um trabalho está à mostra e o usuário aciona "Todos os trabalhos"
- **THEN** a lista de trabalhos fica à mostra

#### Scenario: Trabalhos acionado no detalhe
- **WHEN** o detalhe de um trabalho está à mostra e o usuário aciona "Trabalhos" na lateral
- **THEN** a lista de trabalhos fica à mostra

### Requirement: Seleção preservada nas atualizações
O trabalho aberto e a posição da lista SHALL ser mantidos quando a tela é atualizada por abertura ou fechamento de terminal, por releitura periódica ou por alteração de outra demanda. Se o trabalho aberto deixar de estar na lista, por ter sido deletado ou arquivado com os arquivados ocultos, a lista de trabalhos SHALL ficar à mostra.

#### Scenario: Status muda com uma demanda selecionada
- **WHEN** a aba de uma sessão é fechada enquanto o usuário está no detalhe de um trabalho
- **THEN** o mesmo trabalho continua à mostra e a linha da sessão mostra o indicador cinza

#### Scenario: Demanda selecionada muda de posição
- **WHEN** a ordem das demandas muda porque outra demanda ganhou uma sessão mais recente
- **THEN** o trabalho que estava aberto continua à mostra

#### Scenario: Trabalho aberto arquivado
- **WHEN** o usuário arquiva, pelo menu do detalhe, o trabalho aberto, com "Mostrar arquivados" desligado
- **THEN** a lista de trabalhos fica à mostra, sem esse trabalho

### Requirement: Filtro de demandas
Um campo no cabeçalho de "Trabalhos" SHALL filtrar os trabalhos da lista pelo texto digitado, comparando com o título, os nomes dos repositórios e as changes deles, sem diferenciar maiúsculas nem acentos. Ctrl+F, com "Trabalhos" à mostra, SHALL levar o foco ao campo e Esc, no campo, SHALL limpar o filtro.

#### Scenario: Filtro pelo repositório
- **WHEN** o usuário digita "estoque" no filtro
- **THEN** a lista mostra só os trabalhos que têm o repositório `Estoque` ou esse texto no título ou numa change

#### Scenario: Filtro sem acento
- **WHEN** o usuário digita "relatorio" e existe o trabalho "Relatório mensal"
- **THEN** esse trabalho aparece na lista

#### Scenario: Limpar o filtro
- **WHEN** o foco está no filtro e o usuário pressiona Esc
- **THEN** o filtro fica vazio e todos os trabalhos voltam a aparecer

#### Scenario: Demanda selecionada fora do filtro
- **WHEN** o detalhe de um trabalho está à mostra e o filtro da lista tem um texto que não casa com ele
- **THEN** o detalhe continua à mostra

#### Scenario: Filtro mantido ao voltar
- **WHEN** o usuário filtra por "estoque", entra num trabalho e aciona "Todos os trabalhos"
- **THEN** a lista continua filtrada por "estoque"

#### Scenario: Filtro sem resultado
- **WHEN** nenhum trabalho da lista casa com o texto do filtro
- **THEN** a tela mostra "Nenhum trabalho com esse texto!"

#### Scenario: Releitura com filtro
- **WHEN** há texto no filtro, o foco do teclado está num trabalho da lista e a releitura periódica acontece sem mudar o que casa
- **THEN** o foco continua nesse trabalho

### Requirement: Filtro de sessões por rótulo
Um campo no cabeçalho de "Sessões" SHALL mostrar só as sessões e os lançamentos pendentes cujo rótulo contenha o texto digitado, sem diferenciar maiúsculas nem acentos. Sessões sem rótulo SHALL NOT aparecer enquanto houver texto no filtro. Ctrl+F, com "Sessões" à mostra, SHALL levar o foco ao campo e Esc, no campo, SHALL limpar o filtro. A quantidade de "Sessões" na lateral SHALL continuar contando todas as sessões.

#### Scenario: Filtro pelo rótulo
- **WHEN** o usuário digita "implementacao" e há uma sessão com o rótulo "Implementação" e outra com "revisão"
- **THEN** só a sessão "Implementação" aparece

#### Scenario: Sessão sem rótulo
- **WHEN** há texto no filtro e uma sessão do Codex aberta fora do painel, sem rótulo
- **THEN** ela não aparece até o filtro ser limpo

#### Scenario: Nada casa
- **WHEN** nenhuma sessão nem lançamento tem o texto no rótulo
- **THEN** a área indica que não há sessão com esse rótulo, e a quantidade de "Sessões" na lateral não muda

#### Scenario: Limpar o filtro
- **WHEN** o foco está no filtro de rótulo e o usuário pressiona Esc
- **THEN** o filtro fica vazio e todas as sessões voltam a aparecer

#### Scenario: Foco pelo atalho
- **WHEN** "Sessões" está à mostra e o usuário pressiona Ctrl+F com o foco fora de um terminal
- **THEN** o foco vai para o campo "Filtrar por rótulo"

### Requirement: Ação principal e menu de ações
Sessões SHALL mostrar "Retomar" e "Excluir", e SHALL NOT ter menu. Lançamento pendente SHALL mostrar "Abrir" e, no menu, "Cancelar"; repositório, "Nova sessão" e, no menu, "Trocar change" e "Remover repositório"; trabalho, "Vincular repositório" e, no menu, "Editar" e "Arquivar" ou "Desarquivar". O menu do trabalho SHALL estar na linha dele na lista e no cabeçalho do detalhe.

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

#### Scenario: Menu do trabalho na lista
- **WHEN** o usuário aciona "Mais ações" na linha de um trabalho na lista
- **THEN** o menu abre com "Editar" e "Arquivar", sem entrar no trabalho

#### Scenario: Menu do trabalho no detalhe
- **WHEN** o detalhe de um trabalho está à mostra e o usuário aciona "Mais ações" no cabeçalho
- **THEN** o menu abre com "Editar" e "Arquivar"

### Requirement: Entrada "Sessões"
A seção "Sessões" SHALL reunir as sessões registradas na demanda `sem-demanda`, com o repositório de cada uma, os lançamentos pendentes dela e as sessões da pasta de status não registradas em nenhuma demanda nem excluídas. A ação "Nova sessão" do cabeçalho SHALL pedir a pasta do repositório antes do agente.

#### Scenario: Sessão do Codex aberta fora do painel
- **WHEN** existe uma sessão do Codex na pasta de status que o painel não registrou
- **THEN** ela aparece em "Sessões", com "Retomar" e "Excluir"

#### Scenario: Sessão aberta sem trabalho
- **WHEN** o usuário aciona "Nova sessão" em "Sessões", escolhe a pasta `Faturamento` e o Claude
- **THEN** a sessão abre no terminal e aparece em "Sessões", indicando `Faturamento`

#### Scenario: Nenhuma sessão fora de trabalhos
- **WHEN** todas as sessões estão em trabalhos ou foram excluídas
- **THEN** "Sessões" indica zero sessões na lateral e orienta a usar "Nova sessão"

#### Scenario: Muitos trabalhos
- **WHEN** há mais trabalhos do que cabem na lista de "Trabalhos" e o usuário rola a lista até o fim
- **THEN** a entrada "Sessões" continua à vista na lateral

#### Scenario: Voltar para "Sessões" com um terminal à mostra
- **WHEN** "Sessões" está selecionada, um terminal está à mostra e o usuário aciona "Sessões" com o mouse, Enter ou Espaço
- **THEN** a aba fixa "Sessões" fica à mostra com as sessões

### Requirement: Indicador de terminal aberto no trabalho
A linha de um trabalho na lista, e as entradas "Sessões" e "Trabalhos" da lateral, SHALL mostrar o indicador verde quando alguma sessão ou lançamento pendente delas tiver o indicador verde, e nenhum indicador nos demais casos. A entrada "Trabalhos" SHALL considerar todos os trabalhos listados.

#### Scenario: Trabalho com uma sessão aberta
- **WHEN** um trabalho tem três sessões e uma delas tem aba em execução
- **THEN** a linha dele na lista e a entrada "Trabalhos" da lateral mostram o indicador verde

#### Scenario: Todas as abas do trabalho fechadas
- **WHEN** o usuário fecha a última aba em execução de um trabalho, e nenhum outro trabalho tem aba em execução
- **THEN** a linha dele na lista e a entrada "Trabalhos" da lateral deixam de mostrar o indicador

#### Scenario: Sessão fora de trabalhos aberta
- **WHEN** uma sessão de "Sessões" tem aba em execução e nenhum trabalho tem
- **THEN** a entrada "Sessões" da lateral mostra o indicador verde, e "Trabalhos" não

### Requirement: Ordem e resumo das demandas pela sessão mais recente
Cada demanda da lista SHALL mostrar a quantidade de repositórios, a quantidade de sessões e o tempo decorrido desde o início da sessão mais recente, sem tempo quando não houver sessões. A lista SHALL ser ordenada pela data de início da sessão mais recente de cada demanda; demandas sem sessões SHALL vir depois, e as arquivadas por último.

#### Scenario: Demanda com sessão recente
- **WHEN** uma demanda tem uma sessão iniciada hoje e outra demanda tem a sessão mais recente iniciada ontem
- **THEN** a demanda com a sessão de hoje aparece acima da outra

#### Scenario: Demanda sem sessões
- **WHEN** uma demanda tem um repositório e nenhuma sessão
- **THEN** o resumo indica 1 repositório e 0 sessões, e a linha não mostra tempo

#### Scenario: Tempo da sessão mais recente
- **WHEN** a sessão mais recente de um trabalho começou há dois dias
- **THEN** a linha do trabalho mostra "2 d"

## REMOVED Requirements

### Requirement: Nenhuma demanda selecionada
**Reason**: Sempre há uma seção à mostra; a área principal nunca fica sem conteúdo. A orientação para criar um trabalho passa a estar na lista vazia de "Trabalhos".
**Migration**: O painel abre em "Sessões" (ver `navegacao-do-painel`, "Seção inicial"), e a marca "DataPilot" leva a "Sessões" em vez da tela sem seleção.
