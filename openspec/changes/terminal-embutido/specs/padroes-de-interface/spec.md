# Spec Delta

## MODIFIED Requirements

### Requirement: Teclado e foco visível
Toda ação do painel SHALL poder ser acionada pelo teclado, e o controle com foco SHALL ter um indicador visível. O painel SHALL oferecer os atalhos Ctrl+N para nova demanda, Ctrl+F para o filtro de demandas e F8 para ir à próxima sessão que precisa do usuário. Com o foco num terminal, as teclas SHALL ir para o agente, inclusive Tab, Esc, Ctrl+N e Ctrl+F; só Ctrl+Tab e Ctrl+Shift+Tab SHALL continuar com o painel.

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
