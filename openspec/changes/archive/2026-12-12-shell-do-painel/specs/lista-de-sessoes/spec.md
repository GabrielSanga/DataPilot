# Spec Delta

## MODIFIED Requirements

### Requirement: Entrada "Sessões"
A lateral SHALL ter, acima dos trabalhos e sempre à vista, a entrada "Sessões", com a quantidade de sessões. Ela SHALL reunir as sessões registradas na demanda `sem-demanda`, com o repositório de cada uma, os lançamentos pendentes dela e as sessões da pasta de status não registradas em nenhuma demanda nem excluídas. A área SHALL oferecer "Nova sessão", que pede a pasta do repositório antes do agente.

#### Scenario: Sessão do Codex aberta fora do painel
- **WHEN** existe uma sessão do Codex na pasta de status que o painel não registrou
- **THEN** ela aparece em "Sessões", com "Retomar" e "Excluir"

#### Scenario: Sessão aberta sem trabalho
- **WHEN** o usuário aciona "Nova sessão" em "Sessões", escolhe a pasta `Faturamento` e o Claude
- **THEN** a sessão abre no terminal e aparece em "Sessões", indicando `Faturamento`

#### Scenario: Nenhuma sessão fora de trabalhos
- **WHEN** todas as sessões estão em trabalhos ou foram excluídas
- **THEN** "Sessões" indica zero sessões e orienta a usar "Nova sessão"

#### Scenario: Muitos trabalhos
- **WHEN** há mais trabalhos do que cabem na lateral e o usuário rola a lista até o fim
- **THEN** "Sessões" continua à vista, acima dos trabalhos

#### Scenario: Voltar para "Sessões" com um terminal à mostra
- **WHEN** "Sessões" está selecionada, um terminal está à mostra e o usuário aciona "Sessões" com o mouse, Enter ou Espaço
- **THEN** a aba "Trabalho" fica à mostra com as sessões
