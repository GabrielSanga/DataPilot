# Design

## Context

Motivação e escopo: ver `proposal.md`.

- O `PainelViewModel` é o `DataContext` da janela inteira. Os modelos de linha buscam nele `DadosDisponiveis` e alguns commands, subindo até a `Window` (`DataContext.X, RelativeSource={RelativeSource AncestorType=Window}`).
- Os itens de lista (`SessaoItem`, `LancamentoItem`, `CardItem`, `DemandaItem`, `SessoesItem`) recebem o `PainelViewModel` no construtor e encaminham os commands para ele.
- `SessaoItem` e `LancamentoItem` aparecem em dois lugares: na seção Sessões e nos cards do detalhe de um trabalho. Os modelos `LinhaSessao` e `LinhaLancamento` também são os mesmos, e o segundo usa um handler do `Detalhe.xaml.cs` (`MaisAcoes_Click`).
- `VisaoAgrupada.Montar` calcula Sessões e Trabalhos juntos: uma sessão só é "não registrada" se nenhum trabalho a registrar. Ele precisa das opções das duas telas ("Mostrar antigas" e "Mostrar arquivados") e das abas em execução.
- `NovaDemandaCommand` só é usado no botão da lista de trabalhos. `MostrarInformacao` não tem nenhum uso.
- O `AbrirSessaoService` roda fora da thread da interface e abre o terminal por `ITerminais`, que hoje o `PainelViewModel` implementa com `Dispatcher.Invoke`.

## Goals / Non-Goals

**Goals:**
- Entender uma tela lendo a View e o ViewModel dela, sem abrir o das outras.
- Um caminho só para a atualização da tela, legível de cima para baixo.
- Dependência num sentido só: `Painel` → `Features` → `Compartilhado` → `Core`.
- Testes verdes ao fim de cada grupo de tarefas.

**Non-Goals:**
- Classe base ou interface comum para as seções. São duas, e com bindings diferentes.
- Dividir o `VisaoAgrupada`.
- Testes de unidade das ações que abrem diálogo, que continuam usando a classe estática `Dialogos`.

## Decisions

### 1. A tela mora no painel; a ação mora na funcionalidade

```
Painel/
  MainWindow              a janela inteira: menu, abas, mensagem e a seção à mostra
  PainelViewModel.cs      seção à mostra, abas, montagem e distribuição
  DadosDoPainel.cs        leitura, estado atual, aviso de mudança e o erro à mostra
  Sessoes/                SessoesViewModel, SessoesView
  Trabalhos/              TrabalhosViewModel, TrabalhosView, DemandaItem, CardItem
  LinhaDeSessao/          AcoesDeSessao, SessaoItem, LancamentoItem, LinhaSessao, LinhaLancamento
  Visao/                  sem mudança
Features/
  <Pasta>/                Services, diálogos e regras; nada do painel
```

`LinhaDeSessao` é o que as duas telas usam. Ela existe para Trabalhos não depender de Sessões.

As abas ficam na janela porque a aba fixa mostra o nome e o ícone da seção. Com isso e sem os `partial`, nenhum arquivo de `Features` cita `DataPilot.Wpf.Painel`, e um `grep` confere a regra.

Quando Agentes, Workflows ou Execuções ganhar tela, a View e o ViewModel ficam em `Painel/<Seção>`, e as ações e regras, em `Features`.

O custo é que a pergunta de confirmação deixa a pasta da funcionalidade. Ela passa a ficar junto da tela que pergunta; o que grava e as regras continuam na funcionalidade.

*Alternativas descartadas:*
- **Seções em `Features/Sessoes` e `Features/Trabalhos`:** dependeriam de `DadosDoPainel`, e o painel dependeria delas. O ciclo de hoje continuaria.
- **`DadosDoPainel` em `Compartilhado`:** ele usa `PastaDeStatus` e `Terminais`, e `Compartilhado` passaria a depender de `Features`.
- **Uma classe de ações por funcionalidade (`AcoesDeDemanda`, `AcoesDeRepositorio`...):** só Trabalhos usa essas ações. Seriam classes com um usuário só.

