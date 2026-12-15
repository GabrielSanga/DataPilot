# Spec Delta

## MODIFIED Requirements

### Requirement: Teclado e foco visível
Toda ação do painel SHALL poder ser acionada pelo teclado, e o controle com foco SHALL ter um indicador visível. O painel SHALL oferecer os atalhos Ctrl+N para nova sessão fora de trabalhos e Ctrl+F para o filtro da seção à mostra. Com o foco num terminal, as teclas SHALL ir para o agente, inclusive Tab, Esc, Ctrl+N e Ctrl+F; só Ctrl+Tab e Ctrl+Shift+Tab SHALL continuar com o painel.

#### Scenario: Navegação só com o teclado
- **WHEN** o usuário percorre a janela com Tab
- **THEN** cada controle focado mostra o indicador de foco, e os botões são acionados com Enter ou Espaço

#### Scenario: Nova demanda pelo atalho
- **WHEN** o usuário pressiona Ctrl+N com a janela ativa e o foco fora de um terminal
- **THEN** o painel pede a pasta do repositório de uma nova sessão fora de trabalhos, qualquer que seja a seção à mostra, e o diálogo de novo trabalho não abre

#### Scenario: Filtro pelo atalho no detalhe
- **WHEN** o detalhe de um trabalho está à mostra e o usuário pressiona Ctrl+F com o foco fora de um terminal
- **THEN** o painel não faz nada

#### Scenario: Atalho do painel com o foco no terminal
- **WHEN** o foco está num terminal e o usuário pressiona Ctrl+N
- **THEN** o Ctrl+N vai para o agente e nenhum diálogo abre

#### Scenario: Sair do terminal pelo teclado
- **WHEN** o foco está num terminal e o usuário pressiona Ctrl+Tab
- **THEN** a aba seguinte da faixa fica à mostra, e o painel volta a receber as teclas se ela for a aba fixa

#### Scenario: F8 sem função
- **WHEN** o foco está fora de um terminal e o usuário pressiona F8
- **THEN** o painel não faz nada

### Requirement: Nomes na interface
A interface SHALL chamar de "trabalho" o que as specs, o arquivo de dados e o código chamam de "demanda", e de "Sessões" a seção que as specs chamam de "Não vinculadas" ou de demanda `sem-demanda`. Nenhum texto da interface SHALL usar "demanda" nem "Não vinculadas".

#### Scenario: Botão de criar
- **WHEN** o usuário aciona "Trabalhos"
- **THEN** o botão de criar se chama "Novo trabalho", e a seção das sessões fora de trabalhos se chama "Sessões" na lateral

#### Scenario: Mensagens e confirmações
- **WHEN** o painel mostra uma confirmação ou um erro sobre uma demanda
- **THEN** o texto usa "trabalho"
