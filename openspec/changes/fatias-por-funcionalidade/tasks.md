# Tasks

Regras de todo grupo:
- O grupo só termina com `dotnet build` sem avisos novos, `dotnet test` verde e o app abrindo com `--dados`, `--pasta-status` e `--raiz-fontes` apontando para cópias de teste.
- Cada grupo é um branch e um PR, com os movimentos de arquivo puros num commit separado das mudanças de código.
- Tarefas marcadas com **[manual]** são feitas pelo usuário, na área de trabalho do Windows.
- Ao mover testes, as asserções sobre o JSON gravado, os argumentos do processo e os textos não mudam.

## 1. Fundação

- [x] 1.1 Renomear `tests/DataPilot.Core.Tests` para `tests/DataPilot.Tests`, em `net10.0-windows` com `UseWPF`, referenciando o Core e o WPF. Atualizar o `DataPilot.slnx`, adicionar `InternalsVisibleTo Include="DataPilot.Tests"` no Core e no WPF e trocar o namespace raiz dos testes. Verificar que `dotnet test` lista o mesmo número de testes de antes
- [x] 1.2 Criar `Resultado` e `Resultado<T>` em `src/DataPilot.Core/Models` (`Falha` exige mensagem não vazia). Trocar `ResultadoOperacao` por `Resultado` (o `.Id` da criação vira `Resultado<string>`) e `ResultadoPasta` por `Resultado<string>`. Tirar do `MainViewModel` os `?? "Não foi possível..."`. Adicionar um teste de que `Falha("")` lança exceção. Verificar que `grep -rn "ResultadoOperacao\|ResultadoPasta\|Não foi possível .*??" src` não encontra nada e que `dotnet test` passa
- [x] 1.3 Renomear `DadosPainel` para `ArquivoDeDados` (arquivos `partial` inclusive) e criar `Editar()`, que devolve uma `Edicao : IDisposable`:
  - `Enter` da trava no construtor e `Exit` no `Dispose`;
  - `Ok`, `Erro` e `Raiz`;
  - `Gravar()` atômico, com IOException virando `Falha` e um segundo `Gravar` lançando exceção;
  - os ajudantes de nós compartilhados da decisão 4.

  Reescrever todos os métodos de operação sobre a `Edicao` e apagar `Alterar`. Adicionar testes de que o arquivo ilegível não é gravado, sair sem `Gravar` não grava nada, o campo desconhecido é preservado, a IOException vira `Falha` e o segundo `Gravar` lança. Verificar que `grep -rn "Alterar(" src` não encontra nada e que os testes de `Persistence` passam sem mudar as asserções
- [x] 1.4 Trocar `IInteracao` e `InteracaoJanelas` pela classe estática `src/DataPilot.Wpf/Compartilhado/Dialogos.cs` (`Confirmar`, `EscolherPasta`, `EscolherRepositorio`, `Mostrar`), mantendo os records de escolha no mesmo arquivo até a fase de cada um. Verificar que `grep -rn "IInteracao\|InteracaoJanelas" src` não encontra nada e que o app abre os diálogos
- [x] 1.5 Mover os arquivos, como commit puro de movimento:
  - renomear `MainViewModel` para `PainelViewModel`;
  - mover `MainWindow`, `PainelViewModel`, os `*Item` e `Sinal` para `src/DataPilot.Wpf/Features/Painel` (os itens em `Itens/`);
  - mover `SincronizacaoColecao`, `TodosVerdadeiros`, `ConfirmacaoWindow` e `Tema.xaml` para `src/DataPilot.Wpf/Compartilhado`, ajustando o caminho do recurso no `App.xaml`.

  O namespace segue a pasta. Verificar que `dotnet build` passa e que o app abre com o tema aplicado
- [x] 1.6 Criar o handler global em `App.xaml.cs` (`DispatcherUnhandledException`): ele mostra o erro na faixa do painel (`MostrarErro`), chama `Recarregar` e marca `Handled = true`. A mensagem diz o que aconteceu e que o painel foi recarregado, seguindo as regras de texto de `padroes-de-interface`. Verificar com `dotnet build`
- [x] 1.7 **[manual]** Pôr uma exceção provisória num command síncrono ("Excluir") e noutro assíncrono ("Retomar") e conferir que a faixa aparece, o painel continua aberto e a lista é recarregada. Depois, retirar a exceção e conferir com `git diff` que ela não ficou no código
- [x] 1.8 Acrescentar ao `docs/arquitetura.md` a seção "Organização por funcionalidade", com a regra de onde cada código mora, o `partial` por funcionalidade, a edição com `using`, o padrão de erro e os dois níveis de validação. Verificar que os nomes citados existem no código

