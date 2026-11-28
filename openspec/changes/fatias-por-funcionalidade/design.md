# Design

## Context

Hoje são três projetos:
- `DataPilot.Core` (`net10.0`): regras, E/S e serviços, em 9 pastas por camada técnica.
- `DataPilot.Wpf` (`net10.0-windows`, CommunityToolkit.Mvvm): `MainViewModel`, itens da lista, diálogos e `IInteracao`.
- `DataPilot.Core.Tests` (xUnit): testa só o Core.

A motivação está em proposal.md. Este design segue estas restrições:
- **Comportamento observável igual.** As specs não mudam, e `padroes-de-interface` vale para erros e diálogos.
- **Arquivos de dados e de status no mesmo formato.**
- **Nenhuma defesa de fronteira removida:** a leitura tolerante, a recusa de atalhos e junções, a gravação atômica, a preservação de campos desconhecidos e o `PedidoVinculo`, que deixa passar só agente e GUID.
- **Nenhuma dependência nova.**

## Goals / Non-Goals

**Goals:**
- Entender uma funcionalidade abrindo uma pasta e lendo de 2 a 4 arquivos, seguindo o fluxo de cima para baixo sem voltar.
- Uma forma de devolver erro, um lugar para capturar exceção, dois níveis de validação.
- Testes verdes ao fim de cada fase, e não só no fim.

**Non-Goals:**
- Renomear `Demanda` para `Trabalho` no código. As pastas e os tipos novos usam o vocabulário do código (`Features/Demanda`, `DemandaService`), e a tela continua dizendo "trabalho".
- Repositório genérico, injeção de dependência, mediator, base de Service ou qualquer camada que não esteja descrita aqui.
- Testes de unidade do `PainelViewModel`. Ele abre diálogos pela classe estática `Dialogos`.
- Fundir arquivos só para reduzir a contagem. Tipos movidos mantêm o nome, exceto os renomeados na decisão 9.

## Decisions

### 1. Três lugares para o código, com uma regra para escolher

| Lugar | O que entra | Exemplos |
|---|---|---|
| `DataPilot.Core` | Regra pura (sem E/S, sem estado de aplicação) usada por duas ou mais funcionalidades ou pela leitura do arquivo de dados | modelos do arquivo, `Sessao` e enums, `Resultado`, `ValidadorEntrada`, `RegrasDemanda`, `Agentes`, `TextoExibicao`, `LocaisContainer`, `PedidoVinculo` e `RegrasVinculo`, e `Constantes` só com os caminhos padrão e o container padrão |
| `Wpf/Compartilhado` | E/S, ou regra com E/S, usada por duas ou mais funcionalidades | `ArquivoDeDados`, `LeituraSegura`, `EscolhaDePasta`, `Dialogos`, `DialogoViewModel`, `SincronizacaoColecao`, `TodosVerdadeiros`, `Tema.xaml`, `ConfirmacaoWindow` |
| `Wpf/Features/<Pasta>` | Tudo o que só uma funcionalidade usa | ver a tabela da decisão 2 |

Regra para o código usado por mais de uma funcionalidade:
- **Regra de formato do arquivo ou de segurança:** fica num lugar só, mesmo com dois usos.
- **Código trivial sem regra** (poucas linhas, sem consequência se divergir): pode ser copiado em cada pasta.
- **Nada vai para o Core "por precaução".**

As constantes que saem de `Constantes` vão para quem as usa:
- os tempos de inatividade e de sessão antiga vão para `Painel/Visao`;
- o intervalo de releitura e os limites de arquivo vão para `Painel/PastaDeStatus`;
- os executáveis, a janela do terminal e o script do container vão para `AbrirSessao`;
- `MaximoTexto` vai para `TextoExibicao`.

*Alternativas descartadas:*
- **Pastas de feature dentro do Core:** dividiriam cada funcionalidade entre dois projetos.
- **Um terceiro projeto `Features`:** pelo mesmo motivo.
- **E/S compartilhada no Core:** não pouparia a mudança dos testes para `net10.0-windows`, porque os Services vão para o projeto WPF de qualquer forma.

