# Proposal

## Why

Hoje cada sessão aberta pelo painel vira uma aba numa janela separada do Windows Terminal. Com várias sessões, o usuário volta a procurar entre abas soltas, que é justamente o problema que o painel existe para resolver. Uma prova de conceito mostrou que dá para rodar o mesmo `docker exec` num terminal dentro do WPF, com o motor do próprio Windows Terminal e com fluidez equivalente. Esta change leva o terminal para dentro da janela principal, no lugar do detalhe do trabalho.

## What Changes

- **BREAKING:** o painel deixa de usar o Windows Terminal (`wt.exe`). Nova sessão, Retomar, Abrir lançamento e Retomar sessão não registrada abrem o agente num terminal dentro da janela principal. O Windows Terminal deixa de ser pré-requisito.
- **Área de terminais no lugar do detalhe.** A lista de trabalhos continua sempre visível à esquerda. À direita, uma faixa de abas tem a aba fixa "Trabalho", com o detalhe de hoje, e uma aba por terminal aberto, com o título já usado nas abas do Windows Terminal. Abrir uma sessão mostra a aba do terminal dela. Selecionar um item da lista volta para a aba "Trabalho".
- **Uma aba por sessão.** Retomar uma sessão cujo terminal já está aberto no painel mostra essa aba, sem abrir outro processo. Isso substitui o aviso de "sessão possivelmente aberta", que a especificação ainda descreve e o código já removeu.
- **Ciclo de vida dentro do WPF**, sem tmux por enquanto. Os terminais em abas ocultas continuam rodando. Quando o agente termina, a aba fica marcada como encerrada, com a última saída visível, até o usuário fechá-la. Fechar a aba de um terminal em execução pede confirmação e encerra o processo. Fechar o painel com terminais em execução pede confirmação e encerra todos.
- **Teclado.** Com o foco num terminal, as teclas vão para o agente, inclusive Ctrl+C, Ctrl+N, Ctrl+F e Esc. Ctrl+Tab e Ctrl+Shift+Tab continuam com o painel e trocam de aba. Copiar e colar funcionam no terminal.
- **Comando.** O painel passa a iniciar `docker exec --interactive --tty …` direto num pseudoconsole, sem `wt.exe` e sem shell. Os argumentos e o `abrir.sh` não mudam.
- **Dependências.** Entram, com versão exata, `EasyWindowsTerminalControl` (controle WPF, mantenedor individual, licença MIT), `CI.Microsoft.Terminal.Wpf` (repacote dos binários do Windows Terminal assinados pela Microsoft) e `Microsoft.Windows.Console.ConPTY` (pacote oficial da Microsoft, que traz o `OpenConsole.exe`). O app passa a ser só x64.
- **Prova de conceito removida.** A janela separada de terminais e o interceptador do `wt.exe`, usados na prova, saem do código.

## Capabilities

### New Capabilities

- `terminais-do-painel`: a área de terminais da janela principal, com a aba "Trabalho" e as abas de terminal, os terminais em segundo plano, o fim do processo, o fechamento de abas e do painel, uma aba por sessão, copiar e colar, e as cores do terminal.

### Modified Capabilities

- `lancamento-de-sessao`: Nova sessão, Retomada e Falha ao iniciar passam a falar do terminal do painel, e não do Windows Terminal. A composição do comando perde os argumentos do `wt.exe` e passa a exigir argumentos sem espaço nem aspas. Sai o aviso de sessão possivelmente aberta, substituído pela regra de uma aba por sessão.
- `padroes-de-interface`: o requisito de teclado passa a dizer quais atalhos valem com o foco num terminal.

## Impact

- **Código (WPF):**
  - `Features/AbrirSessao`: `ComandoTerminal` (sem `wt.exe`, com título e identificador da sessão), `Terminal` (abre pela área de terminais), `Processos` (`IProcessos` perde o `Iniciar`), `AbrirSessaoService`, `PainelViewModel.AbrirSessao` (uma aba por sessão);
  - nova fatia `Features/Terminais`: estado das abas no `PainelViewModel`, a área de terminais e o controle de cada terminal;
  - `Features/Painel/MainWindow.xaml(.cs)`: faixa de abas no lugar do detalhe, atalhos e confirmação ao fechar;
  - `App.xaml.cs`: limpa as alças padrão de entrada e saída herdadas, para o terminal não herdar uma saída redirecionada;
  - removidos: `TerminaisWindow.xaml(.cs)` e `ProcessosComTerminalEmbutido.cs`, da prova de conceito.
- **Projeto:** `DataPilot.Wpf.csproj` com os três pacotes em versão exata, o `OpenConsole.exe` copiado para junto do `conpty.dll` (com e sem RuntimeIdentifier) e `PlatformTarget` x64. Os testes passam a rodar em x64.
- **Testes:** ajustados os de `ComandoTerminal`, `Terminal`, `AbrirSessaoService`, título da aba e container, que hoje conferem os argumentos do `wt.exe`. Entram testes para a regra de uma aba por sessão e para a falha ao abrir o terminal.
- **Documentação:** README, `docs/PRD.md` (o terminal embutido sai de "Fora do escopo") e `docs/desenvolvimento.md` deixam de citar o Windows Terminal.
- **Fora do escopo:** tmux e sessões que sobrevivem ao fechamento do painel; status colorido nas abas; tema do terminal configurável; o que acontece com o processo do agente dentro do container quando o `docker exec` é encerrado, que já é assim hoje ao fechar uma aba do Windows Terminal.
