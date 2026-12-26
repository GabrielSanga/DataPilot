# leitura-de-status Specification

## Purpose

Lê, com segurança e sem atraso perceptível, os arquivos de status que o container grava para cada sessão de agente, entregando ao restante do painel apenas dados válidos e que servem somente para exibição.

## Requirements

### Requirement: Sessões lidas da pasta de status
O painel SHALL obter as sessões dos arquivos `<session_id>.json` da pasta de status, uma sessão por arquivo válido. Arquivos com outra extensão SHALL ser ignorados.

#### Scenario: Arquivo de status válido
- **WHEN** a pasta de status contém um arquivo válido gravado pelo hook
- **THEN** o painel passa a conhecer uma sessão com o agente, o identificador, a pasta de trabalho e a data de criação desse arquivo

#### Scenario: Pasta vazia
- **WHEN** a pasta de status existe e não contém arquivos
- **THEN** o painel não conhece nenhuma sessão

#### Scenario: Arquivo temporário do hook
- **WHEN** a pasta de status contém um arquivo `.tmp` ou um marcador `.criado`
- **THEN** esse arquivo não gera sessão

### Requirement: Validação do conteúdo
O painel SHALL aceitar um arquivo apenas se ele for um objeto JSON com `agente` igual a `claude` ou `codex`, `session_id` casando com `^[A-Za-z0-9_-]{1,100}$` e igual ao nome do arquivo, e `cwd` como texto que começa com `/` (caminho dentro do container). Qualquer outro arquivo SHALL ser ignorado. `lancamento` é opcional: se não for um GUID canônico, a sessão SHALL ser lida sem ele. Campos adicionais, inclusive `status`, `evento` e `atualizado` dos arquivos antigos, SHALL ser desconsiderados.

#### Scenario: Conteúdo que não é JSON
- **WHEN** um arquivo `.json` da pasta contém texto que não é JSON válido
- **THEN** ele não gera sessão e as demais sessões continuam listadas

#### Scenario: Status desconhecido
- **WHEN** um arquivo válido traz em `status` um valor que nenhum hook grava
- **THEN** a sessão é listada normalmente, e o `status` não é usado

#### Scenario: Identificador diferente do nome do arquivo
- **WHEN** o `session_id` do conteúdo não é igual ao nome do arquivo sem a extensão
- **THEN** ele não gera sessão

#### Scenario: Campo obrigatório ausente
- **WHEN** falta `agente`, `session_id` ou `cwd` no arquivo
- **THEN** ele não gera sessão

#### Scenario: Pasta de trabalho do Windows
- **WHEN** um arquivo traz em `cwd` o caminho `C:\Fontes\Faturamento`, gravado pelo antigo hook do Windows
- **THEN** ele não gera sessão, nem em "Sessões" nem em "Mostrar antigas"

#### Scenario: Arquivo gravado pelo hook antigo
- **WHEN** um arquivo traz os seis campos do contrato anterior, com `status` igual a `executando`
- **THEN** a sessão é listada normalmente, e o `status` não é usado

#### Scenario: Campo adicional
- **WHEN** um arquivo válido traz também um campo que o painel não conhece
- **THEN** a sessão é listada normalmente

### Requirement: Limite de tamanho por arquivo
O painel SHALL ignorar arquivos de status maiores que 16 KB, sem carregar o conteúdo excedente.

#### Scenario: Arquivo grande demais
- **WHEN** um arquivo `.json` da pasta tem mais de 16 KB
- **THEN** ele não gera sessão e o painel continua respondendo normalmente

### Requirement: Limite de quantidade de arquivos
O painel SHALL considerar no máximo os 500 arquivos de status modificados mais recentemente.

#### Scenario: Pasta com arquivos em excesso
- **WHEN** a pasta de status contém mais de 500 arquivos `.json`
- **THEN** apenas os 500 modificados mais recentemente são lidos e o painel continua respondendo normalmente

### Requirement: Tolerância a falhas de leitura
Uma falha ao ler um arquivo SHALL afetar apenas esse arquivo. Se a pasta de status não existir ou não puder ser lida, o painel SHALL informar que ela está indisponível, sem encerrar, e SHALL voltar a ler quando ela ficar disponível.

#### Scenario: Arquivo removido durante a leitura
- **WHEN** um arquivo é removido ou fica inacessível enquanto o painel lê a pasta
- **THEN** esse arquivo é desconsiderado e as demais sessões são listadas

