# Design

## Context

A motivação está em proposal.md. Estado atual e restrições que guiam o desenho:

- **Fluxo de abertura.** O `PainelViewModel` chama o `AbrirSessaoService` dentro de `Task.Run`. O serviço registra a sessão no arquivo de dados, monta o `ComandoTerminal` e chama `Terminal.Abrir`. Esse método verifica o Docker e o container (`PrepararContainer`) e dispara `wt.exe` por `IProcessos.Iniciar`. Se `Terminal.Abrir` falhar, o serviço desfaz o registro. Esse desfazer continua valendo.
- **Status das sessões.** Vem dos hooks dentro do container, que gravam na pasta de status. Não depende de quem hospeda o terminal, e esta change não mexe nisso.
- **Prova de conceito.** Rodou `docker exec -it` dentro do WPF com o `EasyTerminalControl`, numa janela separada com abas. O usuário achou a fluidez equivalente à do Windows Terminal. Ela confirmou três coisas que este desenho usa:
  - o `TabControl` do WPF descarrega o conteúdo da aba oculta, e isso derruba a janela nativa do terminal;
  - o pacote do controle não traz o `OpenConsole.exe`, e sem ele o `conpty.dll` cai no console do Windows 10, mais antigo;
  - com as alças padrão de entrada e saída redirecionadas no processo do painel, o `docker` herda essas alças em vez do pseudoconsole e falha com "stdin is not a terminal".
- **Código do controle**, lido no commit `0741a4b`, de onde saiu a versão 1.0.38:
  - o próprio controle inicia o processo ao ser carregado, num `Task.Run` sem observação;
  - `TermPTY.Start` bloqueia até o processo terminar;
  - a saída lida antes de a tela se conectar ao `TermPTY` é descartada;
  - ao fim do processo, ele escreve "Session Terminated" no terminal;
  - `StopExternalTermOnly()` encerra o processo.
- **Testes.** O `PainelViewModel` não tem testes de unidade, porque abre diálogos pela classe estática `Dialogos` (decisão da change `fatias-por-funcionalidade`). Regra nova que precise de teste fica fora dele.

## Goals / Non-Goals

**Goals:**
- Trocar o Windows Terminal pelo terminal no painel sem mudar o `abrir.sh`, os argumentos do `docker exec`, o arquivo de dados nem o status.
- Manter a verificação do ambiente e o desfazer do registro quando a abertura falha antes de o terminal existir.
- Deixar a regra das abas (abrir, uma por sessão, fechar, trocar) num tipo sem controle WPF, coberto por testes de unidade.
- Usar o mínimo da biblioteca de terceiros: só o controle e os pontos públicos `ConPTYTerm`, `TermReady`, `Process` e `StopExternalTermOnly`.

**Non-Goals:**
- tmux, ou sessões que sobrevivem ao fechamento do painel.
- Status colorido nas abas, tema do terminal configurável, renomear ou reordenar abas.
- Trazer o código do `EasyWindowsTerminalControl` para o repositório. O usuário escolheu o pacote com versão fixada.
- Traduzir o "Session Terminated" que a biblioteca escreve no fim do processo.
- Mudar o que acontece com o processo do agente dentro do container quando o `docker exec` termina. Hoje, ao fechar uma aba do Windows Terminal, é igual.

## Decisions

### 1. Controle: o motor do Windows Terminal, pelo `EasyWindowsTerminalControl`

O controle WPF hospeda o `TerminalControl` da Microsoft, o mesmo motor de renderização do Windows Terminal, e liga esse controle a um pseudoconsole (ConPTY).

Alternativas consideradas:
- **WebView2 com xterm.js e uma biblioteca de PTY.** É fluido (é o que o VS Code usa), mas traz mais peças: a ponte JS, os arquivos web e uma biblioteca de PTY à parte.
- **Pôr a janela do `wt.exe` dentro do WPF (`SetParent`).** Rejeitada: foco, DPI e redimensionamento quebram.
- **Emulador próprio.** Rejeitado: Claude Code e Codex são TUIs pesadas.

### 2. Dependências: versão exata, lock file e revisão de segurança registrada