### 2. Pastas de funcionalidade, com um `partial` do `PainelViewModel` em cada uma

| Pasta | Arquivos | Ações |
|---|---|---|
| `Painel/` | `MainWindow`, `PainelViewModel.cs`, `Itens/` (`DemandaItem`, `CardItem`, `SessaoItem`, `LancamentoItem`, `Sinal`), `Visao/` (`VisaoAgrupada`, `RegrasExibicao`, `ResumoCabecalho`, `FiltroDemandas`, `ChaveSessao`), `PastaDeStatus/` (`MonitorPasta`, `LeitorPasta`, `ValidadorStatus`, `VinculoAutomatico`), `ProgressoOpenspec/` (`LeitorTasks`, `LocalizadorTasks`, `ContadorTarefas`) | ciclo de leitura, filtro, F8, seleção, faixa de mensagem |
| `Demanda/` | `PainelViewModel.Demanda.cs`, `DemandaWindow`, `DemandaViewModel`, `DemandaService` | novo, editar, arquivar, desarquivar |
| `Repositorio/` | `PainelViewModel.Repositorio.cs`, `VincularRepositorioWindow`, `VincularRepositorioViewModel`, `RepositorioService`, `ChangesDoRepositorio` | vincular, trocar change, remover |
| `AbrirSessao/` | `PainelViewModel.AbrirSessao.cs`, `NovaSessaoWindow`, `NovaSessaoViewModel`, `EscolherRepositorioWindow`, `AbrirSessaoService`, `ComandoTerminal`, `Terminal`, `Processos` | nova, nova em "Sessões", retomar, retomar não registrada, abrir lançamento |
| `VincularSessao/` | `PainelViewModel.VincularSessao.cs`, `VincularSessaoWindow`, `VincularSessaoViewModel`, `VincularSessaoService` | vincular sessão a um trabalho |
| `RemoverSessao/` | `PainelViewModel.RemoverSessao.cs`, `RemoverSessaoService` | excluir sessão, cancelar lançamento |
| `Configuracoes/` | `PainelViewModel.Configuracoes.cs`, `ConfiguracoesWindow`, `ConfiguracoesViewModel`, `ConfiguracoesService` | configurações |

Regras do `partial`:
- **`Painel/PainelViewModel.cs` é o único arquivo com campos e construtor.** Ali ficam o estado da tela, `Recarregar()`, `Concluir(Resultado)` (recarrega e, se falhou, mostra a faixa) e `MostrarErro`/`MostrarInformacao`.
- **Cada `PainelViewModel.<Pasta>.cs` contém os commands da sua funcionalidade** e obtém o Service por uma propriedade, por exemplo `DemandaService Demandas => new(_arquivo)`. Os Services não guardam estado; são só regras sobre o `ArquivoDeDados`. Assim o construtor do painel não precisa conhecer cada Service.
- **Um `partial` nunca chama o de outra pasta.**
- **Os itens continuam encaminhando para o painel** (`_painel.ExcluirSessao(this)`). Os `ContextMenu` ligam nos commands dos itens, e isso não muda.

Os botões "Novo trabalho" e "Configurações" e o Ctrl+N deixam o code-behind e passam a ser commands (`[RelayCommand]`) do `partial` da funcionalidade, ligados por `Command` e `KeyBinding`. O code-behind do `MainWindow` fica só com:
- a sincronização da seleção;
- o Ctrl+F e o Esc do filtro;
- o posicionamento do menu "…".

*Alternativas descartadas:*
- **Todos os commands no `PainelViewModel`:** o texto da confirmação e a decisão de confirmar, que são parte da funcionalidade, ficariam fora da pasta dela.
- **Commands no item com Services injetados:** os itens precisariam carregar os Services.
- **`CommandParameter` no painel:** os `ContextMenu` compartilhados ficam fora da árvore visual. Essa alternativa já foi descartada em `refatorar-estrutura`.