#### Scenario: Pasta de status inexistente
- **WHEN** o painel inicia e a pasta de status não existe
- **THEN** o painel permanece aberto e indica que a pasta de status está indisponível

#### Scenario: Pasta passa a existir
- **WHEN** a pasta de status é criada com o painel já aberto
- **THEN** em até 5 segundos o painel passa a listar as sessões dela

### Requirement: Somente leitura e sem bloquear quem escreve
O painel SHALL NOT criar, alterar nem excluir nada na pasta de status, e SHALL ler os arquivos de modo que o hook consiga criá-los durante a leitura.

#### Scenario: Hook atualiza um arquivo que está sendo lido
- **WHEN** o hook cria o arquivo de uma sessão, ou um hook antigo ainda substitui um arquivo, no momento em que o painel o lê
- **THEN** a gravação é concluída, e o painel lista a sessão nessa leitura ou na seguinte

#### Scenario: Uso prolongado
- **WHEN** o painel fica aberto durante um dia de trabalho
- **THEN** nenhum arquivo da pasta de status foi criado, alterado ou excluído por ele

### Requirement: Atualização em até 5 segundos
Toda criação ou remoção de arquivo de status SHALL refletir no painel em até 5 segundos, mesmo que o aviso de mudança do sistema de arquivos seja perdido.

#### Scenario: Sessão nova
- **WHEN** o hook cria o arquivo de uma sessão que ainda não existia
- **THEN** a sessão aparece no painel em até 5 segundos

#### Scenario: Sessão muda de status
- **WHEN** o conteúdo do arquivo de uma sessão já listada muda, como quando um hook antigo grava outro status
- **THEN** a sessão continua listada, sem mudança na tela

#### Scenario: Arquivo lido ainda incompleto
- **WHEN** o painel lê o arquivo de uma sessão antes de o hook terminar de gravá-lo
- **THEN** a sessão não aparece nessa leitura e aparece em até 5 segundos, quando o arquivo estiver completo

#### Scenario: Arquivo removido
- **WHEN** o arquivo de status de uma sessão é excluído
- **THEN** a sessão deixa de aparecer no painel em até 5 segundos

### Requirement: Dados de status servem apenas para exibição
O painel SHALL NOT usar nenhum valor lido de um arquivo de status para montar comandos, argumentos ou caminhos, nem para abrir, executar ou acessar o que esses valores indicam. Além da exibição, o painel SHALL poder comparar o agente e o `lancamento` com os lançamentos pendentes do arquivo de dados, e nada mais.

#### Scenario: Pasta de trabalho apontando para outro lugar
- **WHEN** um arquivo de status traz em `cwd` um caminho de rede, um executável ou um caminho inexistente
- **THEN** o painel apenas exibe o texto e não acessa esse caminho

#### Scenario: Comparação com lançamento pendente
- **WHEN** o painel verifica se uma sessão corresponde a um lançamento pendente
- **THEN** ele compara o `lancamento` e o agente do arquivo com os do lançamento, sem usar o `cwd`

### Requirement: Data de criação pelo próprio arquivo de status
O painel SHALL conhecer, para cada sessão lida, a data em que ela surgiu na pasta de status pela data de criação do próprio `<session_id>.json`, obtida do sistema de arquivos, sem alterar nada. O painel SHALL NOT usar marcadores `.criado`, e SHALL desconsiderar um `<session_id>.json` que seja atalho.

#### Scenario: Sessão recém-criada
- **WHEN** surge o arquivo de status de uma sessão nova
- **THEN** a data de criação conhecida pelo painel é a do momento em que o arquivo surgiu

#### Scenario: Sessão retomada dias depois
- **WHEN** uma sessão criada há três dias é retomada hoje
- **THEN** a data de criação conhecida pelo painel continua sendo a de três dias atrás

#### Scenario: Arquivo antigo com marcador
- **WHEN** a pasta tem o arquivo de uma sessão gravado pelo hook antigo e o marcador `<session_id>.criado` dela
- **THEN** a data de criação conhecida pelo painel é a do `<session_id>.json`, e o marcador é ignorado

#### Scenario: Arquivo de status que é atalho
- **WHEN** o `<session_id>.json` é um atalho
- **THEN** ele não gera sessão
