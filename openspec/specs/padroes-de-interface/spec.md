# padroes-de-interface Specification
## Purpose

Define as regras comuns a toda a interface do painel, na janela principal e nos diálogos: o que se faz pelo teclado, como o foco aparece, como o painel se comporta com o alto contraste do Windows, como diálogos, confirmações e erros funcionam e como os textos são escritos.

## Requirements

### Requirement: Teclado e foco visível
Toda ação do painel SHALL poder ser acionada pelo teclado, e o controle com foco SHALL ter um indicador visível. O painel SHALL oferecer os atalhos Ctrl+N para nova demanda e Ctrl+F para o filtro de demandas. Com o foco num terminal, as teclas SHALL ir para o agente, inclusive Tab, Esc, Ctrl+N e Ctrl+F; só Ctrl+Tab e Ctrl+Shift+Tab SHALL continuar com o painel.

#### Scenario: Navegação só com o teclado
- **WHEN** o usuário percorre a janela com Tab
- **THEN** cada controle focado mostra o indicador de foco, e os botões são acionados com Enter ou Espaço

#### Scenario: Nova demanda pelo atalho
- **WHEN** o usuário pressiona Ctrl+N com a janela ativa e o foco fora de um terminal
- **THEN** abre o diálogo de nova demanda

#### Scenario: Atalho do painel com o foco no terminal
- **WHEN** o foco está num terminal e o usuário pressiona Ctrl+N
- **THEN** o Ctrl+N vai para o agente e nenhum diálogo abre

#### Scenario: Sair do terminal pelo teclado
- **WHEN** o foco está num terminal e o usuário pressiona Ctrl+Tab
- **THEN** a aba seguinte da faixa fica à mostra, e o painel volta a receber as teclas se ela for a aba "Trabalho"

#### Scenario: F8 sem função
- **WHEN** o foco está fora de um terminal e o usuário pressiona F8
- **THEN** o painel não faz nada

### Requirement: Alto contraste
Com o alto contraste do Windows ligado, o painel SHALL usar as cores do sistema em textos, fundos, bordas e controles, e SHALL mostrar "terminal aberto" em texto na linha de cada sessão ou lançamento com o indicador verde.

#### Scenario: Alto contraste ligado
- **WHEN** o usuário liga o alto contraste do Windows com o painel aberto ou antes de abri-lo
- **THEN** a janela e os diálogos passam a usar as cores do sistema, e cada sessão com a aba em execução passa a mostrar "terminal aberto" em texto

### Requirement: Diálogos de formulário
Nos diálogos do painel, o botão principal SHALL ter o nome da ação, Enter SHALL acionar o botão principal e Esc SHALL cancelar. Um erro de validação SHALL aparecer junto do campo, sem fechar o diálogo e sem apagar o que foi digitado.

#### Scenario: Rótulo inválido
- **WHEN** o usuário digita um rótulo com ";" no diálogo de nova sessão e pressiona Enter
- **THEN** o diálogo continua aberto, com o texto digitado e a explicação do erro abaixo do campo

#### Scenario: Cancelar com Esc
- **WHEN** um diálogo está aberto e o usuário pressiona Esc
- **THEN** o diálogo fecha sem alterar nada

### Requirement: Confirmação de remoção
A confirmação de uma ação que remove, exclui ou descarta algo SHALL dizer o que vai acontecer, SHALL ter o botão de confirmação nomeado pela ação e SHALL ter "Cancelar" como botão padrão, de modo que Enter não confirme.

#### Scenario: Remover registro de sessão
- **WHEN** o usuário aciona "Excluir" numa sessão
- **THEN** a confirmação explica que a conversa não é apagada e que a sessão some do painel, com os botões "Excluir sessão" e "Cancelar"

#### Scenario: Enter na confirmação
- **WHEN** a confirmação de exclusão está aberta e o usuário pressiona Enter
- **THEN** nada é excluído e a confirmação fecha

### Requirement: Erros dentro da janela
Um erro de operação, como o terminal que não abre ou uma gravação que falha, SHALL aparecer numa faixa dentro da janela, com o que aconteceu e o que fazer, e um botão para fechá-la, sem bloquear o uso da janela.

#### Scenario: Terminal não abre
- **WHEN** o usuário aciona "Retomar" e o terminal não pode ser iniciado
- **THEN** uma faixa de erro aparece na janela com a causa e a orientação, e o usuário continua podendo usar a lista e os outros botões

#### Scenario: Fechar a faixa
- **WHEN** o usuário aciona o botão de fechar da faixa de erro
- **THEN** a faixa some

### Requirement: Texto da interface
Os textos do painel SHALL usar português com inicial maiúscula só no começo da frase, plural de acordo com a quantidade e contagens separadas por vírgula. Estados vazios SHALL dizer o que o usuário pode fazer.

#### Scenario: Contagens no plural
- **WHEN** uma demanda tem dois repositórios e uma sessão
- **THEN** o item da lista mostra "2 repositórios, 1 sessão"

#### Scenario: Demanda sem sessões
- **WHEN** uma demanda tem dois repositórios e nenhuma sessão
- **THEN** o item da lista mostra "2 repositórios, nenhuma sessão"

#### Scenario: Repositório sem sessões
- **WHEN** um repositório da demanda selecionada não tem sessões
- **THEN** o painel orienta a usar "Nova sessão" para abrir o Claude ou o Codex nele

### Requirement: Nomes na interface
A interface SHALL chamar de "trabalho" o que as specs, o arquivo de dados e o código chamam de "demanda", e de "Sessões" a entrada que as specs chamam de "Não vinculadas" ou de demanda `sem-demanda`. Nenhum texto da interface SHALL usar "demanda" nem "Não vinculadas".

