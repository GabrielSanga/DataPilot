# Spec Delta

## MODIFIED Requirements

### Requirement: Área de terminais no lugar do detalhe
A área à direita da lateral SHALL ter uma faixa de abas. A primeira SHALL ser a aba fixa, com o nome e o ícone da seção à mostra, que mostra a tela dessa seção e não pode ser fechada. Depois dela, SHALL vir uma aba por terminal aberto, na ordem de abertura, com o título da sessão. A lateral SHALL continuar visível com qualquer aba à mostra.

#### Scenario: Sem terminais abertos
- **WHEN** o painel abre e nenhuma sessão foi aberta por ele
- **THEN** a faixa tem só a aba fixa "Sessões", à mostra, com as sessões

#### Scenario: Terminal aberto ao lado do detalhe
- **WHEN** o usuário abre uma sessão do Claude com o rótulo "revisão" no card `Faturamento` de um trabalho
- **THEN** a faixa passa a ter as abas "Trabalhos" e "Claude - revisão", e a lateral continua visível à esquerda

#### Scenario: Nome da aba fixa acompanha a seção
- **WHEN** um terminal está à mostra e o usuário aciona "Workflows" na lateral
- **THEN** a aba fixa passa a se chamar "Workflows" e fica à mostra, e a aba do terminal continua na faixa

### Requirement: Seleção na lista volta para o trabalho
Acionar uma seção na lateral, ou um trabalho na lista de "Trabalhos", SHALL mostrar a aba fixa com a tela correspondente, seja pelo mouse ou pelo teclado, inclusive quando a seção já estava selecionada. Os terminais SHALL continuar abertos.

#### Scenario: Clique num trabalho com um terminal à mostra
- **WHEN** um terminal está à mostra e o usuário aciona "Trabalhos" na lateral e depois o trabalho "Estoque" na lista
- **THEN** a aba fixa fica à mostra com o detalhe de "Estoque", e a aba do terminal continua na faixa

#### Scenario: Clique no trabalho já selecionado
- **WHEN** o detalhe de "Ajuste NF-e" está aberto, um terminal dele está à mostra e o usuário aciona de novo "Trabalhos" na lateral
- **THEN** a aba fixa fica à mostra com a lista de trabalhos

### Requirement: Trocar de aba pelo teclado
Ctrl+Tab SHALL mostrar a aba seguinte da faixa e Ctrl+Shift+Tab a anterior, voltando ao início depois da última, com o foco em qualquer lugar da janela, inclusive num terminal.

#### Scenario: Sair do terminal pelo teclado
- **WHEN** o foco está no terminal da última aba e o usuário pressiona Ctrl+Tab
- **THEN** a aba fixa fica à mostra

### Requirement: Terminais em segundo plano
Um terminal cuja aba não está à mostra SHALL continuar rodando e recebendo a saída do agente, sem reiniciar e sem mudar de tamanho. Ao voltar à aba, a tela SHALL estar atualizada.

#### Scenario: Agente trabalhando com outra aba à mostra
- **WHEN** o agente de uma aba está executando e o usuário fica na aba fixa até ele terminar
- **THEN** ao voltar à aba do terminal, a saída produzida nesse tempo está na tela, e o agente não foi reiniciado
