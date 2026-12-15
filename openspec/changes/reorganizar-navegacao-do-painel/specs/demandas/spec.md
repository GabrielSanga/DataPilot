# Spec Delta

## MODIFIED Requirements

### Requirement: Arquivar e desarquivar
O painel SHALL permitir arquivar e desarquivar uma demanda. Demandas arquivadas SHALL ficar ocultas da lista de "Trabalhos", a menos que o usuário ative a opção "Mostrar arquivados" no cabeçalho dela. Ao arquivar uma demanda que tenha sessão ou lançamento pendente com terminal aberto, o painel SHALL avisar e arquivar somente se o usuário confirmar.

#### Scenario: Arquivar demanda concluída
- **WHEN** o usuário arquiva uma demanda sem nenhuma aba em execução
- **THEN** a demanda deixa de aparecer na lista e fica marcada como arquivada no arquivo de dados

#### Scenario: Ver arquivadas
- **WHEN** o usuário ativa "Mostrar arquivados" no cabeçalho de "Trabalhos"
- **THEN** as demandas arquivadas aparecem na lista, identificadas como arquivadas

#### Scenario: Desarquivar
- **WHEN** o usuário desarquiva uma demanda
- **THEN** ela volta a aparecer na lista sem a opção de mostrar arquivadas

#### Scenario: Arquivar com sessão em andamento
- **WHEN** o usuário arquiva uma demanda que tem uma sessão com a aba em execução no painel
- **THEN** o painel avisa e só arquiva se o usuário confirmar

### Requirement: Demanda fixa "Sem demanda"
A demanda de `id` `sem-demanda` SHALL ser apresentada como a seção "Sessões" e SHALL NOT aparecer entre os trabalhos nem poder ser editada ou arquivada. Sessões abertas em "Sessões", ou pelo botão "Nova sessão" da lateral, SHALL ser registradas nela.

#### Scenario: Sessões abertas antes das demandas
- **WHEN** o arquivo de dados tem repositórios e sessões na demanda `sem-demanda`
- **THEN** essas sessões aparecem na seção "Sessões", e a demanda não aparece na lista de "Trabalhos"

#### Scenario: Tentativa de arquivar
- **WHEN** o usuário aciona "Sessões"
- **THEN** as ações de editar e arquivar não são oferecidas
