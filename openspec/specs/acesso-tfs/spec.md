# acesso-tfs Specification

## Purpose
Define como os agentes leem o TFS da empresa (TFVC) para revisar código: só por funções fixas de um servidor MCP isolado, somente leitura, sem que o agente receba a credencial ou tenha um caminho de rede até o TFS.

## Requirements

### Requirement: Leitura do TFS só pelo servidor MCP
O ambiente SHALL oferecer aos agentes um servidor MCP de leitura do TFS com exatamente cinco funções: listar changesets, ver changeset, ver o diff de um changeset, ler arquivo e ver o histórico de um arquivo. O servidor MCP SHALL ser a única forma de o agente obter dados do TFS.

#### Scenario: Funções disponíveis
- **WHEN** uma sessão do Claude Code ou do Codex no container lista as ferramentas do servidor MCP do TFS
- **THEN** aparecem as cinco funções de leitura, e nenhuma outra

#### Scenario: Agente tenta o TFS sem o MCP
- **WHEN** um processo no container do agente tenta conectar ao TFS, direto ou pelo proxy
- **THEN** a conexão é recusada

### Requirement: Somente leitura
O servidor MCP SHALL só consultar o TFS e SHALL NOT oferecer função nem parâmetro que crie, altere ou exclua qualquer coisa no TFS. O usuário com que ele se autentica SHALL pertencer a um grupo do TFS só com permissão de leitura.

#### Scenario: Pedido de escrita
- **WHEN** um agente pede, em linguagem natural, para fazer check-in, criar um label ou alterar um arquivo no TFS
- **THEN** nenhuma função do servidor MCP permite isso, e o TFS não muda

### Requirement: Credencial isolada do agente
O servidor MCP SHALL se autenticar no TFS com um usuário de serviço do AD dedicado. A senha SHALL ficar só no container do MCP e SHALL NOT aparecer no container do agente, nas respostas das funções nem nos registros do MCP.

#### Scenario: Agente procura a credencial
- **WHEN** um processo no container do agente procura o usuário ou a senha do TFS em variáveis de ambiente ou em qualquer arquivo do container
- **THEN** não encontra a senha

#### Scenario: Falha de autenticação
- **WHEN** a senha do usuário de serviço está errada ou expirou e um agente chama uma função
- **THEN** a resposta diz que o MCP não conseguiu se autenticar no TFS, sem mostrar o usuário completo nem a senha

### Requirement: Listar changesets de um período
A função de listar changesets SHALL devolver os changesets do período pedido, do mais novo para o mais antigo, cada um com número, autor, data e hora no fuso de São Paulo e comentário. Sem período, SHALL usar o dia de hoje no fuso de São Paulo. Um período maior que 31 dias SHALL ser recusado.

#### Scenario: Changesets de hoje
- **WHEN** o agente lista changesets sem informar período
- **THEN** recebe os changesets criados hoje, entre 00:00 e 23:59 no fuso de São Paulo, do mais novo para o mais antigo

#### Scenario: Check-in à noite
- **WHEN** existe um changeset feito às 22:30 de hoje no fuso de São Paulo (01:30 de amanhã em UTC) e o agente lista os changesets de hoje
- **THEN** esse changeset aparece na lista, com a hora 22:30

#### Scenario: Período longo demais
- **WHEN** o agente pede os changesets de 01/01 a 30/06
- **THEN** a função recusa o pedido e diz que o período máximo é de 31 dias

### Requirement: Filtro pela SL
A função de listar changesets SHALL aceitar o número de uma SL e devolver só os changesets do período cujo comentário contém `SL` seguido desse número exato, separado por espaço ou não, sem diferenciar maiúsculas de minúsculas. Um número maior que contém o pedido SHALL NOT casar.

#### Scenario: SL do dia
- **WHEN** hoje existem os changesets com comentários `SL 819234 V 3.26.10.10` e `SL 819235 V 3.26.10.11`, e o agente lista os changesets de hoje da SL 819234
- **THEN** só o primeiro aparece

#### Scenario: Número contido em outro
- **WHEN** existe o comentário `SL 1234 V 3.26.10.10` e o agente pede a SL 123
- **THEN** esse changeset não aparece