### 2. `DadosDoPainel`: um caminho único de atualização

```
pasta de status mudou ─ Receber ─┐
ação concluída ─────── Concluir ─┼─ relê o arquivo ─ Mudou ─ PainelViewModel.Atualizar
erro inesperado ────── Recarregar┘                    ▲       ├─ VisaoAgrupada.Montar
aba ou opção mudou ─── Avisar ────────────────────────┘       ├─ Trabalhos.Atualizar(visao.Demandas)
                                                              └─ Sessoes.Atualizar(visao.Sessoes)
```

- **Guarda** o `EstadoDados`, o `RetratoPasta` e o `MonitorPasta`, e expõe `Disponivel`, `AvisoDados`, `PastaIndisponivel` e `Aviso` para a tela.
- **`Receber`** continua na ordem de hoje: guarda o retrato, relê o arquivo, aplica o `VinculoAutomatico`, troca a sessão das abas e relê se houve vínculo. Só então dispara `Mudou`, uma vez.
- **`Concluir(Resultado)`** relê, dispara `Mudou` e, se falhou, mostra o erro na faixa.
- **`Avisar()`** dispara `Mudou` sem reler. É o caminho de `Abas.Mudou`, "Mostrar antigas" e "Mostrar arquivados".
- **Não conhece as telas.** Recebe as abas no construtor por causa da troca de sessão e do aviso.

O `PainelViewModel.Atualizar` é o único ouvinte. Sem retrato ainda, não faz nada, como hoje.

O filtro por rótulo deixa de refazer a visão inteira: o `SessoesViewModel` guarda a última `EntradaSessoes` e reaplica o filtro nela.

*Alternativas descartadas:*
- **Cada seção ouvir `Mudou` e montar a própria visão:** calcularia a `VisaoAgrupada` duas vezes, e uma seção precisaria da opção da outra.
- **Messenger:** esconde quem atualiza quem, que é o problema que se quer resolver.

### 3. `AcoesDeSessao`: o que se faz com uma sessão, de qualquer tela

Recebe `DadosDoPainel`, `ArquivoDeDados`, `IProcessos`, `AbasDeTerminal`, a raiz dos fontes, o relógio e o `Dispatcher`. Tem `NovaEmSessoes`, `NovaNoRepositorio(demanda, pasta)`, `Retomar`, `AbrirLancamento`, `Excluir` e `CancelarLancamento`, com o corpo de hoje.

- Implementa `ITerminais` no lugar do `PainelViewModel`, com o mesmo `Dispatcher.Invoke` síncrono.
- `SessaoItem` e `LancamentoItem` recebem `AcoesDeSessao`, e não mais o painel.
- `NovaNoRepositorio` recebe a demanda do card, em vez de ler `DemandaSelecionada`. O card só aparece no detalhe do trabalho aberto, então é a mesma demanda.

### 4. As abas respondem pelos próprios commands

`AbasDeTerminal` ganha `SelecionarCommand`, `MostrarPainelCommand`, `FecharAbaCommand` (com a confirmação de hoje) e `ConfirmarFechamento`, que saem do `partial` de Terminais. A janela liga em `Abas.<Command>`.

`Fechar`, sem pergunta, continua público, e os testes atuais não mudam.

### 5. Seções como propriedades do painel, com as Views sempre vivas

O `PainelViewModel` expõe `Sessoes`, `Trabalhos`, `Abas` e `Dados`, criados no construtor, que mantém a assinatura atual. A `MainWindow.xaml` hospeda três irmãos: `SessoesView` (`DataContext="{Binding Sessoes}"`), `TrabalhosView` (`DataContext="{Binding Trabalhos}"`) e "Em breve", cada um visível pela propriedade `Mostrando*` do painel.