### 3. Diálogos: quem grava chama o Service, quem pergunta devolve a escolha

- **Diálogo que grava** (demanda, repositório, vínculo de sessão, configurações): o ViewModel dele recebe o Service no construtor e chama o Service no `Salvar`. O diálogo continua aberto e mostra o erro quando a gravação é recusada, como hoje. O `Func aplicar` desaparece.
- **Diálogo que só pergunta** (nova sessão, escolher repositório, confirmação): devolve a escolha, e o `partial` chama o Service. A nova sessão continua fechando na hora, com o erro na faixa do painel, como hoje.

`Compartilhado/DialogoViewModel` é a base dos quatro ViewModels de diálogo que gravam e do `NovaSessaoViewModel`:
- herda de `ObservableValidator`;
- tem a propriedade `ErroGeral`, para o erro do Service e o erro inesperado;
- tem o evento `Concluido`.

A janela só define o `DataContext`, o foco inicial e `vm.Concluido += () => DialogResult = true`.

O `Salvar` segue sempre o mesmo roteiro:
1. `ValidateAllProperties()`.
2. Se `HasErrors`, retorna.
3. Chama o Service.
4. Se o resultado falhou, define `ErroGeral = r.Erro` e retorna.
5. Dispara `Concluido`.

O botão principal fica **sempre habilitado**. A spec "Diálogos de formulário" exige que Enter acione o botão principal e que o erro apareça junto do campo. Com o botão desabilitado, um título vazio nunca mostraria erro.

O erro de campo aparece num `TextBlock` logo abaixo do campo, ligado a `(Validation.Errors)/ErrorContent` do controle. Esse é o layout atual (`ErroTitulo`, `ErroRotulo`), sem adorner sobreposto. Com o erro de formato vindo do campo e o do Service indo para `ErroGeral`, sai o roteamento por prefixo de `VincularSessaoWindow` (`StartsWith("Repositório")`).

### 4. `ArquivoDeDados`: leitura num lugar só, escrita no Service com uma edição explícita

```
ArquivoDeDados (Compartilhado/)
  Carregar() -> EstadoDados          leitura tolerante, ÚNICA (movida sem mudança)
  Editar()   -> Edicao               pega a trava e relê

Edicao : IDisposable
  Ok, Erro                           arquivo ilegível: Ok = false, nada pode ser gravado
  Raiz                               árvore JSON relida
  Estado() -> EstadoDados            a Raiz lida como no Carregar, sem ir ao disco de novo
  Gravar() -> Resultado              temporário + troca; IOException vira Falha
  Dispose()                          solta a trava
  -- nós que duas ou mais funcionalidades leem ou gravam --
  Demanda(id), DemandaOuImplicita(id), Repositorio(demanda, pasta), NovoRepositorio(...),
  AdicionarSessao(repo, ...), RetirarSessoes(id), RetirarLancamento(id),
  SessoesComId(id), LancamentosComId(id), EstaArquivada(no), DoContainer(no), Texto(no, campo)
```

Uso em todo Service:

```
using (var edicao = _arquivo.Editar())
{
    if (!edicao.Ok) return Resultado.Falha(edicao.Erro);
    ... regras sobre o arquivo relido, mudanças nos nós ...
    var gravou = edicao.Gravar();
    if (!gravou.Ok) return gravou;
}
```

Regras da edição:
- **Curta e síncrona.** A trava (`System.Threading.Lock`, com `Enter` no construtor e `Exit` no `Dispose`) pertence à thread que a pegou. Dentro do bloco não há `await`, Docker nem diálogo. Os Services são síncronos, e o `Task.Run` fica no `partial`.
- **Sair sem `Gravar`** (regra recusada ou exceção) solta a trava sem gravar nada. Chamar `Gravar` duas vezes lança exceção, porque é bug.
- **Regra que depende do estado do arquivo é conferida dentro da edição,** sobre o arquivo relido ("sessão já registrada", "trabalho arquivado", "repositório vinculado"). Hoje essas regras são conferidas duas vezes: no `AberturaSessao`, sobre o `EstadoDados`, e de novo no `DadosPainel`, sobre o JSON. Passam a ser conferidas uma vez.
- **Nó gravado por uma só funcionalidade fica no Service dela,** como `excluidas`, `configuracoes`, o título e `arquivada` da demanda, e o nó do lançamento. Nó gravado por duas ou mais funcionalidades, ou que codifica o formato (sessão com `execucao: container`), fica na `Edicao`.

