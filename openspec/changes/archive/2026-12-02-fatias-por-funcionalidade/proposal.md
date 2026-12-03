# Proposal

## Why

O código está dividido por passo técnico, e não por funcionalidade. Para ler "Nova sessão" hoje, é preciso percorrer 12 arquivos em 6 pastas e 2 projetos. No caminho, a leitura vai e volta por callbacks (`Func aplicar` nos diálogos, `Executar(montar, gravar, desfazer)`, `Alterar(lambda)`), o rótulo é validado em 4 lugares, existem 7 formas diferentes de devolver erro e 3 interfaces, das quais só uma tem motivo real para existir. O Core guarda utilitários usados num lugar só e regras que pertencem a uma única tela. O objetivo é que entender uma funcionalidade signifique abrir uma pasta e ler de 2 a 4 arquivos, num fluxo linear: View, ViewModel (command), Service da funcionalidade, E/S. Fazer isso agora, antes de `terminal-embutido` e `etapa-5b-bandeja-e-avisos`, evita que essas duas changes sejam construídas sobre a estrutura que vai mudar.

## What Changes

- **Vertical slices no projeto WPF.** Cada funcionalidade passa a ter uma pasta em `src/DataPilot.Wpf/Features/`: `Painel`, `Demanda`, `Repositorio`, `AbrirSessao`, `VincularSessao`, `RemoverSessao` e `Configuracoes`. A pasta reúne:
  - um `partial` do `PainelViewModel`, com o command da ação da lista;
  - a janela e o ViewModel do diálogo, quando há diálogo;
  - o Service com a regra de negócio e a gravação.
- **Core só com regra pura.** Ficam no Core:
  - os modelos do arquivo de dados e `Resultado`;
  - `ValidadorEntrada`, `RegrasDemanda`, `Agentes`, `TextoExibicao`, `LocaisContainer` e `PedidoVinculo`.

  Todo o resto sai do Core: E/S, serviços e o que pertence a uma só tela (`Display/*`, `MonitorPasta`, `LeitorTasks`, `MontadorComando`, `AberturaSessao`, `DadosPainel`). `Constantes` fica só com os caminhos padrão e o container padrão; os demais valores vão para quem os usa.
- **`Wpf/Compartilhado`** guarda o que tem E/S e é usado por duas ou mais funcionalidades: `ArquivoDeDados`, `LeituraSegura`, `EscolhaDePasta`, `Dialogos`, `DialogoViewModel`, `SincronizacaoColecao` e o tema.
- **`DadosPainel` dá lugar ao `ArquivoDeDados`.**
  - A leitura continua num lugar só (`Carregar`).
  - A escrita passa para o Service de cada funcionalidade, por meio de uma edição explícita com `using`. A edição pega a trava, relê o arquivo, permite mudar os nós e grava de forma atômica. O `Alterar(lambda)` é apagado.
- **Um padrão de erro.**
  - A falha que o usuário precisa ver volta como `Resultado` ou `Resultado<T>`, sempre com a mensagem pronta.
  - O bug vira exceção, capturada num handler global do `App`. Ele mostra o erro na faixa do painel ou na área de erro do diálogo ativo.
  - Saem `ResultadoPasta`, `EntradaInvalidaException`, `FalhaDisparoException`, o `.Id` pendurado no resultado, o sentinela `""` do diálogo de vínculo e as 9 cópias de `r.Mensagem ?? "Não foi possível..."`.
- **Validação em dois níveis.**
  - O ViewModel do diálogo valida o formato do campo com `ObservableValidator`.
  - O Service aplica a regra de negócio e chama de novo a mesma função de formato antes de gravar.

  Ficam fora dos dois níveis a leitura defensiva dos arquivos e a guarda do comando do terminal, que impede `;` nos argumentos.
- **Uma interface só: `IProcessos`.**
  - `IInteracao` vira a classe estática `Dialogos`.
  - `IDisparador` e `IExecutorProcesso`, com as três classes de disparo, viram `IProcessos` e a classe `Terminal`.
- **Sem callbacks no fluxo.** Os diálogos que gravam chamam o próprio Service. Os botões "Novo trabalho" e "Configurações" deixam o `Click` do code-behind e passam a ser commands.
- **Testes num projeto só.** O projeto passa a se chamar `DataPilot.Tests`, em `net10.0-windows`, referenciando o Core e o WPF, com as pastas iguais às de `Features/`.
- **Execução em 7 fases,** uma por PR, cada uma com os testes verdes. A segunda fase é um piloto em Configurações para validar o molde antes das demais.

Fora desta change:
- renomear `Demanda` para `Trabalho` no código;
- qualquer mudança de tela, de texto, dos arquivos `demandas.json` e de status, ou dos scripts do container;
- as changes `terminal-embutido` e `etapa-5b-bandeja-e-avisos`, que só têm os caminhos atualizados nos seus designs depois desta change;
- novas dependências e arquivo de log de erro.

## Capabilities

### New Capabilities

Nenhuma.

### Modified Capabilities

Nenhuma. Os requisitos não mudam, por isso o change usa `skip_specs: true`. O handler global aplica a requisitos que já existem ("Erros dentro da janela" e "Diálogos de formulário", de `padroes-de-interface`), e o botão principal dos diálogos continua acionando com Enter.

## Impact

- **Código:**
  - `src/DataPilot.Core`: quase todo o código sai; fica um núcleo de regras puras.
  - `src/DataPilot.Wpf`: reorganizado em `Features/` e `Compartilhado/`, com o `MainViewModel` virando `PainelViewModel` (montado por `partial`).
  - O XAML muda só para acompanhar nomes, os commands que substituem o `Click` e o texto de erro de campo ligado a `Validation.Errors`.
- **Testes:** os testes atuais continuam passando ao fim de cada fase.
  - As chamadas de escrita ao `DadosPainel` passam a chamar o Service da funcionalidade. As asserções sobre o JSON gravado e sobre os argumentos do processo não mudam.
  - `DisparadorFalso` e o `ExecutorFalso` do `ContainerTests` viram um fake único de `IProcessos`.
- **Comportamento:** igual ao de hoje. Há duas exceções, registradas no design:
  - uma exceção inesperada passa a aparecer na faixa de erro, em vez de fechar o painel;
  - "Nova sessão" em "Sessões" passa a vincular o repositório e registrar a sessão numa gravação só.
- **Dados, scripts e segurança:** nada muda. São mantidas exatamente como estão a validação na fronteira, a recusa de atalhos e junções, a gravação atômica, a preservação de campos desconhecidos e a regra de que só agente e GUID passam do arquivo de status para o de dados.
- **Outras changes:**
  - `refatorar-estrutura` deve ser arquivada antes. Só faltam os testes manuais 6.4 e 7.4, e o código já está no `main`.
  - `terminal-embutido` e `etapa-5b-bandeja-e-avisos` precisam ter os caminhos dos designs atualizados depois.