- A lista e o detalhe do trabalho são estados do `TrabalhosViewModel` (`MostrandoLista`, `MostrandoDetalhe`); o painel só sabe `MostrandoTrabalhos`.
- `MostrarSecao` troca a seção, chama `Trabalhos.VoltarParaLista()` e mostra a aba fixa.
- Criar um trabalho só o seleciona. Trocar de seção e de aba, como hoje, é desnecessário: o command só existe na lista de trabalhos à mostra.
- Cada View tem o seu `FocarFiltro()`, e a `MainWindow` chama o da seção à mostra.
- Os modelos continuam buscando na janela o que é dela: `DataContext.DadosDisponiveis` vira `DataContext.Dados.Disponivel`.

*Alternativa descartada:* um `ContentControl` com a seção atual e um `DataTemplate` por tipo de ViewModel, que é o mais comum em WPF. Ele recria a View a cada troca, perdendo a rolagem, e foi trocado por painéis irmãos na change anterior por causa do Ctrl+F.

### 6. `LinhaSessao` e `LinhaLancamento` viram `UserControl`

As duas telas passam a estar em arquivos diferentes e precisam dos mesmos modelos. Um `ResourceDictionary` sem code-behind não aceita o `Click` do "Mais ações" da linha de lançamento. Com um `UserControl` por linha, o handler e o `MenuLancamento` ficam junto dela.

O estilo `CartaoLinha`, usado pelas duas linhas e pela linha do trabalho, vai para o `Tema.xaml`.

### 7. A mensagem é só de erro e fica no `DadosDoPainel`

Ele tem `Mensagem`, `TemMensagem`, `MostrarErro` e `FecharMensagemCommand`, porque `Concluir` já mostra o erro e quem mostra erro já o recebe. `MostrarInformacao` e `MensagemEhErro` são apagados, e as cores de erro do `MainWindow.xaml` deixam de depender de gatilho.

### 8. Um arquivo só para a janela

Parte de tela só vira `UserControl` quando é usada em dois lugares (`LinhaSessao`) ou tem ViewModel próprio (`SessoesView`). `Lateral`, `FaixaDeAbas` e `Detalhe` eram usados uma vez, com o mesmo `DataContext` da janela, e o code-behind de dois deles só existia para ela alcançar um elemento de dentro. A primeira versão desta change os manteve, com uma classe `FaixaDeMensagem` à parte; a revisão juntou tudo.

O custo é a `MainWindow.xaml` passar de 183 para cerca de 340 linhas, com cada área marcada por um comentário.

## Risks / Trade-offs

- [Um binding errado não quebra o build: o texto some ou o botão não responde] → Cada grupo termina abrindo o app com os dados de exemplo e sem nenhuma linha `System.Windows.Data Error` na saída de depuração.
- [Foco do teclado se perde ao entrar e sair de um trabalho, porque `Navegar_Click` move o foco dentro do controle em que está] → Vai para o `TrabalhosView` sem mudança e é conferido pelo teclado.
- [Ordem do vínculo automático: se `Mudou` vier antes da troca da sessão da aba, o indicador pisca cinza] → `Receber` dispara um aviso só, no fim, e um teste confere a ordem.
- [Mais arquivos do que hoje] → Reduzido na revisão (decisão 8). Os que ficam têm um papel cada, e os `partial` e o `SessoesItem` saem.
- [A linha de sessão passa a ser um `UserControl`, mais pesado que um modelo] → A lista tem dezenas de linhas, e elas são atualizadas no lugar, não recriadas.
- [Conflito com as duas tarefas de conferência abertas em `reorganizar-navegacao-do-painel`] → São só de verificação na tela. Devem ser feitas antes desta change, para não misturar a origem de um defeito.

## Migration Plan

Um commit por grupo de tarefas, com os movimentos puros de arquivo separados das mudanças de código. O arquivo de dados, a pasta de status e os scripts não mudam; voltar atrás é reverter o commit.