Destino de cada operação do `DadosPainel`:

| Hoje | Vai para |
|---|---|
| `CriarDemanda`, `EditarDemanda`, `ArquivarDemanda`, `DesarquivarDemanda` | `DemandaService` |
| `VincularRepositorio`, `DefinirChange`, `RemoverRepositorio` | `RepositorioService` |
| `RegistrarSessao`, `RegistrarLancamento`, `RenovarLancamento`, `RegistrarRetomada`, `DesfazerRegistro`, `DesfazerLancamento` (desfazer) | `AbrirSessaoService` |
| `VincularSessao` | `VincularSessaoService` |
| `ExcluirSessao`, `DesfazerLancamento` (cancelar) | `RemoverSessaoService` |
| `VincularPorLancamento` | `VinculoAutomatico` |
| `SalvarConfiguracoes` | `ConfiguracoesService` |
| `CriarDemandaComId` | sai do código de produção. O apoio de teste monta o cenário pela `Edicao` (acesso `internal`) |

*Alternativas descartadas:*
- **`Alterar(lambda)`, como hoje:** a leitura entra e sai da lambda, há dois `return` com sentidos diferentes, e o valor volta por variável capturada (`criado`).
- **`lock` público com `Ler`/`Gravar` soltos:** a garantia de nunca gravar um arquivo ilegível passaria a depender de cada Service lembrar de conferir.
- **`DadosPainel` com um método por operação:** a gravação ficaria longe da funcionalidade, e a validação seria feita duas vezes.

### 5. Um padrão de erro

| Situação | Forma |
|---|---|
| Falha que o usuário precisa ver (validação, regra, ambiente) | `Resultado(Ok, Erro)` ou `Resultado<T>(Ok, Valor, Erro)`. `Falha` exige a mensagem, então nunca há um "Não foi possível..." genérico |
| Bug ou estado impossível | Exceção que ninguém captura no caminho |
| Registro de arquivo que não serve (status, `demandas.json`, `tasks.md`) | Ignorado sem mensagem (`TentarLer`/`null`): é filtro, não erro |
| Usuário cancelou | Não é erro: o command só retorna |
| Estado contínuo ("dados indisponíveis", "pasta de status indisponível") | Continua como estado da tela (`EstadoDados`, `RetratoPasta`) |

O que acontece com cada forma de hoje:
- **`ResultadoOperacao`** vira `Resultado`. O `.Id` da criação vira `Resultado<string>`.
- **`ResultadoPasta`** vira `Resultado<string>`.
- **`PedidoVinculo.Criar`** vira `Resultado<PedidoVinculo>`, com `RegrasVinculo.MotivoIdentificadorInvalido` como erro.
- **`EntradaInvalidaException` e `FalhaDisparoException`** saem. O `Terminal` devolve `Resultado`, e a entrada inválida no `ComandoTerminal` vira `ArgumentException`, porque é bug.
- **`LeituraSegura.LerTexto`** continua devolvendo `null`, porque é filtro.
- **`PastasDaRaiz` e `ChangesDoRepositorio`** continuam devolvendo lista vazia em erro de E/S, como as specs descrevem.

O `LancamentoExiste` sai do VM e vira regra do Service. Cancelar ou abrir um lançamento que já não existe, porque o vínculo automático o consumiu, devolve `Sucesso` sem fazer nada. É o mesmo resultado visível de hoje, em que o VM escondia essa falha.

**Handler global.** `App.DispatcherUnhandledException`:
1. Se a janela ativa tem um `DialogoViewModel` como `DataContext`, mostra o erro no `ErroGeral` dela; senão, na faixa do painel (spec "Erros dentro da janela": dentro da janela, sem bloquear).
2. Recarrega o painel.
3. Marca `Handled = true`.