#### Scenario: Comentário com exceção
- **WHEN** existe o comentário `SL 123456 V 3.26.09.10 - Retornando V 3.26.08.10` e o agente pede a SL 123456
- **THEN** esse changeset aparece, com o comentário inteiro

#### Scenario: SL com vários changesets
- **WHEN** a SL 123456 tem três changesets no período
- **THEN** os três aparecem, do mais novo para o mais antigo

### Requirement: Filtros por texto, autor e caminho
A função de listar changesets SHALL aceitar, combinados com o período e entre si: um texto que o comentário deve conter (sem diferenciar maiúsculas de minúsculas), o autor e um caminho do TFVC, que limita aos changesets que alteraram algo nesse caminho ou abaixo dele.

#### Scenario: Caminho de um projeto
- **WHEN** o agente lista os changesets de hoje com o caminho `$/Compras`
- **THEN** só aparecem changesets que alteraram arquivos em `$/Compras` ou abaixo

#### Scenario: Texto no comentário
- **WHEN** o agente lista os changesets da semana com o texto `retornando`
- **THEN** só aparecem os changesets cujo comentário contém `Retornando`, em qualquer combinação de maiúsculas e minúsculas

### Requirement: Ver um changeset
A função de ver changeset SHALL devolver, para um número de changeset, o autor, a data e hora no fuso de São Paulo, o comentário inteiro e a lista de arquivos alterados, cada um com o caminho no TFVC e o tipo de mudança (inclusão, edição, exclusão ou renomeação, e o caminho anterior na renomeação).

#### Scenario: Changeset existente
- **WHEN** o agente pede o changeset 130629
- **THEN** recebe o autor, a data, o comentário e os arquivos alterados com o tipo de mudança de cada um

#### Scenario: Changeset inexistente
- **WHEN** o agente pede um número de changeset que não existe
- **THEN** a resposta diz que o changeset não foi encontrado

### Requirement: Diff de um changeset contra a versão anterior
A função de diff SHALL devolver, para cada arquivo de texto de um changeset, um diff unificado entre a versão do arquivo nesse changeset e a versão anterior dele no mesmo caminho, ou no caminho anterior quando houve renomeação. O agente SHALL poder limitar o diff a alguns arquivos do changeset e escolher quantas linhas de contexto ver.

#### Scenario: Arquivo editado
- **WHEN** o agente pede o diff do changeset 130629, que editou `$/Compras/Pedido.cs`
- **THEN** recebe o diff unificado de `Pedido.cs` entre a versão anterior a esse changeset e a versão do changeset

#### Scenario: Arquivo incluído
- **WHEN** o changeset incluiu um arquivo novo
- **THEN** o diff mostra o arquivo inteiro como linhas acrescentadas

#### Scenario: Arquivo excluído
- **WHEN** o changeset excluiu um arquivo
- **THEN** o diff mostra o conteúdo anterior inteiro como linhas removidas

#### Scenario: Arquivo renomeado e editado
- **WHEN** o changeset renomeou `Pedido.cs` para `PedidoCompra.cs` e alterou o conteúdo
- **THEN** o diff compara o `Pedido.cs` anterior com o `PedidoCompra.cs` do changeset e informa os dois caminhos

#### Scenario: Só alguns arquivos
- **WHEN** o agente pede o diff do changeset 130629 só para `$/Compras/Pedido.cs`
- **THEN** recebe só o diff desse arquivo

### Requirement: Arquivos binários e codificação
O servidor MCP SHALL entregar o texto dos arquivos legíveis, seja qual for a codificação em que estão gravados no TFS (UTF-8 com ou sem BOM, UTF-16 ou Windows-1252). Um arquivo binário SHALL aparecer só como binário alterado, sem conteúdo nem diff.

#### Scenario: Arquivo em Windows-1252
- **WHEN** o diff inclui um arquivo gravado em Windows-1252 com a linha `// Revisão do cálculo`
- **THEN** a linha aparece no diff com os acentos corretos

#### Scenario: Arquivo binário
- **WHEN** o changeset alterou um `.dll`
- **THEN** o diff informa que o arquivo é binário e foi alterado, sem conteúdo

