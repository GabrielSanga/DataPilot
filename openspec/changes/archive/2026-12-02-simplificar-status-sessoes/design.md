# Design

## Context

Hoje o status de uma sessão nasce em seis eventos de hook por agente (`docker/painel/hook.mjs`, `claude-managed-settings.json`, `codex-hooks.json`). Ele é gravado com escrita atômica e regra contra eventos fora de ordem, e lido pela `Features/Painel/PastaDeStatus`. Depois é transformado em `StatusExibido` pelas regras de inatividade de `Visao/RegrasExibicao`, e a partir daí alimenta cores, ordem, resumo, alerta, F8, faixa e confirmações.

A mesma pasta tem uma segunda função, que não pode sumir. Na sessão nova do Codex, o `abrir.sh` não passa identificador, e o painel só grava um lançamento pendente. Quem revela o `session_id` é o arquivo do hook, que o `VinculoAutomatico` casa com o lançamento pela pasta e pela data de criação. O Claude recebe o identificador do painel (`--session-id`) e não depende disso.

O estado dos terminais já existe no painel. `Features/Terminais/AbasDeTerminal` conhece cada `TerminalAberto`, seu `SessaoId` e se ele está `Ativo` (iniciando ou em execução). A aba do Codex novo nasce com `SessaoId` nulo.

## Goals / Non-Goals

**Goals:**
- O hook fica reduzido ao mínimo que o vínculo automático do Codex e as sessões de `/clear` exigem.
- O indicador da linha passa a vir do estado das abas, que o painel controla, e não de arquivos do container.
- Arquivos antigos da pasta continuam lidos sem migração.

**Non-Goals:**
- Avisar quando uma aba em segundo plano pede atenção, por exemplo destacando uma aba que recebeu saída nova. Se fizer falta, será outra change, feita pelo terminal e não por hooks.
- Mudar a pasta de status, o seu local ou a tela de configurações.
- Limpar a pasta de status (os marcadores `.criado` antigos ficam lá).

## Decisions

### 1. Manter só o `SessionStart`, e não remover os hooks

Conferido no Codex 0.172.0: `codex resume` aceita o id ou o nome de uma sessão salva, mas não há opção para escolher o id nem o nome ao abrir uma sessão nova. Sem o hook, o painel não descobre o identificador e não consegue retomar a sessão.

Alternativas descartadas:
- **Ler `~/.codex/sessions` por `docker exec`.** Troca um hook documentado por um formato interno sem garantia, e acopla mais.
- **`codex resume --last` na pasta.** É ambíguo com duas sessões no mesmo repositório, o que o painel permite.

Se uma versão futura do Codex aceitar o id na abertura, o hook pode sair por completo.

### 2. Arquivo criado uma única vez, com criação exclusiva

O hook grava `{agente, session_id, cwd}` com `writeFileSync(destino, json, { flag: 'wx' })`. Se o arquivo já existir (retomada, compactação, `SessionStart` repetido), a criação falha e o hook não faz nada. Por isso saem o temporário, o `rename` com novas tentativas, a checagem de "não regredir" e o marcador `.criado`. Como o arquivo nunca é substituído, a data de criação do próprio `.json` é a do início da sessão.

A escrita não é atômica. Um leitor pode pegar o arquivo vazio ou cortado, que é inválido e é ignorado. A leitura seguinte, provocada pelo aviso de mudança ou pela releitura periódica de até 5 segundos, já o encontra completo. O JSON tem menos de 200 bytes.

Alternativa descartada: gravar num temporário e usar `linkSync` para criar o destino só se ele não existir. É atômico, mas depende de hard links na montagem do Windows, o que não foi testado, e a leitura incompleta já é tolerada.

Os hooks de `SessionStart` continuam síncronos, como hoje.

### 3. Contrato de leitura com três campos

`LeitorPasta` e `ValidadorStatus` passam a exigir só `agente`, `session_id` e `cwd`. `status`, `evento` e `atualizado` viram campos adicionais e são ignorados, o que mantém legíveis os arquivos do hook anterior.

O record `Sessao` (Core) perde `Status` e `Atualizado`, e `ArquivoCriadoEm` passa a ser obrigatório. Os enums `StatusGravado` e `StatusExibido` saem.

A data de criação vem do `.json` (`File.GetCreationTimeUtc`). Um `.json` que seja atalho (`FileAttributes.ReparsePoint`) é ignorado, como já acontecia com o marcador.

### 4. Data de início: arquivo de dados para as registradas