## 2. Piloto: Configurações

- [x] 2.1 Criar `Compartilhado/DialogoViewModel` (herda de `ObservableValidator`, com `ErroGeral` e o evento `Concluido`). Fazer o handler global mostrar o erro no `ErroGeral` quando o `DataContext` da janela ativa for um `DialogoViewModel`, e na faixa do painel nos demais casos. Verificar com `dotnet build`
- [x] 2.2 Criar `Features/Configuracoes/ConfiguracoesService.Salvar`, movendo `SalvarConfiguracoes` do `partial` do `ArquivoDeDados`: revalida o container e grava pela `Edicao`. A leitura (`ExtrairConfiguracoes`) fica no `ArquivoDeDados`. Mover `ConfiguracoesTests` para `Features/Configuracoes` chamando o Service. Verificar que os testes passam com as mesmas asserções e que `grep -rn "SalvarConfiguracoes" src` não encontra nada
- [x] 2.3 Criar `ConfiguracoesViewModel` (container com `[CustomValidation]` sobre `ValidadorEntrada.ContainerValido`, `Salvar` seguindo o roteiro da decisão 3, e `PodeSalvar` falso com a mensagem quando o arquivo está ilegível). Mover `ConfiguracoesWindow` para `Features/Configuracoes`, com bindings, o `TextBlock` de erro ligado a `(Validation.Errors)/ErrorContent` e o code-behind só com `DataContext`, foco e `Concluido`. Adicionar testes do VM: container inválido deixa `HasErrors` verdadeiro e o arquivo intocado; container válido grava e dispara `Concluido`. Verificar com `dotnet test`
- [x] 2.4 Criar `Features/Configuracoes/PainelViewModel.Configuracoes.cs` com `[RelayCommand] AbrirConfiguracoes` e trocar o `Click` do botão de configurações por `Command`. Verificar que `grep -rn "Configuracoes_Click\|AbrirConfiguracoes" src` só aparece no `partial` e no XAML
- [x] 2.5 **[manual]** Conferir o diálogo de configurações:
  - container inválido + Enter: o erro aparece abaixo do campo e o texto digitado fica;
  - container válido: grava e fecha;
  - arquivo de dados ilegível: o botão fica desabilitado e a mensagem aparece;
  - Esc cancela.

  Revisar o molde com o usuário antes do grupo 3
- [x] 2.6 Atualizar o `docs/arquitetura.md` com Configurações como exemplo do molde (os quatro arquivos e o caminho de um clique). Verificar que os caminhos citados existem

## 3. Demanda

- [x] 3.1 Criar `Features/Demanda/DemandaService` com `Criar` (devolve `Resultado<string>`), `Editar`, `Arquivar` e `Desarquivar`, movendo o `partial` de demandas do `ArquivoDeDados`. As regras que hoje estão no `MainViewModel` ("Sessões" não pode ser arquivada, "o trabalho já está arquivado") passam para o Service, e o título é revalidado. Mover os testes de demanda de `DadosPainelTests` para `Features/Demanda` chamando o Service. Verificar que passam com as mesmas asserções e que o `partial` de demandas não existe mais
- [x] 3.2 Apagar `CriarDemandaComId` do código de produção e fazer o apoio de teste `CriarDemanda(id, ...)` montar o cenário pela `Edicao`. Verificar que `grep -rn "CriarDemandaComId" src` não encontra nada e que `dotnet test` passa
- [x] 3.3 Criar `DemandaViewModel` (título validado com `ValidadorEntrada.TituloValido`, `Salvar` pelo roteiro) e mover `DemandaWindow` para `Features/Demanda`, com o code-behind só com foco e `Concluido`. Adicionar testes do VM: título vazio ou longo deixa `HasErrors` verdadeiro sem gravar; título válido cria e expõe o id criado. Verificar com `dotnet test`
- [x] 3.4 Criar `Features/Demanda/PainelViewModel.Demanda.cs` com os commands `NovaDemanda` (botão e Ctrl+N por `KeyBinding`, selecionando a demanda criada pelo id), `EditarDemanda`, `ArquivarDemanda` (confirma se há sessão em andamento) e `DesarquivarDemanda`, tirando-os do `PainelViewModel.cs` e do code-behind. Verificar que `grep -rn "NovaDemanda_Click\|Key.N" src/DataPilot.Wpf` não encontra nada e que `dotnet build` passa
- [x] 3.5 **[manual]** Criar um trabalho pelo botão e pelo Ctrl+N; editar com título inválido (o erro aparece junto do campo) e válido; arquivar com e sem sessão em andamento; tentar arquivar "Sessões"; desarquivar. Comparar com o `main`
- [x] 3.6 Atualizar o mapa de pastas do `docs/arquitetura.md` com `Features/Demanda`. Verificar que os caminhos citados existem

