# Tasks

Regras de todo grupo:
- O grupo só termina com `dotnet build` sem avisos, `dotnet test DataPilot.slnx` verde e o app aberto com os dados de exemplo (`docs/desenvolvimento.md`, "Roteiro do design e da usabilidade") sem nenhuma linha `System.Windows.Data Error` na saída de depuração.
- Cada grupo é um commit; movimento puro de arquivo vai num commit separado das mudanças de código.
- Textos, nomes acessíveis, dicas e atalhos não mudam.
- Tarefas marcadas com **[manual]** são feitas pelo usuário, na área de trabalho do Windows.

## 1. Mensagem e leitura dos dados

- [x] 1.1 Criar `Painel/FaixaDeMensagem.cs` (decisão 7), expor como `Faixa` no `PainelViewModel` e trocar os usos nos `partial`, no `App.xaml.cs` e no `MainWindow.xaml`. Apagar `MostrarInformacao` e `MensagemEhErro`. Cobrir em `FaixaDeMensagemTests`: mostrar e fechar. Verificar com `grep -rn "MensagemEhErro\|MostrarInformacao" src` vazio e, com o arquivo de dados somente leitura, que arquivar um trabalho mostra a faixa de erro e o botão a fecha
- [x] 1.2 Criar `Painel/DadosDoPainel.cs` (decisão 2) com a leitura, `Iniciar`, `Receber`, `Recarregar`, `Concluir`, `Avisar`, `Mudou` e os avisos de indisponível, tirando-os do `PainelViewModel`. O painel expõe `Dados`, ouve `Mudou` em `Atualizar` (o `Aplicar` de hoje), e os bindings de `DadosDisponiveis`, `AvisoDados`, `PastaIndisponivel` e `Aviso` passam a usar `Dados`. Verificar que `PainelViewModelTests` passa sem mudar as asserções
- [x] 1.3 Cobrir em `DadosDoPainelTests`: arquivo ilegível deixa `Disponivel` falso com o aviso; `Concluir` com falha relê e mostra o erro; `Avisar` não relê o arquivo; um retrato com sessão vinculável dispara `Mudou` uma vez só, com a aba já apontando para a sessão nova. Verificar com `dotnet test --filter DadosDoPainel`
- [x] 1.4 Acrescentar ao `docs/arquitetura.md` as duas classes e reescrever "Um ciclo de leitura" com o caminho da decisão 2. Verificar que os nomes citados existem no código

## 2. Ações de sessão e linhas

- [x] 2.1 Levar para `AbasDeTerminal` os commands `Selecionar`, `MostrarPainel` e `FecharAba` e o `ConfirmarFechamento` (decisão 4), e ligar a `FaixaDeAbas.xaml` e o `MainWindow.xaml.cs` neles. Verificar que `AbasDeTerminalTests` passa sem mudança e que clicar na aba, fechar a aba e fechar o painel com um terminal aberto funcionam e perguntam como hoje
- [x] 2.2 Criar `Painel/LinhaDeSessao/AcoesDeSessao.cs` (decisão 3) com o conteúdo dos `partial` de `AbrirSessao` e `RemoverSessao` e a implementação de `ITerminais`, e apagar os `partial` de `AbrirSessao`, `RemoverSessao` e `Terminais`. Mover `SessaoItem` e `LancamentoItem` para `Painel/LinhaDeSessao`, recebendo `AcoesDeSessao`. Verificar com `grep -rln "partial class PainelViewModel" src/DataPilot.Wpf/Features` que restam `Configuracoes`, `Demanda` e `Repositorio`
- [x] 2.3 Transformar os modelos `LinhaSessao` e `LinhaLancamento` em `UserControl` em `Painel/LinhaDeSessao` (decisão 6), com o `MenuLancamento` e o handler do "Mais ações" na linha do lançamento, e levar `CartaoLinha` para o `Tema.xaml`. Verificar em Sessões e num card de trabalho: retomar e fechar, excluir com confirmação, "Mais ações" pelo botão e por Shift+F10 alinhado ao botão, e as linhas desabilitadas com o arquivo de dados ilegível
- [x] 2.4 Atualizar no `docs/arquitetura.md` as linhas de `AbrirSessao`, `RemoverSessao` e `Terminais` e acrescentar `Painel/LinhaDeSessao`. Verificar que nenhum `partial` apagado é citado

## 3. Seção Sessões

- [x] 3.1 Criar `Painel/Sessoes/SessoesViewModel.cs` a partir do `SessoesItem`, que sai, com `FiltroRotulo` (reaplicado sobre a última `EntradaSessoes`) e `MostrarAntigas` (chama `Dados.Avisar`). Cobrir em `SessoesViewModelTests`: o filtro casa e avisa quando nada casa, limpar o filtro traz todas, a quantidade não muda com o filtro, e mudar `MostrarAntigas` dispara `Mudou`. Verificar com `dotnet test --filter SessoesViewModel`
- [x] 3.2 Criar `Painel/Sessoes/SessoesView.xaml` com o bloco "Sessões" do `Detalhe.xaml`, o seu `FocarFiltro()` e o Esc do filtro. Verificar Ctrl+F, Esc, Ctrl+N, "Nova sessão" e "Mostrar antigas", e que a rolagem e o filtro continuam ao trocar de seção e voltar
- [x] 3.3 Acrescentar `Painel/Sessoes` ao `docs/arquitetura.md`. Verificar que `SessoesItem` não aparece em `src`, `tests` nem `docs`

