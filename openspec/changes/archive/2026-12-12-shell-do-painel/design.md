# Design

## Context

Motivação e escopo: ver `proposal.md`. Requisitos: ver `specs/`.

- O topo tem duas faixas: a barra de título do Windows e a barra superior do painel (54), só com a marca e a engrenagem.
- "Sessões" é um `DemandaItem` no fim da coleção `Demandas`, a mesma da lista de trabalhos. Filtro, menu e modelo do item têm exceções só para ela, e ela rola junto com a lista.
- O terminal é uma janela nativa: cobre qualquer WPF na mesma área e recebe o mouse antes da janela do painel.
- `MainWindow.xaml` tem 461 linhas e reúne moldura, lateral, abas, detalhe e todos os modelos.
- Ambiente: Windows 10, sem cantos arredondados nem o menu de layouts do Windows 11.
- Referência visual: mockups 01 e 02 do pacote de modernização. Onde contradizem uma spec, vale a spec.

## Goals / Non-Goals

**Goals:**

- Moldura do mockup com o comportamento de janela do Windows intacto.
- Lateral e abas em arquivos próprios, para receberem coisas novas sem mexer no resto.

**Non-Goals:**

- Mudar o detalhe do trabalho, as linhas de sessão ou os diálogos (`cards-e-sessoes`).
- Generalizar as abas para outros tipos de conteúdo. `Selecionado` nulo continua significando "Trabalho"; isso só muda quando houver um terceiro tipo de aba.
- Recolher a lateral, lembrar tamanho da janela ou atalhos novos.

## Decisions

### 1. `WindowChrome` do próprio WPF

A janela principal usa `WindowChrome`, que mantém arrastar, duplo clique, menu do sistema, encaixe e sombra. Foi medido em 12/12 com uma janela WPF de teste e uma janela nativa no lugar do terminal (Windows 10, escala 100%):

| Configuração | Borda direita com a janela nativa encostada |
|---|---|
| `WindowChrome` simples | não redimensiona: todos os pontos caem na janela nativa |
| `NonClientFrameEdges` nas laterais e embaixo | só 3 px à mostra, e o conteúdo passa 4 px da área da janela |
| `WindowChrome` simples com folga de 6 px à direita | redimensiona por todas as bordas |

Fica a terceira:

- `ResizeBorderThickness` 6, `CaptionHeight` 42 (o WPF soma os 6 da borda e chega aos 48 da barra), `GlassFrameThickness` `0,0,0,1` para manter a sombra, `CornerRadius` 0.
- Margem direita de 6 na área dos terminais. Embaixo, o rodapé já separa o terminal da borda; à esquerda, a lateral.
- Maximizada, a janela passa 8 px de cada lado do monitor. Um gatilho em `WindowState` põe margem interna de 8 na raiz.

A marca e os três botões usam `IsHitTestVisibleInChrome`. Os botões chamam `SystemCommands`, então fechar passa pelo mesmo `OnClosing` de hoje. Eles ficam fora do Tab, como os do Windows; pelo teclado valem Alt+Espaço e Alt+F4. Com o mouse em cima, o de fechar usa `ErroFundo` e `ErroTexto`, que já têm par no alto contraste.

A chamada `BarraDeTitulo.Escurecer` sai da janela principal e continua em `Dialogos.Mostrar`.

Alternativas consideradas: manter a barra do Windows (sobrariam duas faixas no topo) e `WindowStyle="None"` (perde encaixe, sombra e menu do sistema).

Conferido na implementação, com o painel de verdade e um `docker` falso no terminal (Windows 10, um monitor, 100%): com o terminal à mostra, o teste de borda da janela responde nas laterais, embaixo e no canto, a janela nativa do terminal fica a 16 px da borda direita, e maximizada ela ocupa 1920×1040 sem cobrir a barra de tarefas. O restante foi validado na tela pelo usuário em 12/12. Não há registro de conferência num monitor com outra escala.

### 2. "Sessões" fora da coleção de trabalhos

"Sessões" passa a ser um botão fixo acima da lista, ligado à propriedade `Sessoes` do `PainelViewModel`, com um comando que a seleciona e mostra a aba "Trabalho". `DemandaSelecionada` continua sendo a única seleção e pode apontar para ela.

Saem as exceções: o acréscimo no fim da coleção, o caso especial do filtro e os gatilhos `EhSessoes` do item da lista. Ao selecionar "Sessões", a lista fica sem item marcado, o que já acontece hoje com um trabalho escondido pelo filtro.

Alternativa considerada: só pôr "Sessões" no começo da coleção. Menos código, mas ela rolaria com a lista e manteria as exceções.

O botão segue o padrão da `MolduraAba`: `Tag` verdadeira quando selecionada, com `AutomationProperties.ItemStatus`.

### 3. Views

| View | Pasta | O que leva |
|---|---|---|
| `Lateral` | `Features/Painel` | botões, filtro, "Sessões", lista, pé, o modelo `ItemDemanda` e o `MenuDemanda`; no código, a sincronização da seleção e um método para focar o filtro |
| `FaixaDeAbas` | `Features/Terminais` | as abas; no código, um método para focar "Trabalho" |

As duas herdam o `DataContext` da janela, sem view model próprio. Os atalhos continuam num ponto só, no `OnPreviewKeyDown` da janela. A barra de título e o rodapé são pequenos e ficam no `MainWindow.xaml`.

`MaisAcoes_Click` passa a ser usado pela lateral e pelo detalhe, então o corpo vai sem mudança para um método estático em `Compartilhado`. O conversor `BoolParaVisibilidade`, hoje repetido em duas janelas, vai para o `Tema.xaml`.

O detalhe continua no `MainWindow.xaml`: `cards-e-sessoes` vai redesenhá-lo, e separá-lo agora seria mexer duas vezes nas mesmas linhas.

### 4. Indicador e contagem

O indicador da aba usa `TerminalAberto.Ativo`, o mesmo critério das linhas de sessão, e por isso `Ativo` passa a notificar a mudança de estado. O estilo `PontoTerminal` lê uma propriedade chamada `TerminalAberto`, que a aba não tem; ele passa a aceitar também a `Tag` do ponto, sem duplicar o estilo.

O texto do rodapé é uma propriedade de `AbasDeTerminal`, avisada junto com o evento `Mudou`. Fica ali, e não no view model, para ser testada sem tela.

O ícone do agente na aba fica para `cards-e-sessoes`, com as cores de cada um. Hoje o título já começa com o nome dele.

### 5. Medidas

Barra de título 48, abas 36, rodapé 26, lateral 260 com mínimo de 220 (mantida a divisória). A margem do detalhe passa a 24. Os tamanhos de texto não mudam. Ícones da Segoe MDL2 Assets, que já é a fonte de ícones do painel.

## Risks / Trade-offs

- **O teste da borda foi feito com uma janela nativa genérica, a 100%** → conferir com o terminal de verdade e, se houver, num monitor com outra escala, antes de seguir para o resto (tarefa 1.2).
- **A folga de 6 px deixa uma faixa do fundo do painel à direita do terminal** → as duas cores são quase iguais; conferir na captura.
- **Mudar a lateral de arquivo pode quebrar a seleção, o foco ou os atalhos sem erro de compilação** → a separação é feita sozinha, antes do visual novo, e conferida com um roteiro (tarefa 2.4).
- **Trocar de aba ou de view não pode tirar o terminal da árvore visual** → `AreaTerminais` continua no `MainWindow.xaml`, na mesma célula do detalhe.
- **A lateral mais estreita corta títulos longos** → já há reticências, e a divisória continua.
