# Spec Delta

## ADDED Requirements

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