## 4. Seção Trabalhos

- [x] 4.1 Criar `Painel/Trabalhos/TrabalhosViewModel.cs` com a lista, o filtro, `MostrarArquivadas`, o trabalho aberto, o progresso, a quantidade, o indicador de terminal e as ações dos `partial` de `Demanda` e `Repositorio`, que são apagados. Mover `DemandaItem` e `CardItem` para a pasta; o `CardItem` guarda a demanda e chama `AcoesDeSessao` na nova sessão. Verificar que `PainelViewModel.cs` não cita `DemandaItem`, `FiltroTexto` nem `LeitorTasks` fora da montagem
- [x] 4.2 Mover para `TrabalhosViewModelTests` os quatro testes de lista do `PainelViewModelTests` (releitura com filtro, trabalho editado, filtro sem resultado, trabalho aberto que sai da lista), com as mesmas asserções e sem o monitor nem a espera. Os dois de navegação ficam no painel. Verificar com `dotnet test --filter "TrabalhosViewModel|PainelViewModel"`
- [x] 4.3 Criar `Painel/Trabalhos/TrabalhosView.xaml` com a lista, o detalhe, os modelos e menus de trabalho e de repositório, `LarguraDoCard`, `Navegar_Click` e `FocarFiltro()`; o `Detalhe` fica só hospedando as telas e "Em breve" (decisão 5). Verificar com o mouse e o teclado: entrar e voltar sem perder o foco, criar um trabalho abre o detalhe dele, editar, arquivar, desarquivar e deletar pela lista e pelo detalhe, vincular e remover repositório, trocar a change, e duas colunas com a janela maximizada
- [x] 4.4 Atualizar no `docs/arquitetura.md` as linhas de `Demanda` e `Repositorio` e acrescentar `Painel/Trabalhos`. Verificar que a pasta `Painel/Itens` não existe mais no código nem no documento

## 5. Painel só com a janela

- [x] 5.1 Levar `AbrirConfiguracoes` para o `PainelViewModel.cs`, apagar o último `partial` e mover a `FaixaDeAbas` para `Painel`. Verificar que `grep -rn "DataPilot.Wpf.Painel" src/DataPilot.Wpf/Features` e `grep -rn "class PainelViewModel" src/DataPilot.Wpf/Features` não encontram nada
- [x] 5.2 Trocar no `docs/arquitetura.md` a seção "Um `partial` do `PainelViewModel` por funcionalidade" pela regra nova: a tela mora no painel, a ação e a regra na funcionalidade, dependência num sentido só, e como nasce uma seção (decisão 1). Ajustar "O molde: Configurações", que cita o `partial`. Verificar com `grep -n "partial" docs/arquitetura.md` que não sobra a regra antiga

## 6. Conferência geral

- [ ] 6.1 Percorrer com os dados de exemplo o "Roteiro do design e da usabilidade" inteiro, no tema escuro e no alto contraste, e comparar com a versão anterior à change
- [ ] 6.2 **[manual]** Com o container e dois terminais de verdade: abrir sessão nova em Sessões e num trabalho, retomar, retomar uma sessão não registrada, abrir um lançamento do Codex e ver a aba virar a da sessão depois da primeira mensagem, trocar de seção com terminais à mostra e fechar o painel. Nenhum processo `OpenConsole.exe` sobra
- [x] 6.3 Rodar `dotnet test DataPilot.slnx` e `openspec validate dividir-painel-por-secao --strict`

## 7. Ajustes da revisão

- [x] 7.1 Juntar `Lateral`, `FaixaDeAbas` e `Detalhe` à `MainWindow` (decisão 8). Verificar que os três não existem mais em `src` e, no app, o menu, a aba fixa, as abas de terminal, Ctrl+F e Ctrl+Tab, sem erro de binding
- [x] 7.2 Juntar `FaixaDeMensagem` ao `DadosDoPainel` (decisão 7), com o teste dela em `DadosDoPainelTests`. Verificar com `grep -rn "FaixaDeMensagem" src tests` vazio
- [x] 7.3 Guardar o retrato no começo do `Receber`, para uma falha no vínculo automático não impedir a tela de recarregar. Coberto em `DadosDoPainelTests`
- [x] 7.4 Levar a mensagem de erro para o painel de avisos, no topo da janela, com a cor de erro e o botão de fechar. Verificar no app a mensagem junto de um aviso, e que o botão a fecha

## Workflow follow-up

- Arquivar a change com `openspec-archive-change` depois da conferência manual.