## 4. Repositório

- [x] 4.1 Criar `Features/Repositorio/RepositorioService` com `Vincular`, `TrocarChange` e `Remover`, movendo o `partial` de repositórios do `ArquivoDeDados` e revalidando a pasta e a change. Mover `ChangeNoRepositorioTests` e os testes de repositório de `DadosPainelTests` chamando o Service. Verificar que passam com as mesmas asserções e que o `partial` de repositórios não existe mais
- [x] 4.2 Mover `ChangesDoRepositorio` e os testes dele para `Features/Repositorio`. Verificar com `dotnet test`
- [x] 4.3 Criar `VincularRepositorioViewModel` com a lógica que hoje está no code-behind:
  - escolher a pasta por `Dialogos.EscolherPasta` e `EscolhaDePasta.Validar`, com o erro junto do campo;
  - listar as changes, com "Nenhuma" e a change atual mantida;
  - o `Salvar` pelo roteiro.

  O code-behind de `VincularRepositorioWindow` fica só com o foco e o `Loaded`, que aciona a escolha de pasta e fecha se o usuário cancelar. Adicionar testes do VM sobre a lista de changes (change atual fora da lista entra no topo, "Nenhuma" no fim), usando uma pasta temporária. Verificar com `dotnet test`
- [x] 4.4 Criar `Features/Repositorio/PainelViewModel.Repositorio.cs` com `VincularRepositorio`, `TrocarChange` e `RemoverRepositorio` (com o texto de confirmação de hoje). Verificar que esses métodos não existem mais no `PainelViewModel.cs` e que `dotnet build` passa
- [x] 4.5 **[manual]** Vincular uma pasta da raiz e uma fora dela dentro de `C:\openspec\ERP`; tentar uma pasta fora dos locais do container e uma junção (o erro aparece junto do campo); trocar a change e escolher "Nenhuma"; remover um repositório com sessões (com confirmação). Comparar com o `main`
- [x] 4.6 Atualizar o mapa de pastas do `docs/arquitetura.md` com `Features/Repositorio`. Verificar que os caminhos citados existem

## 5. Sessões

- [x] 5.1 Criar `Features/AbrirSessao/Processos.cs` (`IProcessos` com `Executar` e `Iniciar`, e a classe `Processos`) e `Terminal.cs` (confere e inicia o container e abre o wt, devolvendo `Resultado` com as mensagens de hoje). Nos testes, criar `ProcessosFalso`, que substitui `DisparadorFalso` e o `ExecutorFalso`, e reescrever `ContainerTests` sobre o `Terminal` com os mesmos cenários e mensagens. Verificar com `dotnet test`
- [x] 5.2 Fundir `MontadorComando` no record `ComandoTerminal` (`Novo`, `Retomar`, `Titulo`) em `Features/AbrirSessao/ComandoTerminal.cs`. A entrada inválida passa a lançar `ArgumentException`. Mover `MontadorComando*Tests` e `TituloDaAbaTests` e trocar as asserções de `EntradaInvalidaException` por `ArgumentException`, sem perder nenhum caso. Verificar que `grep -rn "MontadorComando\|EntradaInvalidaException" src tests` não encontra nada e que `dotnet test` passa
- [x] 5.3 Criar `Features/AbrirSessao/AbrirSessaoService` com `Nova`, `NovaEmSessoes`, `Retomar`, `RetomarNaoRegistrada` e `ReabrirLancamento`, escritos por extenso como na decisão 8: validar; numa edição, conferir as regras, montar o comando e gravar; abrir o terminal fora da edição; desfazer numa segunda edição. `NovaEmSessoes` grava numa edição só, e abrir um lançamento que já não existe devolve `Sucesso`. Apagar:
  - `AberturaSessao` e `Executar`;
  - `FalhaDisparoException`, `IDisparador`, `DisparadorContainer`, `DisparadorProcesso`, `ExecutorProcesso`;
  - os trechos de registro, renovação e desfazer dos `partial` de sessões e lançamentos do `ArquivoDeDados`.

  Mover os testes de `Sessions/` e `LancamentosRegistroTests` chamando o Service. Adicionar testes de que (a) quando o registro em `NovaEmSessoes` é recusado, nenhum repositório fica vinculado a "Sessões", e (b) abrir um lançamento inexistente não chama `Iniciar`. Verificar com `dotnet test`