| Pacote | Versão | Quem publica | O que foi verificado |
|---|---|---|---|
| `Microsoft.Windows.Console.ConPTY` | `[1.25.261109001]` (estável mais recente) | Microsoft (dono verificado, prefixo reservado) | Pacote assinado pela Microsoft. `conpty.dll` e `OpenConsole.exe` com Authenticode válido da Microsoft. |
| `CI.Microsoft.Terminal.Wpf` | `[1.25.260303002]` | conta individual `CI2NugetRepackageTeam`, não verificada | Pacote só com a assinatura do NuGet.org. Os dois binários (`Microsoft.Terminal.Wpf.dll` e `Microsoft.Terminal.Control.dll`) têm Authenticode válido da Microsoft, do Windows Terminal 1.25 Preview. O nuspec aponta o commit `9ae724a` do `microsoft/terminal`. O pacote não tem scripts de build. |
| `EasyWindowsTerminalControl` | `[1.0.38]` | mantenedor individual `MitchCapper`, não verificado (41 estrelas, cerca de 14 mil downloads) | DLL sem assinatura, publicada à mão; o CI do repositório só gera artefatos. O nuspec aponta o commit público `0741a4b`. A varredura estática não achou rede, registro, carga dinâmica nem conteúdo em Base64. Os P/Invoke são só de ConPTY e processo. A única E/S de arquivo é o log opcional, que fica desligado. O arquivo LICENSE do repositório é uma página HTML com o MIT da Microsoft; o nuspec declara MIT. |

Ao revisar, nenhuma das três versões tinha vulnerabilidade conhecida, e nenhuma estava descontinuada.

Como fica no projeto:
- As três entram como referência direta, com versão exata (`[x]`), para que o NuGet não resolva outra versão por dependência.
- O `DataPilot.Wpf` passa a usar lock file (`RestorePackagesWithLockFile`), que fixa o hash de cada pacote.
- O ConPTY sobe da 1.24, que o controle puxaria, para a 1.25 estável, porque as correções do console chegam por esse pacote oficial.

Atualizar qualquer uma delas exige refazer a revisão:
- conferir o Authenticode dos binários nativos;
- ler a diferença do código do `EasyWindowsTerminalControl` entre os dois commits;
- rodar a varredura de referências.

O passo a passo fica em `docs/desenvolvimento.md`.

