# Spec Delta

## MODIFIED Requirements

### Requirement: Arquivar e desarquivar
O painel SHALL permitir arquivar e desarquivar uma demanda. Demandas arquivadas SHALL ficar ocultas da lista, a menos que o usuário ative a opção de mostrar arquivadas. Ao arquivar uma demanda que tenha sessão ou lançamento pendente com terminal aberto, o painel SHALL avisar e arquivar somente se o usuário confirmar.

#### Scenario: Arquivar demanda concluída
- **WHEN** o usuário arquiva uma demanda sem nenhuma aba em execução
- **THEN** a demanda deixa de aparecer na lista e fica marcada como arquivada no arquivo de dados

#### Scenario: Ver arquivadas
- **WHEN** o usuário ativa a opção de mostrar arquivadas
- **THEN** as demandas arquivadas aparecem na lista, identificadas como arquivadas

#### Scenario: Desarquivar
- **WHEN** o usuário desarquiva uma demanda
- **THEN** ela volta a aparecer na lista sem a opção de mostrar arquivadas

#### Scenario: Arquivar com sessão em andamento
- **WHEN** o usuário arquiva uma demanda que tem uma sessão com a aba em execução no painel
- **THEN** o painel avisa e só arquiva se o usuário confirmar