- [x] 5.4 Criar `NovaSessaoViewModel` (agente, e rótulo validado) e mover `NovaSessaoWindow` e `EscolherRepositorioWindow` para `Features/AbrirSessao`. Criar `PainelViewModel.AbrirSessao.cs` com `NovaSessao`, `NovaSessaoEmSessoes`, `Retomar` (confirma quando `ExigeConfirmacao`), `RetomarNaoRegistrada` e `AbrirLancamento`, com `Task.Run`. O `App` cria o `Processos` e o entrega ao painel. Adicionar um teste do VM: rótulo com `;` deixa `HasErrors` verdadeiro. Verificar que `grep -rn "ValidadorEntrada" src/DataPilot.Wpf/Features/AbrirSessao/NovaSessaoWindow.xaml.cs` não encontra nada e que `dotnet test` passa
- [x] 5.5 Trocar `PedidoVinculo.Criar` por `Resultado<PedidoVinculo>`, ajustando `SessaoItem` e o `VinculoAutomatico`. Criar `Features/VincularSessao/VincularSessaoService`, que move `VincularSessao` do `ArquivoDeDados` e a montagem das opções (`OpcaoDemandaVinculo`) que hoje está no VM. Criar `VincularSessaoViewModel`:
  - rótulo e repositório validados no campo;
  - aviso de pasta divergente com `Dialogos.Confirmar`: se o usuário não confirmar, o diálogo fica aberto sem mensagem;
  - erro do Service no `ErroGeral`.

  Mover a janela e criar `PainelViewModel.VincularSessao.cs`. Mover `VinculoSessaoTests` chamando o Service. Verificar que `grep -rn 'StartsWith("Repositório"\|return "";' src/DataPilot.Wpf` não encontra nada e que `dotnet test` passa
- [x] 5.6 Criar `Features/RemoverSessao/RemoverSessaoService` com `Excluir` (move `ExcluirSessao`, revalidando o id) e `CancelarLancamento` (lançamento inexistente devolve `Sucesso`). Criar `PainelViewModel.RemoverSessao.cs` com as confirmações de hoje e apagar `LancamentoExiste`. Mover `ExcluirSessaoTests` e `CancelarLancamentoTests` chamando o Service. Verificar que `grep -rn "LancamentoExiste" src` não encontra nada e que `dotnet test` passa
- [x] 5.7 Conferir que o `ArquivoDeDados` ficou só com a leitura, a `Edicao` e `VincularPorLancamento`. Verificar com `grep -n "public" src/DataPilot.Core/Persistence/ArquivoDeDados*.cs`
- [x] 5.8 **[manual]** Testar as sessões:
  - nova sessão Claude e Codex no card;
  - nova sessão em "Sessões" com uma pasta nova;
  - retomar uma sessão em andamento (com confirmação) e uma encerrada;
  - retomar uma sessão não registrada;
  - abrir e cancelar um lançamento;
  - vincular uma sessão de "Sessões" a um trabalho, inclusive com pasta divergente;
  - excluir uma sessão;
  - com o Docker parado, conferir a mensagem na faixa.

  Comparar com o `main`
- [x] 5.9 Atualizar o mapa de pastas do `docs/arquitetura.md` com `AbrirSessao`, `VincularSessao` e `RemoverSessao`. Verificar que os caminhos citados existem

## 6. Painel

