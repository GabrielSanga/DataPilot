# Spec Delta

## ADDED Requirements

### Requirement: Indicador na aba do terminal
Cada aba de terminal SHALL ter o mesmo indicador redondo das linhas de sessão: verde enquanto o terminal está em execução e cinza depois de encerrado. Com o indicador verde, o nome acessível dele SHALL trazer "terminal aberto".

#### Scenario: Agente em execução
- **WHEN** o usuário abre uma sessão e o agente está em execução
- **THEN** a aba dela mostra o indicador verde, esteja ou não à mostra

#### Scenario: Agente encerrado
- **WHEN** o processo do terminal termina e a aba continua na faixa
- **THEN** o indicador da aba fica cinza e o título continua marcado como encerrado

### Requirement: Contagem de terminais abertos
A janela SHALL mostrar num rodapé a quantidade de terminais em execução, atualizada quando um terminal abre, termina ou é fechado. Abas encerradas SHALL NOT entrar na conta.

#### Scenario: Dois em execução e um encerrado
- **WHEN** a faixa tem três abas de terminal e o processo de uma delas terminou
- **THEN** o rodapé mostra "2 terminais abertos"

#### Scenario: Nenhum terminal
- **WHEN** nenhum terminal está em execução
- **THEN** o rodapé mostra "Nenhum terminal aberto"

## MODIFIED Requirements

### Requirement: Área de terminais no lugar do detalhe
A área à direita da lista de trabalhos SHALL ter uma faixa de abas. A primeira SHALL ser a aba "Trabalho", que mostra o detalhe do item selecionado e não pode ser fechada. Depois dela, SHALL vir uma aba por terminal aberto, na ordem de abertura, com o título da sessão. A lista de trabalhos SHALL continuar visível com qualquer aba à mostra.

#### Scenario: Sem terminais abertos
- **WHEN** o painel abre e nenhuma sessão foi aberta por ele
- **THEN** a faixa tem só a aba "Trabalho", à mostra, com o detalhe do item selecionado

#### Scenario: Terminal aberto ao lado do detalhe
- **WHEN** o usuário abre uma sessão do Claude com o rótulo "revisão" no card `Faturamento`
- **THEN** a faixa passa a ter as abas "Trabalho" e "Claude - revisão", e a lista de trabalhos continua visível à esquerda

### Requirement: Terminal acompanha o tamanho da área
O terminal SHALL ocupar a área abaixo da faixa de abas, salvo a folga que permite redimensionar a janela pela borda, e SHALL ajustar a quantidade de colunas e linhas quando a janela ou a divisória da lista mudarem de tamanho. A janela SHALL poder ser redimensionada por qualquer borda ou canto com um terminal à mostra.

#### Scenario: Janela maximizada
- **WHEN** um terminal está à mostra e o usuário maximiza a janela
- **THEN** o terminal passa a ter mais colunas e linhas, e o agente redesenha a tela no tamanho novo

#### Scenario: Redimensionar pela borda direita
- **WHEN** um terminal está à mostra e o usuário arrasta a borda direita da janela
- **THEN** a janela muda de largura e o terminal acompanha
