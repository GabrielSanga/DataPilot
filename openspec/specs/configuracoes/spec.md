# configuracoes Specification

## Purpose
Permite ver, numa tela do próprio painel, a pasta de status das sessões de IA e o arquivo de trabalhos em uso.

## Requirements

### Requirement: Tela de configurações
O painel SHALL oferecer, na janela principal, a ação "Configurações", que abre um diálogo com a pasta de status das sessões de IA e o arquivo de trabalhos em uso, só para leitura. O diálogo SHALL NOT oferecer o nome do container, a escolha de ambiente de execução nem opções de SSH. "Fechar", Enter e Esc fecham o diálogo, e nada é gravado.

#### Scenario: Abrir as configurações
- **WHEN** o usuário aciona "Configurações"
- **THEN** o diálogo mostra a pasta de status e o arquivo de trabalhos em uso

#### Scenario: Caminhos só para leitura
- **WHEN** o diálogo de configurações está aberto
- **THEN** os caminhos podem ser lidos e copiados, mas não alterados

### Requirement: Container fixo
O painel SHALL usar sempre o container `datapilot-agente` para abrir e retomar sessões. A seção `configuracoes` do arquivo de dados, gravada por versões anteriores (`container`, `execucao`, `usarSsh` e `usuarioSsh`), SHALL ser desconsiderada e SHALL NOT entrar em comandos.

#### Scenario: Container gravado por uma versão anterior
- **WHEN** o arquivo de dados tem `container` igual a `outro` e o usuário aciona "Retomar" numa sessão registrada
- **THEN** a aba chama o `docker exec` no container `datapilot-agente`