### Requirement: Ler arquivo numa versão
A função de ler arquivo SHALL devolver o conteúdo de um arquivo do TFVC na versão de um changeset informado, ou na versão mais recente quando nenhum for informado, com as linhas numeradas. O agente SHALL poder pedir só um intervalo de linhas.

#### Scenario: Contexto em volta do diff
- **WHEN** o agente pede as linhas 100 a 160 de `$/Compras/Pedido.cs` na versão do changeset 130629
- **THEN** recebe essas linhas, numeradas, com o conteúdo daquela versão

#### Scenario: Arquivo que não existia na versão
- **WHEN** o agente pede um arquivo numa versão em que ele ainda não existia
- **THEN** a resposta diz que o arquivo não existe nessa versão

### Requirement: Histórico de um arquivo
A função de histórico SHALL devolver os changesets que alteraram um arquivo do TFVC, do mais novo para o mais antigo, com número, autor, data e comentário, até a quantidade pedida.

#### Scenario: Últimas alterações
- **WHEN** o agente pede as últimas 10 alterações de `$/Compras/Pedido.cs`
- **THEN** recebe até 10 changesets que alteraram esse arquivo, do mais novo para o mais antigo, com o comentário de cada um

### Requirement: Validação das entradas
O servidor MCP SHALL validar cada parâmetro antes de consultar o TFS e SHALL recusar com uma mensagem, sem consultar o TFS, um parâmetro fora do formato. Fora do formato: número de changeset ou de SL que não é um inteiro positivo, caminho que não começa com `$/` ou que tem `..` ou caracteres de controle, data inválida, quantidade fora dos limites.

#### Scenario: Caminho fora do formato
- **WHEN** o agente pede o histórico de `../../_apis/projects`
- **THEN** a função recusa o caminho, explica o formato esperado e nenhuma requisição é feita ao TFS

#### Scenario: Changeset não numérico
- **WHEN** o agente pede o changeset `130629;drop`
- **THEN** a função recusa o número e nenhuma requisição é feita ao TFS

### Requirement: Limite de tamanho e continuação
Toda resposta SHALL ter um tamanho máximo. Quando o resultado não couber, a resposta SHALL trazer a parte que cabe, dizer o que ficou de fora e como pedir a continuação.

#### Scenario: Changeset com muitos arquivos
- **WHEN** o agente pede o diff de um changeset cujo resultado passa do tamanho máximo
- **THEN** recebe os diffs que cabem, a lista dos arquivos que ficaram de fora e a indicação de como pedir a próxima parte

#### Scenario: Arquivo grande
- **WHEN** o agente pede um arquivo inteiro maior que o tamanho máximo
- **THEN** recebe as primeiras linhas que cabem e a indicação do intervalo de linhas para continuar

### Requirement: Respostas sem links do servidor
As respostas SHALL NOT conter URLs devolvidas pelo TFS, e o servidor MCP SHALL NOT seguir nenhuma URL vinda de uma resposta do TFS. Toda requisição SHALL partir do endereço configurado do TFS.

#### Scenario: TFS devolve links com localhost
- **WHEN** o TFS responde com links do tipo `http://localhost:8080/tfs/...`
- **THEN** nenhum desses links aparece na resposta ao agente, e o MCP não faz requisição a eles

### Requirement: Falhas do TFS como mensagens
Quando o TFS não responder, recusar o acesso ou devolver um erro, a função SHALL devolver uma mensagem curta que diga o que houve, sem rastreamento de pilha, sem o conteúdo bruto da resposta e sem dados da credencial.

#### Scenario: TFS fora do ar
- **WHEN** o TFS não responde dentro do tempo limite
- **THEN** a resposta diz que o TFS não respondeu e que é para tentar de novo mais tarde

### Requirement: Registro das chamadas
O servidor MCP SHALL registrar, a cada chamada, a data e hora, a função, os parâmetros e o resultado (sucesso ou o tipo de falha), sem registrar o conteúdo dos arquivos nem dados da credencial.

#### Scenario: Consulta registrada
- **WHEN** um agente pede o diff do changeset 130629
- **THEN** o registro do MCP mostra a hora, a função de diff, o número 130629 e se deu certo, sem o conteúdo do diff
