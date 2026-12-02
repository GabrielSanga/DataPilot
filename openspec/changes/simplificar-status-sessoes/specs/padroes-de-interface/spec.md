# Spec Delta

## MODIFIED Requirements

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
