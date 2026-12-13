# Design

## Context

Motivação e escopo: ver `proposal.md`. Requisitos: ver `specs/`.

- O detalhe do trabalho e o de "Sessões" são modelos dentro do `MainWindow.xaml`, quase metade do arquivo. `shell-do-painel` os deixou ali para serem movidos agora, junto com o redesenho.
- A linha da sessão é um modelo só, usado no card e em "Sessões". A do lançamento pendente é outro, com as mesmas colunas.
- O rótulo fica num `StackPanel` horizontal, que dá largura infinita ao texto: as reticências já configuradas nunca aparecem.
- O agente chega à tela como texto ("Claude", "Codex") em `SessaoItem` e `LancamentoItem`. A aba só tem o título pronto.
- No alto contraste, `Destaque`, `DestaqueClaro` e `Selecao` são a mesma cor. Texto em `DestaqueClaro` sobre `Selecao`, como no mockup, sumiria.
- Referência visual: mockups 01, 03, 04 e 06 do pacote de modernização. Onde contradizem uma spec, vale a spec.

O visual foi montado em 12/12 num projeto WPF descartável, com o `Tema.xaml` e as cores do painel, em 830, 1100 e 1600 de largura, no tema escuro e com as cores do sistema. As medidas e os contrastes abaixo saíram dele.

## Goals / Non-Goals

**Goals:**

- Distinguir repositórios, sessões e agentes de relance, com as mesmas ações nos mesmos lugares.
- `MainWindow.xaml` só com a moldura, as mensagens e os terminais.

**Non-Goals:**

- Mudar view models além do agente na aba.
- Animações, sombra ou efeito 3D.
- Redesenhar os outros diálogos, que já usam o tema.
- Imagens do terminal no README.

## Decisions

### 1. Uma view para o detalhe

`Features/Painel/Detalhe.xaml` leva os modelos do trabalho, do repositório, da sessão e do lançamento, os menus `MenuLancamento` e `MenuRepositorio`, o `ContentControl` que escolhe entre trabalho e "Sessões" e a tela inicial com o avião. No código vão `CampoFiltroRotulo_PreviewKeyDown` e `MaisAcoes_Click`. Ela herda o `DataContext` da janela, como a `Lateral`.

A faixa de mensagens e a `AreaTerminais` continuam no `MainWindow.xaml`. Mover a área dos terminais tiraria o terminal da árvore visual e o reiniciaria. A margem de 24 e o gatilho que esconde o detalhe quando há um terminal à mostra ficam no uso da view.

Alternativa considerada: uma view por card e por linha. Os modelos bastam, são usados num arquivo só e não têm código.

### 2. Cores

Cinco chaves novas, nos dois dicionários:

| Nome | Tema escuro | Alto contraste | Uso |
|---|---|---|---|
| `FundoCard` | degradê de `#253144` para `#171E29` | `Window` | card de repositório |
| `AgenteClaude` | `#D9A183` | `WindowText` | símbolo e nome do Claude |
| `AgenteClaudeFundo` | `#3A2D2B` | `Window` | quadro do símbolo |
| `AgenteCodex` | `#9DB5FF` | `WindowText` | símbolo e nome do Codex |
| `AgenteCodexFundo` | `#24344F` | `Window` | quadro do símbolo |

Contraste medido: o nome do Claude dá no mínimo 5,85:1 e o do Codex 6,25:1, entre o quadro e as superfícies em que aparecem. Na ponta mais clara do card, o texto secundário dá 5,11:1, a barra de progresso 4,15:1 e o contorno de controle 3,13:1.

`AgenteCodex` repete o valor de `DestaqueClaro`, e `AgenteCodexFundo` o de `Selecao`, mas o papel é outro: no alto contraste aqueles viram a cor de seleção.

Ficam de fora a camada deslocada e o filete do mockup: sobre o `Fundo`, uma sombra quase preta dá 1,07:1 e não se vê.

### 3. Símbolo e nome do agente

Dois estilos no `Tema.xaml`:

- `SeloAgente`: quadro de 28 com raio 8 e o símbolo. O agente vem pela `Tag`, com o Claude como padrão e um gatilho para "Codex".
- `NomeAgente`: `TextBlock` com a cor do agente, por gatilho no próprio texto.

Símbolos da Segoe MDL2 Assets, já usada no painel: balão de conversa (`E8BD`) para o Claude e janela de comando (`E756`) para o Codex. O estilo `Icone` já os tira dos leitores de tela.

**Revisto em 12/12, a pedido do usuário:** a aba ficou sem o símbolo. O indicador fica à esquerda, o título no centro, e o destaque do mouse cobre a aba inteira, com o botão de fechar. O campo `Agente` deixou de ser necessário. O plano original era este:

Na aba, só o símbolo, sem quadro, entre o indicador e o título. Ele usa a mesma cor e o mesmo gatilho. O título não muda.

