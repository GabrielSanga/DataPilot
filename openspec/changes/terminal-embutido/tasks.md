# Tasks

Regras de todo grupo:
- O grupo só termina com `dotnet build` sem avisos novos, `dotnet test` verde e o app abrindo com `--dados`, `--pasta-status` e `--raiz-fontes` apontando para cópias de teste.
- Tarefas marcadas com **[manual]** são feitas pelo usuário, na área de trabalho do Windows, com o container `datapilot-agente` rodando.
- A janela separada da prova de conceito (`TerminaisWindow`) continua funcionando até o grupo 5, para o app abrir sessões em todos os grupos.

## 1. Validação técnica na prova de conceito

- [ ] 1.1 **[manual]** Na janela da prova, com o foco num terminal do Claude, pressionar Ctrl+Tab, Ctrl+Shift+Tab, Ctrl+N e Ctrl+F e anotar quais chegam ao `PreviewKeyDown` da janela WPF (um `Debug.WriteLine` provisório). Registrar na decisão 8 do design o caminho escolhido: tratar no `OnPreviewKeyDown` ou reconhecer no fluxo de entrada do terminal. Verificar que a decisão 8 diz qual caminho vale e que o `Debug.WriteLine` saiu do código
- [ ] 1.2 **[manual]** Na mesma janela, testar a seleção com o mouse, o botão direito (com e sem seleção), Ctrl+C com e sem seleção e Ctrl+V com um texto de três linhas. Registrar na decisão 9 do design o que o controle já faz e o que o painel precisa completar. Verificar que a decisão 9 lista cada um dos quatro comportamentos do requisito "Copiar e colar no terminal"

## 2. Projeto e dependências