Ele cobre:
- os commands síncronos;
- os assíncronos (o `AsyncRelayCommand` relança na thread da tela com as opções padrão);
- o `Receber` do monitor, que chega por `Dispatcher.BeginInvoke`;
- os commands dos diálogos.

A mensagem diz o que aconteceu e que o painel foi recarregado. Uma exceção dentro de uma edição não grava nada, por causa do `Dispose` sem `Gravar` e da gravação atômica. O único `catch` genérico que fica fora do handler é o da thread de fundo do `MonitorPasta`: essa thread não chega ao Dispatcher, e sem o `catch` o processo cairia.

### 6. Validação em dois níveis

- **Nível 1, ViewModel do diálogo.** O formato do campo é validado com `[CustomValidation]` chamando as funções de `ValidadorEntrada`, com a mensagem de `ValidadorEntrada`.
- **Nível 2, Service.** Aplica a regra de negócio e chama de novo as mesmas funções de formato para todo valor que grava ou que vai para o comando. Não é uma regra nova, é a mesma função, e cobre os caminhos sem diálogo: o vínculo automático, a retomada de sessão não registrada e os testes.

Ficam fora dos dois níveis, de propósito:
- **A leitura defensiva** dos arquivos de status, do `demandas.json` e do `tasks.md`. É dado não confiável e editável à mão.
- **A guarda do `ComandoTerminal`.** O wt trata `;` como separador de comandos, então nenhum valor fora do padrão pode virar argumento. A guarda lança `ArgumentException` em vez de devolver mensagem: se disparar, é bug.

Exemplo do rótulo:
- **Hoje:** validado em `NovaSessaoWindow`, `AberturaSessao.Nova`, `DadosPainel.Registrar` e `MontadorComando.Montar`.
- **Depois:** validado no `NovaSessaoViewModel` e no `AbrirSessaoService`, mais a guarda do `ComandoTerminal`.

### 7. Uma interface: `IProcessos`

`AbrirSessao/Processos.cs` tem a interface e a implementação real:
- `IProcessos.Executar(executavel, argumentos, limite)`: processo curto, devolve a saída;
- `IProcessos.Iniciar(executavel, argumentos)`: dispara o processo e não espera por ele.

`AbrirSessao/Terminal.cs` confere e inicia o container (`docker inspect` e `docker start`) e abre o wt, convertendo cada falha conhecida em `Resultado` com as mensagens de hoje.

Saem:
- `IDisparador`, `IExecutorProcesso`, `DisparadorContainer`, `DisparadorProcesso` e `ExecutorProcesso`;
- `IInteracao` e `InteracaoJanelas`, que viram a classe estática `Compartilhado/Dialogos`: `Confirmar`, `EscolherPasta` e `Mostrar(janela)`. A escolha de repositório, que só a abertura de sessão usa, fica no `partial` dela.

O `App` cria um `Processos` e o entrega ao `PainelViewModel`, que o repassa ao `AbrirSessaoService` pelo `partial`. Os testes usam um fake único (`ProcessosFalso`) com respostas roteirizadas para `Executar` e o registro das chamadas a `Iniciar`. Ele substitui `DisparadorFalso` e o `ExecutorFalso` do `ContainerTests`.

### 8. Abertura de sessão escrita por extenso

Cada operação do `AbrirSessaoService` (`Nova`, `NovaEmSessoes`, `Retomar`, `RetomarNaoRegistrada`, `ReabrirLancamento`) segue o mesmo roteiro, sem o `Executar(montar, gravar, desfazer)`:
1. Validar o formato.
2. Dentro de uma edição: conferir as regras, montar o comando com `ComandoTerminal` (puro, com os dados relidos) e gravar.
3. Fora da edição, com a trava já solta: `Terminal.Abrir(comando)`.
4. Se não abriu, desfazer numa segunda edição curta.

