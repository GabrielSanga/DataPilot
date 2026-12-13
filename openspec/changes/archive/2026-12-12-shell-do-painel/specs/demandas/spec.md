# Spec Delta

## MODIFIED Requirements

### Requirement: Demanda fixa "Sem demanda"
A demanda de `id` `sem-demanda` SHALL ser apresentada como a entrada "Sessões", sempre presente acima dos trabalhos, e SHALL NOT aparecer entre eles nem poder ser editada ou arquivada. Sessões abertas em "Sessões" SHALL ser registradas nela.

#### Scenario: Sessões abertas antes das demandas
- **WHEN** o arquivo de dados tem repositórios e sessões na demanda `sem-demanda`
- **THEN** essas sessões aparecem na entrada "Sessões", e a demanda não aparece entre os trabalhos

#### Scenario: Tentativa de arquivar
- **WHEN** o usuário seleciona "Sessões"
- **THEN** as ações de editar e arquivar não são oferecidas