#### Scenario: Botão de criar
- **WHEN** o usuário olha a lista
- **THEN** o botão de criar se chama "Novo trabalho" e a entrada fixa se chama "Sessões"

#### Scenario: Mensagens e confirmações
- **WHEN** o painel mostra uma confirmação ou um erro sobre uma demanda
- **THEN** o texto usa "trabalho"

### Requirement: Formulários sem ajuda permanente
Os diálogos SHALL NOT mostrar texto de ajuda permanente sob os campos. Uma restrição de um campo SHALL aparecer só como erro junto dele, quando violada. Campos opcionais SHALL ser marcados como "(opcional)".

#### Scenario: Diálogo de novo trabalho
- **WHEN** o usuário abre o diálogo de novo trabalho
- **THEN** o diálogo mostra só o campo de título, sem texto de ajuda

#### Scenario: Restrição violada
- **WHEN** o usuário informa um rótulo com ";" e confirma
- **THEN** o erro aparece junto do campo de rótulo

### Requirement: Tema escuro
Com o alto contraste do Windows desligado, o painel SHALL usar um tema escuro único na janela principal, nos diálogos, nos menus, nas dicas e nas barras de rolagem do painel, inclusive na barra de título. O tema SHALL NOT depender do modo claro ou escuro do Windows.

#### Scenario: Windows em modo claro
- **WHEN** o Windows está em modo claro e o usuário abre o painel
- **THEN** a janela principal aparece escura, inclusive a barra de título

#### Scenario: Diálogo aberto
- **WHEN** o usuário abre o diálogo de novo trabalho
- **THEN** o diálogo aparece com o mesmo tema escuro da janela, inclusive a barra de título

#### Scenario: Lista maior que a área
- **WHEN** um trabalho tem mais repositórios do que cabem na área à mostra
- **THEN** a barra de rolagem aparece com as cores do tema escuro

### Requirement: Contraste mínimo
Com o alto contraste do Windows desligado, todo texto do painel SHALL ter contraste de pelo menos 4,5:1 com o fundo em que aparece. O contorno dos campos, o indicador de foco e o indicador de terminal aberto SHALL ter pelo menos 3:1. Controles desabilitados e o conteúdo do terminal ficam fora desta regra.

#### Scenario: Texto secundário no item selecionado
- **WHEN** um trabalho está selecionado na lista
- **THEN** as contagens dele têm contraste de pelo menos 4,5:1 com o fundo da seleção

#### Scenario: Botão principal
- **WHEN** o usuário olha o botão "Novo trabalho", com ou sem o mouse sobre ele
- **THEN** o texto do botão tem contraste de pelo menos 4,5:1 com o fundo azul

#### Scenario: Campo vazio
- **WHEN** o usuário olha um campo de texto vazio e sem foco
- **THEN** o contorno do campo tem contraste de pelo menos 3:1 com o fundo ao redor

### Requirement: Barra de título do painel
A janela principal SHALL ter uma única barra no topo, com a marca "DataPilot" e os botões de minimizar, maximizar ou restaurar e fechar. A barra SHALL se comportar como a do Windows: arrastar move a janela, o duplo clique maximiza ou restaura, e o menu do sistema abre com Alt+Espaço e com o botão direito. Maximizada, a janela SHALL NOT cobrir a barra de tarefas nem cortar o próprio conteúdo. Os diálogos SHALL manter a barra do Windows.

#### Scenario: Mover e maximizar
- **WHEN** o usuário arrasta a barra e depois dá um duplo clique nela
- **THEN** a janela acompanha o mouse e depois ocupa a área de trabalho do monitor, sem cobrir a barra de tarefas e com os botões e o rodapé inteiros

#### Scenario: Encaixe na borda
- **WHEN** o usuário arrasta a barra até a lateral da tela ou pressiona Win+seta para a esquerda
- **THEN** a janela ocupa metade da tela, como qualquer janela do Windows

#### Scenario: Marca leva ao início
- **WHEN** o usuário clica em "DataPilot" na barra
- **THEN** o painel volta à tela inicial, sem trabalho selecionado, e a janela não se move

#### Scenario: Fechar com terminal em execução
- **WHEN** há um terminal em execução e o usuário clica no botão de fechar da barra
- **THEN** o painel pede a mesma confirmação que pede com Alt+F4

### Requirement: Identificação do agente
Nas linhas de sessão e de lançamento pendente e no diálogo de nova sessão, o Claude e o Codex SHALL ter cada um o seu símbolo e a sua cor, os mesmos em todos esses lugares e sempre junto do nome do agente em texto. Nas abas de terminal, o agente SHALL ser identificado só pelo nome, no título. O símbolo SHALL ser genérico, sem imitar o logotipo oficial, e SHALL NOT ser anunciado pelos leitores de tela. Com o alto contraste do Windows ligado, o símbolo SHALL continuar visível, na cor do sistema.

#### Scenario: Sessões dos dois agentes no mesmo card
- **WHEN** um card tem uma sessão do Claude e outra do Codex
- **THEN** cada linha mostra o nome do agente com o símbolo e a cor dele, e os dois são diferentes entre si

#### Scenario: Aba de terminal
- **WHEN** há uma aba do Claude e outra do Codex
- **THEN** cada aba mostra o indicador à esquerda e o título centralizado, que começa pelo nome do agente, sem o símbolo dele

#### Scenario: Agente escolhido no diálogo
- **WHEN** o usuário escolhe Codex no diálogo de nova sessão
- **THEN** a opção Codex fica marcada por fundo, contorno e um sinal de escolhido, e a do Claude perde essas marcas

#### Scenario: Alto contraste
- **WHEN** o alto contraste do Windows está ligado
- **THEN** os símbolos aparecem na cor de texto do sistema, inclusive na opção escolhida do diálogo, e o nome continua identificando o agente