- [ ] 2.1 No `DataPilot.Wpf.csproj`, referenciar `EasyWindowsTerminalControl` `[1.0.38]`, `CI.Microsoft.Terminal.Wpf` `[1.25.260303002]` e `Microsoft.Windows.Console.ConPTY` `[1.25.261109001]`. Pôr `PlatformTarget` x64 no app e no `DataPilot.Tests.csproj`, e ligar `RestorePackagesWithLockFile` no app, versionando o `packages.lock.json`. Verificar que `dotnet restore --locked-mode` passa, que o aviso MSB3270 sumiu do `dotnet build` e que `dotnet list package --vulnerable --include-transitive` não acusa nada
- [ ] 2.2 Refazer o item do `OpenConsole.exe` no `.csproj` para os dois formatos de saída: `runtimes\win-x64\native\` sem RuntimeIdentifier, e a raiz com `-r win-x64`. Verificar que, depois de `dotnet build`, o arquivo está ao lado do `runtimes\win-x64\native\conpty.dll`, e que, depois de `dotnet publish -c Release -r win-x64 -o <pasta temporária>`, ele está ao lado do `conpty.dll` na raiz
- [ ] 2.3 Acrescentar ao `docs/desenvolvimento.md` a seção "Dependências do terminal", com:
  - os três pacotes e por que cada um é confiável;
  - o requisito de x64;
  - o passo a passo para atualizar: Authenticode dos binários nativos, diferença do código do `EasyWindowsTerminalControl` entre os commits e varredura de referências.

  Verificar que o comando de Authenticode da seção, rodado como está escrito, mostra "Microsoft Corporation" nos quatro binários da Microsoft

## 3. Comando e abertura sem `wt.exe`

- [ ] 3.1 Em `ComandoTerminal`:
  - executável `docker` e argumentos a partir de `exec`;
  - novas propriedades `Titulo`, `SessaoId` e `LinhaDeComando`;
  - saem `ExecutavelTerminal` e `JanelaTerminal`;
  - `Montar` recusa argumento com espaço em branco ou aspas;
  - o comentário do Base64 passa a citar o contrato do `abrir.sh`.

  Ajustar `ComandoTerminalTests`, `ComandoTerminalDemandaTests`, `ComandoTerminalCaminhoTests`, `ContainerTests` e `TituloDaAbaTests`: o título passa a vir de `Titulo` e os argumentos esperados são os do spec. Acrescentar um teste para a recusa de espaço. Verificar com `dotnet test`
- [ ] 3.2 Criar `ITerminais.Abrir(ComandoTerminal)` em `Features/AbrirSessao`, tirar o `Iniciar` de `IProcessos`/`Processos` e fazer o `Terminal.Abrir` usar `ITerminais`, convertendo exceção em `Resultado.Falha` com mensagem que diga que o terminal não abriu. O `AbrirSessaoService` passa a receber `ITerminais`. Nos testes, trocar `ProcessosFalso.Iniciar`/`Comandos` por um `TerminaisFalso` que registra os comandos e pode falhar, e ajustar `TerminalTests`, `AbrirSessaoServiceTests`, `AbrirSessaoDemandaTests`, `AbrirSessaoCodexTests`, `NovaSessaoEmSessoesTests`, `ReabrirLancamentoTests` e `RegistroDeSessaoTests`. Verificar que `grep -rn "wt.exe\|ExecutavelTerminal\|suppressApplicationTitle" src tests` só encontra a prova de conceito e que `dotnet test` passa, inclusive o teste de que a falha de `ITerminais.Abrir` desfaz o registro
- [ ] 3.3 Fazer a `TerminaisWindow` da prova implementar `ITerminais` (usando `Titulo` e `LinhaDeComando`), apagar o `ProcessosComTerminalEmbutido.cs` e passar a janela ao serviço pelo `PainelViewModel`. Verificar que o app abre uma sessão do Claude na janela da prova

## 4. Regra das abas

- [ ] 4.1 Criar `Features/Terminais/TerminalAberto` (título, `SessaoId`, linha de comando, estado e seleção, com `Encerrar()` avisando a tela) e `Features/Terminais/AbasDeTerminal`, com:
  - abrir e selecionar;
  - aba encerrada da mesma sessão dando lugar à nova, na mesma posição;
  - localizar o terminal em execução de uma sessão;
  - fechar, selecionando a aba à esquerda ou "Trabalho";
  - seguinte e anterior, voltando ao início;
  - mostrar "Trabalho";
  - contar os terminais em execução.

  Escrever os testes em `tests/DataPilot.Tests/Features/Terminais`, um por cenário de `terminais-do-painel` que essa regra cobre. Verificar com `dotnet test`

## 5. Terminais na janela principal

- [ ] 5.1 Criar o `TerminalView` (UserControl com `EasyTerminalControl`), seguindo a decisão 7:
  - `TermReady` passa o estado a "em execução" e começa a espera do fim em segundo plano;
  - no fim, estado "encerrado" e controle só leitura;
  - sem `TermReady` em 15 segundos, estado "não iniciou", com a mensagem no lugar do terminal;
  - `Encerrar` chama `StopExternalTermOnly()`;
  - o terminal recebe o foco quando fica visível e selecionado.

  Criar a `AreaTerminais`, que empilha os `TerminalView` com `Visibility.Hidden` para os não selecionados. Verificar na tarefa 6.2
- [ ] 5.2 No `MainWindow.xaml`, pôr a faixa de abas entre a faixa de mensagem e o conteúdo da coluna do detalhe:
  - botão "Trabalho";
  - um item por terminal, com título de até 220 px e dica com o título completo, a marca "encerrada" e o botão "Fechar terminal <título>";
  - abaixo, a grade com o detalhe de hoje e a `AreaTerminais` em camadas, com a área `Hidden` quando "Trabalho" está à mostra;
  - os estilos no `Tema.xaml`, com foco visível e cores do sistema no alto contraste.

  Verificar que o app abre só com a aba "Trabalho" e o detalhe igual ao de hoje
- [ ] 5.3 Criar `PainelViewModel.Terminais.cs`:
  - implementa `ITerminais` com `Dispatcher.Invoke` para `AbasDeTerminal.Abrir`;
  - comandos de fechar aba (com `Dialogos.Confirmar` quando em execução, botão "Fechar terminal"), trocar de aba e mostrar "Trabalho";
  - clique e tecla na lista de trabalhos chamam "mostrar Trabalho", mesmo no item já selecionado;
  - `Retomar` mostra a aba existente quando a sessão está em execução, sem chamar o serviço.

  Apagar a `TerminaisWindow` e tirar do `App` o que a prova deixou. Verificar que `grep -rn "TerminaisWindow\|ProcessosComTerminalEmbutido" src` não encontra nada e que o app abre a sessão numa aba da janela principal
- [ ] 5.4 No `MainWindow.Closing`, quando houver terminal em execução, pedir a confirmação pelo `PainelViewModel`, com a contagem no plural certo (por exemplo, "2 terminais em execução serão encerrados") e o botão "Fechar o painel". Confirmada, encerrar todos; cancelada, manter a janela aberta. Verificar na tarefa 6.2
- [ ] 5.5 Implementar os atalhos pelo caminho registrado na tarefa 1.1:
  - Ctrl+Tab e Ctrl+Shift+Tab trocam de aba sempre;
  - Ctrl+N e Ctrl+F só valem com o foco fora do terminal;
  - o `KeyBinding` do Ctrl+N passa a obedecer à mesma condição.

  Verificar na tarefa 6.2
- [ ] 5.6 Completar copiar e colar no `TerminalView` conforme o registrado na tarefa 1.2 (Ctrl+C com seleção copia e sem seleção segue para o agente; Ctrl+V cola). Verificar na tarefa 6.2
- [ ] 5.7 No início do `App.OnStartup`, limpar as alças padrão de entrada, saída e erro (`SetStdHandle` com nulo), com um comentário de uma linha dizendo o porquê. Verificar iniciando o app por um shell com a saída redirecionada (`dotnet run --project src/DataPilot.Wpf ... | cat`) e abrindo uma sessão: o agente abre com TTY, sem "stdin is not a terminal"
- [ ] 5.8 Atualizar a documentação:
  - README: o item "Abrir e retomar com um clique" passa a falar do terminal no painel, e o Windows Terminal sai dos pré-requisitos;
  - `docs/PRD.md`: o terminal embutido sai de "Fora do escopo do MVP";
  - `docs/desenvolvimento.md`: saem as menções ao Windows Terminal.

  Verificar que `grep -rn "Windows Terminal" README.md docs` só encontra menções históricas

## 6. Verificação integrada

- [ ] 6.1 Rodar `dotnet build` (sem avisos novos), `dotnet test` e `openspec validate terminal-embutido --strict`, e verificar que os três passam
- [ ] 6.2 **[manual]** Percorrer os cenários dos specs da change no app:
  - Nova sessão do Claude e do Codex abrindo e focando a aba;
  - duas sessões novas do Codex em duas abas;
  - Retomar sessão em execução, que só mostra a aba;
  - Retomar sessão encerrada, que ocupa o lugar dela;
  - saída produzida em segundo plano;
  - maximizar a janela;
  - clique na lista voltando para "Trabalho", inclusive no item já selecionado;
  - Ctrl+Tab e Ctrl+Shift+Tab a partir do terminal;
  - Ctrl+N dentro do terminal indo para o agente;
  - copiar e colar;
  - fechar aba, confirmando e cancelando;
  - fechar o painel com 2 terminais;
  - aviso do `abrir.sh` legível numa aba encerrada (repositório removido);
  - Docker Desktop fechado, com a faixa de erro e nada registrado;
  - alto contraste.

  Verificar que cada item se comporta como o cenário diz
- [ ] 6.3 Com uma sessão aberta, conferir pela lista de processos (`Get-CimInstance Win32_Process -Filter "ParentProcessId=<pid do DataPilot>"`) que o `OpenConsole.exe` vem da pasta do app e que há um `docker.exe`. Depois de fechar a aba, conferir que o `docker.exe` sumiu
- [ ] 6.4 **[manual]** Publicar com `dotnet publish -c Release -r win-x64` e abrir uma sessão pelo app publicado. Verificar que o terminal abre e que o `OpenConsole.exe` em uso é o da pasta publicada

## Workflow follow-up

- Ao arquivar, ajustar à mão o Purpose de `openspec/specs/lancamento-de-sessao/spec.md`, que ainda cita "abas do Windows Terminal".
- Fora desta change: `padroes-de-interface` (F8) e `lista-de-sessoes` ("Ir para a próxima") descrevem o que saiu do código no commit `aa065b0`. Vale uma change própria para alinhar os specs.
- Arquivar a change depois da revisão.
