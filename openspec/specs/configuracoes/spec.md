# configuracoes Specification

## Purpose
Permite ver, numa tela do próprio painel, a pasta das sessões de IA e o arquivo de trabalhos em uso, e configurar o acesso dos agentes ao TFS.

## Requirements

### Requirement: Tela de configurações
O painel SHALL oferecer, na janela principal, a ação "Configurações", que abre um diálogo com duas abas: "Geral", com a pasta das sessões de IA e o arquivo de trabalhos em uso, só para leitura, e "TFS", com o acesso ao TFS. O diálogo SHALL abrir na aba "Geral". O diálogo SHALL NOT oferecer o nome do container, a escolha de ambiente de execução nem opções de SSH. Na aba "TFS", "Salvar" e Enter gravam o acesso ao TFS e fecham; "Cancelar" e Esc fecham sem gravar. Na aba "Geral" há só "Fechar". Trocar de aba SHALL manter o que foi digitado.

#### Scenario: Abrir as configurações
- **WHEN** o usuário aciona "Configurações"
- **THEN** o diálogo abre na aba "Geral", com a pasta das sessões e o arquivo de trabalhos em uso

#### Scenario: Caminhos só para leitura
- **WHEN** o diálogo de configurações está aberto
- **THEN** os caminhos podem ser lidos e copiados, mas não alterados

### Requirement: Container fixo
O painel SHALL usar sempre o container `datapilot-agente` para abrir e retomar sessões. A seção `configuracoes` do arquivo de dados, gravada por versões anteriores (`container`, `execucao`, `usarSsh` e `usuarioSsh`), SHALL ser desconsiderada e SHALL NOT entrar em comandos.

#### Scenario: Container gravado por uma versão anterior
- **WHEN** o arquivo de dados tem `container` igual a `outro` e o usuário aciona "Retomar" numa sessão registrada
- **THEN** a aba chama o `docker exec` no container `datapilot-agente`

### Requirement: Acesso ao TFS
No painel instalado, o diálogo SHALL permitir informar o endereço, a coleção, o usuário e a senha do TFS. Cada valor fora do formato SHALL ser recusado com o erro junto do campo, sem gravar nada. O endereço SHALL aceitar só `http` ou `https`, um nome ou IP de servidor, a porta e o caminho. Sem o instalador, os campos SHALL ficar desabilitados.

#### Scenario: Primeira configuração
- **WHEN** o usuário preenche os quatro campos e aciona "Salvar"
- **THEN** o diálogo fecha, e o rodapé mostra "Preparando o ambiente..." enquanto a configuração é aplicada

#### Scenario: Endereço que alteraria a regra do proxy
- **WHEN** o endereço tem espaço, quebra de linha ou um servidor que começa com ponto
- **THEN** o erro aparece junto do campo e nada é gravado

#### Scenario: Painel aberto sem o instalador
- **WHEN** o painel foi compilado e aberto direto da pasta
- **THEN** os campos do TFS e "Salvar" ficam desabilitados

### Requirement: Senha do TFS protegida
A senha SHALL ser gravada só em `C:\ProgramData\Painel\ambiente\segredos\tfs_senha`, numa pasta com acesso só para a conta do usuário e o sistema. Ela SHALL NOT voltar para a tela nem aparecer em `tfs.json`, em variáveis de ambiente, em comandos ou em mensagens de erro.

#### Scenario: Indicação de senha gravada
- **WHEN** já existe uma senha e o usuário abre a aba "TFS"
- **THEN** o campo mostra dez asteriscos, seja qual for o tamanho da senha, e eles somem quando o campo recebe o foco ou um texto

#### Scenario: Senha já gravada
- **WHEN** o usuário reabre o diálogo, altera a coleção, deixa a senha em branco e salva
- **THEN** a coleção nova é gravada e a senha continua a mesma

### Requirement: Configuração aplicada nos containers
Depois de salvar, o painel SHALL passar o endereço, a coleção e o usuário ao compose, liberar no proxy só o servidor e a porta do endereço, só para o `mcp-tfs`, e reiniciar o `mcp-tfs`. As sessões abertas SHALL continuar. Uma falha SHALL aparecer na faixa de erro do painel, com a configuração já gravada.

#### Scenario: Só a senha mudou
- **WHEN** o usuário salva só uma senha nova
- **THEN** o `mcp-tfs` é reiniciado e passa a usar a senha nova
