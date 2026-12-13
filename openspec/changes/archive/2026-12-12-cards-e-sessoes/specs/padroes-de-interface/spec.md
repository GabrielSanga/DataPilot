## ADDED Requirements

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