O esqueleto de 3 linhas se repete; a regra não.

`NovaEmSessoes` passa a vincular o repositório a "Sessões" e registrar a sessão numa só edição. Hoje são duas gravações, e se a segunda falhar o repositório fica vinculado. Se o terminal não abrir, o desfazer remove só a sessão e deixa o repositório, como hoje.

`ComandoTerminal` passa a ser o record de hoje junto com os métodos de `MontadorComando` (`ComandoTerminal.Novo`, `ComandoTerminal.Retomar` e `Titulo`), num arquivo só.

### 9. Renomeações

Só onde o tipo muda de papel:
- `MainViewModel` vira `PainelViewModel`;
- `DadosPainel` vira `ArquivoDeDados`;
- `AberturaSessao` vira `AbrirSessaoService`;
- `MontadorComando` é fundido em `ComandoTerminal`;
- `ResultadoOperacao` vira `Resultado`;
- `IInteracao` e `InteracaoJanelas` viram `Dialogos`;
- `IDisparador`, `IExecutorProcesso` e as classes de disparo viram `IProcessos`, `Processos` e `Terminal`.

Os demais tipos só mudam de pasta e de namespace. O namespace segue a pasta: `DataPilot.Wpf.Features.Demanda`, `DataPilot.Wpf.Compartilhado`, `DataPilot.Core`. A exceção são os `PainelViewModel.<Pasta>.cs`, que ficam no namespace do painel por serem partes da mesma classe.

As pastas `Configuracoes` e `Demanda` têm o nome de tipos do Core, então o nome curto passa a apontar para o namespace. Onde o tipo é usado, um alias depois da linha do `namespace` resolve (`using Configuracoes = Core.Models.Configuracoes;`). O mesmo vale para o método `Repositorio` da `Edicao`, chamado como `ArquivoDeDados.Edicao.Repositorio`.

### 10. Testes

`tests/DataPilot.Core.Tests` vira `tests/DataPilot.Tests`:
- em `net10.0-windows` com `UseWPF`, referenciando o Core e o WPF;
- com `InternalsVisibleTo` no WPF;
- com as pastas iguais às de `Features/`, `Compartilhado/` e `Core/`.

Os testes acompanham o código de cada fase:
- as chamadas de escrita ao `DadosPainel` passam a chamar o Service da funcionalidade;
- as asserções sobre o JSON gravado, os argumentos do processo e os textos não mudam;
- nenhum cenário de comportamento é apagado. Só saem testes de código apagado, quando o mesmo cenário já está coberto no novo lugar.

Os ViewModels de diálogo ganham testes de validação de campo, porque podem ser testados sem janela.

## Risks / Trade-offs

- **[`partial` em várias pastas não é convencional]** → Só `PainelViewModel.cs` tem campos e construtor, os arquivos levam o nome `PainelViewModel.<Pasta>.cs`, e um `partial` não chama outro. O `docs/arquitetura.md` explica o padrão.
- **[Nomes de campo do JSON espalhados pelos Services]** → Os nós compartilhados e o formato da sessão ficam na `Edicao`, e os testes conferem o arquivo gravado.
- **[Trava com afinidade de thread]** → A edição é síncrona, sem `await` dentro, o que fica escrito como regra. Os Services são síncronos e só o `partial` usa `Task.Run`.
- **[Esquecer o `Gravar` depois de mudar um nó]** → Todo teste de escrita confere o conteúdo do arquivo.
- **[O `AsyncRelayCommand` pode não relançar na thread da tela]** → A fase 1 inclui um teste manual, com uma exceção provisória num command síncrono e noutro assíncrono. Se não relançar, a opção do command é ajustada para que a exceção chegue ao handler, mantendo um lugar só.
- **[Diferença visual no erro de campo ligado a `Validation.Errors`]** → O piloto (Configurações) e a fase de Demanda têm conferência manual, e o layout continua com o `TextBlock` abaixo do campo.
- **[Duas mudanças de comportamento nas bordas]** → Ambas são aceitas e registradas em proposal.md: a exceção inesperada vira faixa em vez de fechar o painel, e `NovaEmSessoes` grava de uma vez só.
- **[Diff grande, com risco de regressão escondida em movimento de arquivo]** → Um PR por fase, com os movimentos puros num commit separado das mudanças de código, e testes verdes em cada fase.
- **[O `PainelViewModel` não pode ser testado em unidade]** → Aceito: já é assim hoje, e as regras ficam nos Services e nos ViewModels de diálogo, que podem ser testados.
- **[Conflito com changes abertas]** → `refatorar-estrutura` é arquivada antes, e `terminal-embutido` e `etapa-5b-bandeja-e-avisos` têm os caminhos atualizados depois (fase 7).

