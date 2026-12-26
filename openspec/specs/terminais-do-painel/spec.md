# terminais-do-painel Specification

## Purpose
Mostra os terminais das sessões dentro da janela principal do painel, em abas ao lado do detalhe do trabalho, e cuida do ciclo de vida de cada terminal enquanto o painel está aberto.

## Requirements

### Requirement: Área de terminais no lugar do detalhe
A área à direita da lista de trabalhos SHALL ter uma faixa de abas. A primeira SHALL ser a aba "Trabalho", que mostra o detalhe do item selecionado e não pode ser fechada. Depois dela, SHALL vir uma aba por terminal aberto, na ordem de abertura, com o título da sessão. A lista de trabalhos SHALL continuar visível com qualquer aba à mostra.

#### Scenario: Sem terminais abertos
- **WHEN** o painel abre e nenhuma sessão foi aberta por ele
- **THEN** a faixa tem só a aba "Trabalho", à mostra, com o detalhe do item selecionado

#### Scenario: Terminal aberto ao lado do detalhe
- **WHEN** o usuário abre uma sessão do Claude com o rótulo "revisão" no card `Faturamento`
- **THEN** a faixa passa a ter as abas "Trabalho" e "Claude - revisão", e a lista de trabalhos continua visível à esquerda

### Requirement: Abrir uma sessão mostra o terminal dela
Ao abrir uma sessão nova, retomar uma sessão ou abrir um lançamento, o painel SHALL criar a aba do terminal, mostrá-la e pôr o foco no terminal, para o usuário digitar sem clicar antes.

#### Scenario: Nova sessão do Claude
- **WHEN** o usuário aciona "Nova sessão" no card `Faturamento`, escolhe o Claude e confirma
- **THEN** a aba do terminal fica à mostra com o Claude Code iniciando, e o que o usuário digita vai para o agente

### Requirement: Seleção na lista volta para o trabalho
Selecionar um item da lista de trabalhos SHALL mostrar a aba "Trabalho" com o detalhe desse item, seja pelo mouse ou pelo teclado, inclusive quando o item já estava selecionado. Os terminais SHALL continuar abertos.

#### Scenario: Clique num trabalho com um terminal à mostra
- **WHEN** um terminal está à mostra e o usuário clica no trabalho "Estoque" na lista
- **THEN** a aba "Trabalho" fica à mostra com o detalhe de "Estoque", e a aba do terminal continua na faixa

#### Scenario: Clique no trabalho já selecionado
- **WHEN** o trabalho "Ajuste NF-e" está selecionado, um terminal dele está à mostra e o usuário clica de novo em "Ajuste NF-e" na lista
- **THEN** a aba "Trabalho" fica à mostra com o detalhe de "Ajuste NF-e"

### Requirement: Trocar de aba pelo teclado
Ctrl+Tab SHALL mostrar a aba seguinte da faixa e Ctrl+Shift+Tab a anterior, voltando ao início depois da última, com o foco em qualquer lugar da janela, inclusive num terminal.

#### Scenario: Sair do terminal pelo teclado
- **WHEN** o foco está no terminal da última aba e o usuário pressiona Ctrl+Tab
- **THEN** a aba "Trabalho" fica à mostra

### Requirement: Terminal acompanha o tamanho da área
O terminal SHALL ocupar a área abaixo da faixa de abas, salvo a folga que permite redimensionar a janela pela borda, e SHALL ajustar a quantidade de colunas e linhas quando a janela ou a divisória da lista mudarem de tamanho. A janela SHALL poder ser redimensionada por qualquer borda ou canto com um terminal à mostra.

#### Scenario: Janela maximizada
- **WHEN** um terminal está à mostra e o usuário maximiza a janela
- **THEN** o terminal passa a ter mais colunas e linhas, e o agente redesenha a tela no tamanho novo

#### Scenario: Redimensionar pela borda direita
- **WHEN** um terminal está à mostra e o usuário arrasta a borda direita da janela
- **THEN** a janela muda de largura e o terminal acompanha

### Requirement: Terminais em segundo plano
Um terminal cuja aba não está à mostra SHALL continuar rodando e recebendo a saída do agente, sem reiniciar e sem mudar de tamanho. Ao voltar à aba, a tela SHALL estar atualizada.

#### Scenario: Agente trabalhando com outra aba à mostra
- **WHEN** o agente de uma aba está executando e o usuário fica na aba "Trabalho" até ele terminar
- **THEN** ao voltar à aba do terminal, a saída produzida nesse tempo está na tela, e o agente não foi reiniciado

### Requirement: Uma aba por sessão
Retomar uma sessão cujo terminal está aberto e em execução no painel SHALL mostrar a aba existente, sem verificar o Docker e sem iniciar outro processo. Se a aba dessa sessão estiver encerrada, o novo terminal SHALL ocupar o lugar dela na faixa.

#### Scenario: Retomar uma sessão já aberta
- **WHEN** a sessão `0b6f1c2e-5d1a-4c8e-9f3a-2b7d4e6a8c10` está aberta numa aba em execução e o usuário aciona "Retomar" na linha dela
- **THEN** a aba dessa sessão fica à mostra, nenhum processo é iniciado e a faixa continua com uma só aba para ela