Alternativa considerada: trazer o código do controle para o repositório (cerca de 40 KB de C#), o que eliminaria o único binário sem assinatura. Ficou de fora por escolha do usuário. Continua sendo a saída se o pacote for abandonado.

### 3. Só x64, com o `OpenConsole.exe` junto do `conpty.dll`

A DLL do controle é marcada como AMD64. Por isso, o app e o projeto de testes passam a ter `PlatformTarget` x64.

O `OpenConsole.exe` está na pasta `build/` do pacote do ConPTY, que o controle exclui. Um item do `.csproj` copia esse arquivo para a pasta do `conpty.dll`:
- sem RuntimeIdentifier, `runtimes\win-x64\native\`;
- com `-r win-x64`, a raiz da saída.

Alternativa considerada: depender do `conpty.dll` cair no console do Windows. Rejeitada: o console do Windows 10 é mais antigo e não é o que o Windows Terminal usa.

### 4. Faixa de abas feita de botões, e terminais empilhados

A coluna do detalhe passa a ter, de cima para baixo:
- a faixa de mensagem, que já existe;
- a faixa de abas;
- uma grade com duas camadas: o detalhe de hoje e a área de terminais.

A faixa de abas tem um botão fixo "Trabalho" e um item por terminal. Cada item mostra o título, com corte e dica com o título completo, a marca de encerrado e o botão de fechar. Os nomes acessíveis são "Trabalho" e "Fechar terminal <título>".

A área de terminais empilha todos os terminais. Só o da aba selecionada fica visível. Os demais ficam com `Visibility.Hidden`, não com `Collapsed`. Quando a aba "Trabalho" está à mostra, a área inteira fica `Hidden`. Assim nenhum terminal sai da árvore visual nem muda de tamanho, e o agente não redesenha a tela ao trocar de aba.

Alternativa considerada: `TabControl`. Rejeitada: ele descarrega o conteúdo da aba oculta, e isso derruba o terminal (visto na prova). Além disso, não mistura a aba fixa com a coleção de terminais sem `CompositeCollection`.

Limite de "airspace": nada do WPF pode ficar sobre o terminal. A faixa de mensagem e a de abas ficam acima dele. Diálogos, menus de contexto e dicas são janelas próprias e aparecem por cima normalmente.

### 5. Regra das abas num tipo sem controle WPF

`Features/Terminais/AbasDeTerminal` guarda a coleção de `TerminalAberto` e a seleção. Ela roda na thread da interface. `TerminalAberto` tem:
- título;
- identificador da sessão, quando houver;
- linha de comando;
- estado: iniciando, em execução, encerrado ou não iniciou;
- se está selecionado.

`AbasDeTerminal` concentra as regras dos specs:
- abrir e selecionar;
- aba encerrada da mesma sessão dando lugar à nova, na mesma posição;
- localizar o terminal em execução de uma sessão;
- fechar e selecionar a aba à esquerda;
- seguinte e anterior, voltando ao início;
- mostrar "Trabalho".

Esse tipo tem testes de unidade.

O `PainelViewModel` ganha a partial `PainelViewModel.Terminais.cs`, com:
- a instância de `AbasDeTerminal`;
- os comandos de fechar aba (com a confirmação por `Dialogos`), trocar de aba e mostrar "Trabalho";
- a confirmação de fechamento da janela.

A seleção de um item da lista chama "mostrar Trabalho", mesmo quando o item já estava selecionado. Por isso, a chamada fica no clique e na tecla da lista, e não só na mudança de `DemandaSelecionada`.

### 6. Abertura: `ITerminais` no lugar de `IProcessos.Iniciar`

- **`ComandoTerminal`** passa a ter `docker` como executável e os argumentos a partir de `exec`, além do `Titulo` e do `SessaoId`. Saem `ExecutavelTerminal` e `JanelaTerminal`.
  - `Montar` passa a recusar argumento com espaço em branco ou aspas, como já recusa os outros valores inválidos. Isso acontece dentro da edição do arquivo de dados, então nada é gravado.
  - `LinhaDeComando` junta os argumentos com espaço. É seguro porque nenhum deles tem espaço ou aspas.
  - O título mantém a troca de `;` por `,`, que está no spec.
  - O `--caminho` continua em Base64, porque esse é o contrato do `abrir.sh`.
- **`IProcessos`** perde o `Iniciar`, que só o `Terminal` usava. Entra `ITerminais.Abrir(ComandoTerminal)`.
  - `Terminal.Abrir` verifica o ambiente, chama `ITerminais.Abrir` e converte exceção em `Resultado.Falha`. O desfazer do registro continua no serviço, como hoje.
- **O `PainelViewModel` implementa `ITerminais`.** Como o serviço roda em `Task.Run`, ele passa a chamada para a thread da interface (`Dispatcher.Invoke`) e chama `AbasDeTerminal.Abrir`. O `Invoke` é síncrono, então uma falha ao criar a aba volta ao serviço.
- **Uma aba por sessão.** O `PainelViewModel.Retomar` procura o terminal em execução da sessão antes de chamar o serviço. Se achar, só seleciona a aba: não verifica o Docker, não grava nada e não inicia processo. Sessões novas do Codex e lançamentos não têm identificador e sempre abrem uma aba.

Alternativa considerada: o serviço devolver o comando e o `ViewModel` abrir a aba depois. Rejeitada: isso tiraria do serviço o desfazer do registro quando a abertura falha.

### 7. Ciclo de vida: o controle inicia o processo, e o painel observa

Cada `TerminalAberto` é mostrado por um `TerminalView` (UserControl com o `EasyTerminalControl`). O ciclo de vida fica no code-behind dele, porque depende do controle nativo:

- **Início.** O próprio controle inicia o processo ao ser carregado, com a `StartupCommandLine`, como na prova. O painel não inicia o `TermPTY` por conta própria, porque a saída anterior à conexão da tela seria perdida, inclusive os avisos do `abrir.sh`.
- **Em execução.** No `TermReady`, o estado passa a "em execução", e uma tarefa em segundo plano espera o fim do processo (`ConPTYTerm.Process.WaitForExit`).
- **Encerrado.** Quando o processo termina, o estado passa a "encerrado" e o controle fica só leitura.
- **Não iniciou.** Sem `TermReady` em 15 segundos, o estado passa a "não iniciou", e o terminal dá lugar a uma mensagem do WPF dizendo que o terminal não iniciou e o que conferir. Nada do WPF pode ficar sobre o terminal (airspace), por isso é troca, e não sobreposição.
- **Foco.** Ao ficar visível e selecionado, o terminal recebe o foco.
- **Fechar.** Fechar uma aba ou o painel chama `TerminalAberto.Encerrar()`. O `TerminalView` responde com `ConPTYTerm.StopExternalTermOnly()`.
- **Fechar a janela.** O `MainWindow.Closing` pede a confirmação ao `PainelViewModel` quando há terminal em execução. Confirmada, encerra todos.
- **Liberar a memória.** A biblioteca não libera nada sozinha, e o painel completa:
  - depois do fim do processo, fecha a entrada (`CloseStdinToApp`) e o pseudoconsole (`ITerminalConnection.Close`). Sem isso, a leitura da saída espera o `OpenConsole.exe` e ele espera o pseudoconsole fechar, e os dois ficam vivos. Com o pseudoconsole fechado, a biblioteca escreve "Session Terminated" ao fim da saída;
  - ao sair da tela uma aba fechada, desliga o controle do `TermPTY` (`DisconnectConPTYTerm`) e descarta o `HwndHost` do terminal, porque o WPF não destrói a janela nativa sozinho.

  Medido abrindo e fechando 50 terminais em 10 rodadas: a memória privada fica estável depois da primeira (de 160 a 175 MB, contra 182 a 461 MB antes), não sobra `OpenConsole.exe` e as janelas voltam ao número inicial. Sobram cerca de 6 alças e menos de um objeto de janela por terminal fechado, que a biblioteca segura (o tratador de fechamento do console que ela registra e nunca remove). A última saída do processo continua na tela depois do fechamento do pseudoconsole.

Alternativas consideradas:
- Iniciar o `TermPTY` pelo painel para observar a falha de início. Rejeitada pela perda de saída.
- Verificar `HasExited` de tempos em tempos. Rejeitada: esperar em segundo plano é mais simples e não atrasa.

### 8. Teclado num ponto só

O `MainWindow.OnPreviewKeyDown`, que já trata o Ctrl+F, passa a tratar todos os atalhos:
- Ctrl+Tab e Ctrl+Shift+Tab sempre;
- Ctrl+N e Ctrl+F só quando o foco não está num terminal.

O F8 e o "Ir para a próxima", que `padroes-de-interface` e `lista-de-sessoes` ainda descrevem, saíram do código no commit `aa065b0`. Esta change não os traz de volta.

O `KeyBinding` do Ctrl+N vem para esse mesmo ponto, para obedecer à mesma condição. Dentro do terminal, Tab e as setas ficam com o agente (`InputCapture` do controle).

**Verificado** (tarefa 4.4): vale o caminho do `OnPreviewKeyDown`. Com o foco na janela nativa do terminal, Ctrl+Tab, Ctrl+Shift+Tab, Ctrl+N e Ctrl+F chegam a ele, e marcar a tecla como tratada impede que ela chegue ao agente. Para saber se o foco está num terminal, vale a origem do evento estar dentro da `AreaTerminais`, porque o WPF não aponta elemento com foco enquanto a janela nativa o tem. Conferido num programa de teste que manda as teclas à janela nativa e lê o que chega ao container. A alternativa de reconhecer as teclas no fluxo de entrada do terminal não foi necessária.

### 9. Copiar e colar com o que o controle oferece, completado onde faltar

Verificado na tarefa 4.5, no app (o usuário viu que copiar funciona e colar não) e num programa de teste que manda mouse e teclas à janela nativa e confere o que chega ao container:

| Comportamento do requisito | O que o controle já faz | O que o painel completa |
|---|---|---|
| Selecionar com o mouse e copiar com Ctrl+C | Seleciona; o botão direito copia a seleção. O Ctrl+C vai para o agente mesmo com seleção. | O `TerminalView` trata o Ctrl+C: com `GetSelectedText()` não vazio, copia e marca a tecla como tratada. |
| Sem seleção, Ctrl+C vai para o agente | Faz. | Nada: sem seleção, a tecla segue. |
| Colar com Ctrl+V | Não cola: manda a tecla ao agente. | O `TerminalView` trata o Ctrl+V e entrega o texto a `ITerminalConnection.WriteInput`, o mesmo caminho do botão direito. Sem texto na área de transferência, a tecla segue. |
| Colar com o botão direito, como uma colagem | Cola o texto cru, sem as marcas de colagem (modo 2004), e cada quebra de linha chega como Enter. | `Colagem` acompanha na saída se o programa ligou o modo 2004 e, no fluxo de entrada, põe o texto colado entre as marcas, sem os caracteres ESC. Vale para o botão direito e o Ctrl+V. |

Para isso, além dos pontos da biblioteca citados nas decisões anteriores, o painel usa `InterceptInputToTermApp`, `InterceptOutputToUITerminal`, `ITerminalConnection.WriteInput` e `TerminalControl.GetSelectedText`. Uma atualização das dependências precisa conferir também esses.

A entrada é tratada como colagem quando tem mais de um caractere e não começa por ESC, porque as teclas chegam como sequências iniciadas por ESC.

### 10. Alças padrão limpas na inicialização

No início do `App.OnStartup`, o painel limpa as três alças padrão (`SetStdHandle` de entrada, saída e erro com nulo). Com isso, o processo do terminal herda o pseudoconsole mesmo quando o painel foi iniciado com a saída redirecionada, como por um script ou pelo `dotnet run` num terminal que captura a saída. Testado na prova: iniciada por um shell com saída redirecionada e com as alças limpas, ela abriu o `docker exec` com TTY (`/dev/pts/1`).

O painel é WinExe e não escreve no console, então nada se perde.

Alternativa considerada: uma fábrica de processo própria, com `STARTF_USESTDHANDLES`. Exigiria iniciar o `TermPTY` pelo painel, o que foi rejeitado na decisão 7.

### 11. A prova de conceito já saiu

A janela separada e o interceptador do `wt.exe` foram removidos antes da change, e o `App` voltou a usar `new Processos()`. O que a prova ensinou está no Contexto. O item do `OpenConsole.exe` no `.csproj` é criado do zero como na decisão 3.

## Risks / Trade-offs

- **API beta de pacotes não oficiais pode mudar ou parar de ser atualizada.** → Versões exatas e lock file. O desenho usa só quatro pontos públicos da biblioteca. O código dela é pequeno o bastante para entrar no repositório se for preciso.
- **O motor do Windows Terminal é atualizado raramente nesse repacote.** Houve duas versões em cerca de um ano, então uma correção da Microsoft no renderizador pode demorar a chegar. → Acompanhar as versões. Os binários continuam conferidos pela assinatura da Microsoft a cada atualização. O conteúdo exibido vem dos agentes no container do próprio usuário.
- **Ctrl+Tab e Ctrl+Shift+Tab podem não chegar ao WPF com o foco no terminal.** → É a tarefa 4.4, antes de implementar os atalhos. A alternativa da decisão 8 está pronta.
- **Copiar e colar pode não existir no controle.** → É a tarefa 4.5. Se faltar, entra a complementação da decisão 9.
- **Falha de início sem mensagem própria da biblioteca.** A exceção fica no `Task.Run` interno do controle. → O tempo limite de 15 segundos sem `TermReady` mostra a mensagem. Como a verificação do ambiente roda antes, a falha de início é rara.
- **Fechar o painel encerra todos os agentes.** → É o que foi decidido sem tmux. Por isso há confirmação com a contagem. A conversa pode ser retomada.
- **"Session Terminated", em inglês, aparece no terminal ao fim do processo.** → O título da aba diz "encerrada", em português. Tirar o texto exigiria alterar a biblioteca.
- **O app deixa de rodar em x86 e ARM64 nativo.** → A máquina-alvo é x64.
- **Uma sessão aberta no Windows Terminal antes da atualização pode ser retomada de novo no painel.** → É o mesmo comportamento de hoje, sem confirmação. Vale só na transição.

## Migration Plan

1. Não há migração de dados: o arquivo de dados, o status e o container continuam iguais.
2. Quem atualizar com abas abertas no Windows Terminal pode continuar usando essas abas. Dali em diante, o painel abre tudo dentro dele.
3. O Windows Terminal deixa de ser pré-requisito. O README e o PRD passam a dizer isso.
4. Para voltar atrás, basta reverter o commit da change. O `ComandoTerminal` volta aos argumentos do `wt.exe`, e o Windows Terminal volta a ser usado.

## Open Questions

- **Se a 1.25 estável do ConPTY se comportar pior que a 1.24 usada na prova,** voltar para a 1.24. A troca é só de versão no `.csproj` e não muda specs nem tarefas.
- **Largura máxima do título na aba.** Começar com 220 px e ajustar na verificação manual.