- [x] 6.1 Mover `MonitorPasta`, `LeitorPasta` e `ValidadorStatus` para `Features/Painel/PastaDeStatus`, com o intervalo de releitura e os limites de arquivo como constantes locais. Mover os testes de `Monitoring/`. Verificar com `dotnet test`
- [x] 6.2 Mover `VinculoAutomatico` para `Features/Painel/PastaDeStatus`, levando para ele o `VincularPorLancamento` do `ArquivoDeDados` (pela `Edicao`). Mover `VinculoAutomatico*Tests` e `VinculoPorLancamentoTests`. Verificar com `dotnet test` e que `grep -rn "VincularPorLancamento" src/DataPilot.Core` não encontra nada
- [ ] 6.3 Mover `VisaoAgrupada`, `RegrasExibicao`, `ResumoCabecalho`, `FiltroDemandas` e `ChaveSessao` para `Features/Painel/Visao`, com os tempos de inatividade e de sessão antiga como constantes locais. Mover os testes de `Display/` (menos os de `TextoExibicao`). Verificar com `dotnet test`
- [ ] 6.4 Mover `LeitorTasks`, `LocalizadorTasks` e `ContadorTarefas` para `Features/Painel/ProgressoOpenspec`, com os testes. Verificar com `dotnet test`
- [ ] 6.5 Deixar o `PainelViewModel.cs` só com o estado da tela, `Receber`/`Aplicar`, `Recarregar`, `Concluir`, a faixa, o filtro e a seleção. Verificar que nenhum `PainelViewModel*.cs` chama `Editar()` diretamente (`grep -rn "Editar()" src/DataPilot.Wpf/Features/*/PainelViewModel*.cs` não encontra nada)
- [ ] 6.6 **[manual]** Testar o ciclo de leitura:
  - mudança de status de uma sessão aparece sem reiniciar;
  - sessão nova do Codex vinculada pelo lançamento;
  - F8, filtro de trabalhos ("Sessões" sempre visível), "mostrar antigas" e "mostrar arquivadas";
  - progresso da change no card;
  - pasta de status indisponível.

  Comparar com o `main`
- [ ] 6.7 Atualizar o mapa de pastas e a seção "Um ciclo de leitura" do `docs/arquitetura.md`. Verificar que os caminhos citados existem

## 7. Limpeza e fechamento

- [ ] 7.1 Mover `ArquivoDeDados`, `LeituraSegura` e `EscolhaDePasta` para `src/DataPilot.Wpf/Compartilhado`, com os testes. Verificar que `grep -rln "File\.\|Directory\.\|FileStream\|Process\b\|FileSystemWatcher" src/DataPilot.Core` não encontra nada
- [ ] 7.2 Reduzir `Constantes` aos caminhos padrão e ao container padrão, levando `MaximoTexto` para `TextoExibicao`. Pôr os arquivos que ficam no Core na raiz do projeto, no namespace `DataPilot.Core`, e apagar as pastas vazias do Core e do WPF (`ViewModels`, `Views`, `Services`, `Helpers`, `Converters`, `Themes`). Verificar com `dotnet build` e `dotnet test`
- [ ] 7.3 Fechar o `docs/arquitetura.md`: o mapa final do Core, de `Compartilhado` e de `Features`, as regras da seção "Organização por funcionalidade" e o ciclo de leitura. Conferir os links no `README.md` e em `docs/desenvolvimento.md` (inclusive o nome do projeto de testes). Verificar que todo caminho citado existe
- [ ] 7.4 Atualizar os nomes e caminhos em `openspec/changes/terminal-embutido` e `openspec/changes/etapa-5b-bandeja-e-avisos`. As trocas são:
  - `MontadorComando` → `ComandoTerminal`;
  - `DadosPainel` → `ArquivoDeDados` e o Service da funcionalidade;
  - `MainViewModel` → o `partial` do `PainelViewModel`;
  - os caminhos de `RegrasExibicao` e `IDisparador` → os novos.

  Verificar que `grep -rn "MontadorComando\|DadosPainel\|MainViewModel\|IDisparador" openspec/changes/terminal-embutido openspec/changes/etapa-5b-bandeja-e-avisos` não encontra nada e que `openspec validate` passa para as duas
- [ ] 7.5 Verificação final:
  - `dotnet build` sem avisos novos e `dotnet test` verde;
  - comparar a lista de testes com a do `main`: só podem sair testes de código apagado, e só se o mesmo cenário estiver coberto no novo lugar;
  - `grep -rn "IInteracao\|IDisparador\|IExecutorProcesso\|ResultadoOperacao\|Alterar(\|Func<string, string?>" src` não encontra nada;
  - `openspec validate fatias-por-funcionalidade` passa
- [ ] 7.6 **[manual]** Fazer a regressão completa, com as mesmas verificações de 3.5, 4.5, 5.8 e 6.6, numa só passada pelo app

## Workflow follow-up

- Antes do grupo 1: concluir os testes manuais 6.4 e 7.4 de `refatorar-estrutura` e arquivá-la.
- Arquivar `fatias-por-funcionalidade` depois da revisão do último PR.