## Migration Plan

São 7 fases, cada uma num branch e num PR. Ao fim de cada fase: `dotnet build` sem avisos novos, `dotnet test` verde e o app abrindo com `--dados`, `--pasta-status` e `--raiz-fontes` em cópias de teste.

A ordem das fases segue uma restrição: o Core não pode referenciar o WPF. Por isso:
- **Código só sai do Core quando nenhum outro código do Core depende dele.**
- **O `ArquivoDeDados` nasce no Core.** Ele é o `DadosPainel` renomeado, com a `Edicao` e ainda com os métodos de operação em arquivos `partial`. Cada fase de funcionalidade move um desses `partial` para o Service dela. Só na fase 7, quando o `VinculoAutomatico` e os leitores já saíram do Core, `ArquivoDeDados`, `LeituraSegura` e `EscolhaDePasta` vão para `Compartilhado`.
- **`IProcessos` entra na fase 5,** junto com a abertura de sessão que o usa.

As fases:

0. **Antes:** arquivar `refatorar-estrutura`.
1. **Fundação.**
   - Migrar os testes para `DataPilot.Tests` em `net10.0-windows`.
   - Criar `Resultado`/`Resultado<T>`.
   - Renomear `DadosPainel` para `ArquivoDeDados`, com a `Edicao` no lugar do `Alterar`.
   - Criar `Dialogos` no lugar de `IInteracao`.
   - Renomear `MainViewModel` para `PainelViewModel` e mover a tela principal para `Features/Painel` e o que é compartilhado para `Compartilhado`.
   - Criar o handler global, mostrando o erro na faixa do painel.
2. **Piloto em Configurações.**
   - Criar o `DialogoViewModel` e fazer o handler rotear o erro para o diálogo ativo.
   - Fazer o molde completo (`partial`, janela, ViewModel, Service e testes) e revisá-lo antes de seguir.
3. **Demanda.**
4. **Repositório.** O `AberturaSessao` ainda está no Core e não pode chamar o `RepositorioService`; até a fase 5, o `NovaEmSessoes` vincula o repositório pela própria `Edicao`, numa gravação à parte, como hoje.
5. **Sessões:** `IProcessos`/`Terminal`, `ComandoTerminal`, `AbrirSessao`, `VincularSessao` e `RemoverSessao`. O `AberturaSessao` deixa de existir.
6. **Painel:** `PastaDeStatus` (com `VincularPorLancamento` saindo do `ArquivoDeDados`), `Visao`, `ProgressoOpenspec` e o `PainelViewModel` enxuto.
7. **Limpeza.**
   - Mover `ArquivoDeDados`, `LeituraSegura` e `EscolhaDePasta` para `Compartilhado`.
   - Reduzir o Core a regra pura, sem subpastas, no namespace `DataPilot.Core`, com `Constantes` reduzida.
   - Apagar as pastas vazias e fechar o `docs/arquitetura.md`.
   - Atualizar os caminhos em `terminal-embutido` e `etapa-5b-bandeja-e-avisos`.

Rollback: qualquer fase pode ser revertida pelo PR dela. Nenhum arquivo do usuário muda de formato.

## Open Questions

- O texto exato da mensagem do handler global para erro inesperado. Segue as regras de texto de `padroes-de-interface` e é decidido na fase 1, sem afetar a abordagem.