Para a aba saber o agente, `ComandoTerminal` ganha o campo `Agente`, e `TerminalAberto` expõe `Agente` com `Agentes.Nome`, em texto como nas linhas. Tirar o agente do começo do título seria mais curto, mas quebraria em silêncio se o formato do título mudasse.

### 4. Card de repositório

De cima para baixo, com raio 12, padding 16 e contorno `Linha`:

1. Ícone (`F158`, em `DestaqueClaro`, 20), nome e, abaixo dele, a change. À direita, "Mais ações". Sem change, só o nome.
2. Barra de progresso na largura do card, com o texto à direita. Sem barra ("change não encontrada" e os outros casos), o texto fica à esquerda.
3. Divisória e as linhas das sessões e dos lançamentos.
4. **Nova sessão**, tracejado, na largura do card. Trabalho arquivado não mostra, como hoje.

O menu de contexto e o Shift+F10 continuam no cabeçalho. O botão tracejado precisa de modelo próprio, porque o `Border` do WPF não tem traço: um `Rectangle` com `StrokeDashArray` em `BordaControle`. Mouse em cima, foco e desabilitado seguem o botão padrão.

O card não reage ao mouse: não é clicável, e o destaque sugeriria que é.

### 5. Linha da sessão

A ordem da spec não muda: indicador, agente (símbolo e nome), rótulo, tempo e ações. Cada linha tem fundo `SuperficieRebaixada`, contorno `Linha`, raio 8, altura mínima de 46 e 8 de distância para a seguinte. "Retomar" e "Abrir" mantêm o botão padrão; a versão azulada do mockup cairia no problema de alto contraste descrito acima.

O rótulo sai do `StackPanel` para um painel que limita a largura, e as reticências passam a funcionar. No lançamento, "aguardando a primeira mensagem" vai para baixo do rótulo: ao lado dele não cabe em duas colunas. Os dois modelos mantêm as mesmas larguras de coluna, para alinhar.

"Sessões" usa os mesmos modelos, numa coluna só, sem card em volta.

### 6. Duas colunas

O `ItemsControl` dos cards usa um `WrapPanel`, com `ItemWidth` ligado à largura do próprio `ItemsControl` por um conversor, `LarguraDoCard`: a partir de 1080, metade da largura; abaixo, a largura toda. Com 1080, cada card deixa perto de 150 para o rótulo.

A distância de 16 entre os cards é a margem direita e inferior de cada um, compensada por margem direita de -16 no `ItemsControl`.

Conferido no protótipo, aumentando e diminuindo a largura: 700, 868 e 1068 dão uma coluna; 1118, 1268 e 1568, duas. Na janela padrão (1140) fica uma; as duas aparecem a partir de cerca de 1400.

Alternativas consideradas:

- **`UniformGrid`:** todas as linhas ficam com a altura do card mais alto.
- **Código no `SizeChanged`:** faz o mesmo, mas sem teste automático. O conversor segue o padrão do `TodosVerdadeiros`.

### 7. Diálogo Nova sessão

Os dois `RadioButton` continuam, com o estilo novo `EscolhaAgente` no lugar do `EscolhaBotao`, que só era usado ali. Ficam lado a lado, na largura do diálogo, com 56 de altura: selo, nome e, no escolhido, a marca (`E73E`), fundo `Selecao` e contorno `Destaque` de 2. O nome fica em `Texto`, ou `SobreSelecao` no escolhido, e não na cor do agente, que sumiria sobre a seleção no alto contraste. O contorno não escolhido também ocupa 2, para o conteúdo não se mexer ao trocar.

Foco inicial, validação, Enter, Esc e a ordem dos botões não mudam.

### 8. Imagens do README

As seis telas são refeitas com os dados de exemplo, nunca com dados reais: `trabalho`, `sessoes`, `nova-sessao`, `trocar-change`, `novo-trabalho` e `excluir-sessao`. Os nomes dos arquivos não mudam. As duas da janela são feitas com 1440 de largura, para mostrar as duas colunas. Os textos alternativos são conferidos contra a imagem nova.

## Risks / Trade-offs

- **Mover o detalhe pode quebrar foco, menus ou atalhos sem erro de compilação** → a separação é feita sozinha, antes do visual novo, e conferida com um roteiro (tarefa 1.2).
- **Cada card e cada linha ocupam mais altura** → um trabalho com muitos repositórios rola mais; em janelas largas, as duas colunas compensam.
- **Em duas colunas, um card curto deixa espaço vazio ao lado de um longo** → aceito; preencher o vão exigiria um painel próprio.
- **Com muitas abas, o símbolo tira espaço do título** → a dica continua mostrando o título inteiro; conferir com quinze abas (tarefa 4.2).
- **O alto contraste foi visto só com as cores do sistema, sem ligar o modo do Windows** → conferir de verdade na tarefa 6.2, ainda sem registro de conferência ao arquivar (12/12).