O tempo decorrido e a ordem usam a data de início:
- **Sessão registrada:** a `criadaEm` do registro no arquivo de dados, que é confiável e existe mesmo sem arquivo de status.
- **Sessão não registrada:** a data de criação do arquivo de status.

Com isso, a sessão registrada sem arquivo deixa de ser um caso especial ("sem status").

### 5. Indicador vindo das abas, com chave por lançamento

`AbasDeTerminal.EmExecucaoDaSessao(id)` já responde se uma sessão tem aba ativa. A visão passa a receber o conjunto das chaves com aba ativa e marca cada linha.

Para o Codex novo, o `ComandoTerminal` passa a levar o id do lançamento como chave da aba (hoje vai `null`). Quando o `VinculoAutomatico` vincula o lançamento L à sessão S, o painel troca a chave da aba de L para S. Para isso, o `Aplicar` passa a devolver os pares vinculados, e o `TerminalAberto` passa a ter a chave alterável e observável. Daí em diante, "Retomar" em S mostra a mesma aba, pela regra de uma aba por sessão que já existe.

Consequência: "Abrir" num lançamento cuja aba está em execução passa a mostrar essa aba em vez de abrir outro Codex. Isso segue a regra de uma aba por sessão. O `PainelViewModel` confere a aba antes de chamar `ReabrirLancamento`, como já faz no "Retomar", para não redatar o lançamento à toa.

Alternativa descartada: casar a aba com a sessão pela pasta e pelo horário. Duplicaria a regra do vínculo automático e erraria com duas abas do Codex no mesmo repositório.

### 6. Atualização da tela quando uma aba muda de estado

Hoje a tela se reconstrói quando a pasta muda (`MonitorPasta`) e quando o arquivo de dados muda. O indicador precisa reagir também à abertura, ao fim do processo e ao fechamento de uma aba. O painel ouve as mudanças de `TerminalAberto.Estado` e da coleção `AbasDeTerminal.Terminais`, e chama a mesma reconstrução, que já preserva a seleção (`SincronizacaoColecao`).

### 7. Ordem estável

A ordem não usa o estado das abas. Abrir uma sessão não faz o trabalho pular na lista, o que seria pior que a ordem por urgência de hoje. As sessões ficam da mais recente para a mais antiga. Os trabalhos são ordenados pela sessão mais recente; sem sessões vêm depois, e os arquivados por último.

### 8. O que sai do painel

Saem:
- `Itens/Sinal` e `NivelSinal`, trocados por um booleano `TerminalAberto` nos itens;
- `Visao/ResumoCabecalho`;
- o alerta do topo e "Ir para a próxima" com o F8 (`PainelViewModel`, `MainWindow.xaml`);
- as faixas e as cores por status em `Tema.xaml`;
- `RegrasExibicao.StatusExibido`, `Texto`, `Resumo`, `ComparaSessoes` por status e `ExigeConfirmacao`.

`TemSessaoEmAndamento` vira "tem terminal aberto". `EhAntiga` e `TempoDecorrido` ficam, sobre a data de início.

## Risks / Trade-offs

- **[Perde o aviso de aba em segundo plano pedindo permissão]** → Aceito pelo usuário. Fica como possível change futura, feita pelo terminal.
- **[O Codex pede confiança nos hooks de novo, porque o `codex-hooks.json` muda]** → Uma vez por instalação. Registrado na documentação de atualização do container.
- **[A data de criação do `.json` antigo é a do último evento, não a do início]** → Afeta só sessões não registradas criadas antes desta change: a idade delas parece menor. As registradas usam o arquivo de dados.
- **[Leitura de arquivo incompleto]** → Ignorado e lido de novo em até 5 segundos (decisão 2).
- **[Aba aberta noutra janela do painel ou fora dele não fica verde]** → É o comportamento especificado: o indicador é sobre este painel.

## Migration Plan

1. Arquivar a change `terminal-embutido` antes desta. Os deltas de `padroes-de-interface` partem do texto dela.
2. Publicar o painel novo e reconstruir a imagem com `docker compose up -d --build`, sem `-v`.
3. Na primeira sessão do Codex, confirmar a confiança nos hooks.

Para voltar atrás, basta reverter o commit e reconstruir. Os arquivos gravados pelo hook novo têm um subconjunto dos campos antigos: o painel anterior os rejeitaria por falta de `status`, então as sessões não registradas criadas no intervalo deixariam de aparecer até a próxima gravação, sem perda no arquivo de dados.
