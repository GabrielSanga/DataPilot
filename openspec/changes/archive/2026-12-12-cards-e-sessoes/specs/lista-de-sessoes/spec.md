## ADDED Requirements

### Requirement: Disposição dos cards de repositório
Os cards de repositório de um trabalho SHALL ocupar a largura da área em uma coluna e SHALL passar a duas colunas quando a área for larga o bastante para a linha da sessão caber inteira em cada uma. A ordem dos cards SHALL ser a mesma nos dois casos, da esquerda para a direita e de cima para baixo. A área SHALL NOT ter rolagem horizontal, e as ações das linhas SHALL continuar visíveis em qualquer largura permitida da janela.

#### Scenario: Janela no tamanho padrão
- **WHEN** o painel abre no tamanho padrão e o trabalho selecionado tem dois repositórios
- **THEN** os cards ficam um abaixo do outro, na largura da área

#### Scenario: Janela larga
- **WHEN** o usuário maximiza a janela num monitor de 1920 de largura, a 100%
- **THEN** os dois cards ficam lado a lado, com o primeiro repositório à esquerda

#### Scenario: Janela volta a ficar estreita
- **WHEN** a janela com duas colunas é reduzida ao tamanho padrão
- **THEN** os cards voltam a uma coluna, sem corte e sem rolagem horizontal

#### Scenario: Rótulo longo
- **WHEN** uma sessão tem um rótulo que não cabe na linha
- **THEN** o rótulo termina em reticências, e o tempo e as ações continuam visíveis