#### Scenario: Retomar uma sessão com a aba encerrada
- **WHEN** a aba da sessão `0b6f1c2e-5d1a-4c8e-9f3a-2b7d4e6a8c10` está encerrada e o usuário aciona "Retomar" na linha dela
- **THEN** o terminal retomado fica à mostra no lugar da aba encerrada, e a faixa continua com uma só aba para ela

#### Scenario: Duas sessões novas do Codex
- **WHEN** o usuário abre duas sessões novas do Codex no mesmo repositório
- **THEN** a faixa ganha duas abas, uma para cada terminal

### Requirement: Fim do processo do terminal
Quando o processo de um terminal termina, a aba SHALL continuar aberta, com a última saída visível e o título marcado como encerrado, e o terminal SHALL deixar de aceitar entrada. A aba SHALL sair só quando o usuário fechá-la ou quando a sessão dela for retomada.

#### Scenario: Agente encerrado pelo usuário
- **WHEN** o usuário encerra o Claude Code dentro do terminal
- **THEN** a aba continua na faixa, com a última tela do agente e o título marcado como encerrado

#### Scenario: Repositório recusado pelo script
- **WHEN** o `abrir.sh` termina com o aviso de repositório não encontrado
- **THEN** a aba continua aberta, marcada como encerrada, e o aviso do script fica legível no terminal

### Requirement: Fechar uma aba de terminal
Cada aba de terminal SHALL ter um botão de fechar, acessível pelo teclado. Fechar a aba de um terminal em execução SHALL pedir confirmação e, confirmada, SHALL encerrar o processo e o agente dentro do container. Fechar uma aba encerrada SHALL NOT pedir confirmação. Ao fechar a aba à mostra, a aba à esquerda dela SHALL ficar à mostra.

#### Scenario: Fechar um terminal em execução
- **WHEN** o usuário fecha a aba de um terminal em execução
- **THEN** o painel pede confirmação dizendo que o agente dessa aba será encerrado e que a conversa pode ser retomada pelo painel, e só fecha a aba e encerra o processo se o usuário confirmar

#### Scenario: Retomar no Codex uma conversa cuja aba foi fechada
- **WHEN** o usuário fecha a aba de uma sessão do Codex em execução e depois a retoma
- **THEN** a conversa abre pronta para receber mensagens, sem o aviso de que está aberta em outro aplicativo

#### Scenario: Painel encerrado sem fechar as abas
- **WHEN** o painel cai com uma sessão em execução e o usuário a retoma depois
- **THEN** o `abrir.sh` encerra o agente que ficou no container antes de abrir o novo

#### Scenario: Desistir de fechar
- **WHEN** o usuário fecha a aba de um terminal em execução e cancela a confirmação
- **THEN** a aba continua aberta e o agente continua rodando

#### Scenario: Fechar um terminal encerrado
- **WHEN** o usuário fecha uma aba marcada como encerrada
- **THEN** a aba sai da faixa sem pedido de confirmação

### Requirement: Fechar o painel com terminais em execução
Ao fechar a janela principal com algum terminal em execução, o painel SHALL pedir confirmação dizendo quantos terminais serão encerrados. Confirmada, SHALL encerrar todos os processos, com os agentes dentro do container, e fechar. Cancelada, a janela e os terminais SHALL continuar como estavam. Sem terminal em execução, SHALL fechar sem perguntar.

#### Scenario: Dois terminais em execução
- **WHEN** há dois terminais em execução e o usuário fecha a janela principal
- **THEN** o painel pede confirmação citando os 2 terminais, e só fecha e encerra os dois processos se o usuário confirmar

#### Scenario: Só terminais encerrados
- **WHEN** todas as abas de terminal estão encerradas e o usuário fecha a janela principal
- **THEN** a janela fecha sem pedido de confirmação

### Requirement: Copiar e colar no terminal
No terminal, o usuário SHALL poder selecionar texto com o mouse e copiá-lo com Ctrl+C, e SHALL poder colar o texto da área de transferência com Ctrl+V e com o botão direito do mouse. Sem texto selecionado, Ctrl+C SHALL ir para o agente.

#### Scenario: Colar um trecho no agente
- **WHEN** a área de transferência tem um texto de três linhas e o usuário pressiona Ctrl+V no terminal
- **THEN** o texto das três linhas chega ao agente como uma colagem

#### Scenario: Copiar a saída do agente
- **WHEN** o usuário seleciona um trecho da saída com o mouse e pressiona Ctrl+C
- **THEN** o trecho vai para a área de transferência e nada é enviado ao agente

#### Scenario: Interromper o agente
- **WHEN** não há texto selecionado no terminal e o usuário pressiona Ctrl+C
- **THEN** o Ctrl+C é enviado ao agente

### Requirement: Conteúdo do terminal com as cores do agente
O conteúdo do terminal SHALL mostrar as cores e o texto enviados pelo agente, inclusive acentos e símbolos Unicode. O alto contraste do Windows SHALL valer para a faixa de abas e o restante do painel, e SHALL NOT mudar o conteúdo do terminal.

#### Scenario: Texto com acentos e cores
- **WHEN** o agente escreve "acentuação ✓" em verde
- **THEN** o terminal mostra "acentuação ✓" em verde

#### Scenario: Alto contraste ligado
- **WHEN** o alto contraste do Windows está ligado e há um terminal aberto
- **THEN** a faixa de abas usa as cores do sistema, e o conteúdo do terminal mantém as cores enviadas pelo agente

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
