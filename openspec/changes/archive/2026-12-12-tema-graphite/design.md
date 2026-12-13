# Design

## Context

Motivação e escopo: ver `proposal.md`. Requisitos: ver `specs/padroes-de-interface/spec.md`.

- `Compartilhado/Tema.xaml` reúne cores, fontes e os modelos de quase todos os controles. Os estilos e as views usam as cores por `DynamicResource`, então trocar o dicionário de cores muda a tela aberta.
- As cores atuais têm papéis misturados. `Grafite` é cor de texto, fundo do botão principal, fundo de item selecionado, preenchimento da barra de progresso e contorno de foco. `GrafiteClaro` é texto secundário e borda de controle. Inverter só os valores deixaria o botão principal quase branco.
- O `TemaAltoContraste.xaml` foi removido em `b86d93f`. Sobrou um remendo no `MainWindow.xaml.cs`, que troca as cores só da faixa de abas.
- Não há estilo para a `ScrollBar`, que apareceria clara.
- O terminal é uma janela nativa com as próprias cores.
- Referência visual: mockups 01 a 06 e `02-DESIGN-SYSTEM.md` do pacote de modernização. O pacote foi escrito sem acesso ao código. Onde ele contradiz uma spec, vale a spec.

## Goals / Non-Goals

**Goals:**

- Cada cor com um papel só, para as próximas changes não precisarem renomear nada.
- Alto contraste resolvido no mesmo lugar em que o tema é definido.

**Non-Goals:**

- Mudar posição, tamanho de controle ou escala de texto. Os tamanhos maiores do pacote (título 28, corpo 14, controles de 36) entram com os layouts novos.
- Tema claro ou escolha de tema.
- Mudar as cores ou a fonte do terminal.
- Recursos que ninguém usa ainda, como gradiente de card e as cores do Claude e do Codex. Entram em `cards-e-sessoes`.

## Decisions

### 1. Trocar a direção visual de 18/11

O design de `2026-11-18-design-e-usabilidade` rejeitou lateral escura e destaque azul por dois motivos: reservar o contraste forte para o alerta do topo e não deixar o azul competir com o status "executando". O alerta e os status saíram em `2026-12-02-simplificar-status-sessoes`, então os dois motivos caíram. O terminal embutido, que é escuro, também passou a ocupar boa parte do uso.

O que continua valendo daquela direção: o verde é só do indicador de terminal aberto. A barra de progresso, que era grafite, passa a azul.

### 2. Cores com um papel cada, em dicionário próprio

`Compartilhado/Cores.xaml` guarda só as cores; o `Tema.xaml` fica com fontes, raios e estilos. Os nomes continuam em português.

| Nome | Hex | Uso | Substitui |
|---|---|---|---|
| `Fundo` | `#0D1117` | janela | `Nevoa` |
| `Navegacao` | `#151B25` | lista de trabalhos | `Trilho` |
| `Superficie` | `#1C2431` | diálogos, linhas, menus, dicas, botão secundário | `Papel` |
| `SuperficieRebaixada` | `#111823` | campo de texto, caixa de combinação, caixa de seleção | `Papel` |
| `SuperficieElevada` | `#253144` | mouse sobre botão e linha | `Realce` |
| `Linha` | `#303B4D` | divisórias, trilho do progresso | `Linha` |
| `PreenchimentoInativo` | `#303B4D` | botão pressionado e botão principal desabilitado; no alto contraste é `Window`, senão o texto sumiria | `Linha` como preenchimento |
| `BordaControle` | `#647DA4` | contorno de campos e botões, polegar da rolagem | `GrafiteClaro` como borda |
| `Texto` | `#E6EDF5` | texto | `Grafite` como texto |
| `TextoApagado` | `#94A3B8` | texto secundário | `GrafiteClaro` como texto |
| `Destaque` | `#5B8CFF` | botão principal, foco, progresso, aba à mostra, caixa marcada | `Grafite` como preenchimento |
| `DestaqueClaro` | `#9DB5FF` | botão principal com o mouse em cima | `GrafiteClaro` como preenchimento |
| `SobreDestaque` | `#0D1117` | texto sobre o destaque | `SobreGrafite` |
| `Selecao` | `#24344F` | item ativo em listas, combinações e menus | `Grafite`, `Linha` e `Realce` nesses itens |
| `SobreSelecao` | `#E6EDF5` | texto sobre a seleção | `SobreGrafite` |
| `TrilhoSelecionado` | `#24344F` | trabalho selecionado na lista | `Papel` |
| `SelecaoBorda` | transparente | contorno do trabalho selecionado no alto contraste | igual |
| `Desabilitado` | `#77869A` | controle desabilitado | igual |
| `SinalTerminalAberto` | `#34D399` | indicador de terminal aberto | igual |
| `SinalNeutro` | `#77869A` | indicador sem terminal | igual |
| `ErroFundo`, `ErroBorda`, `ErroTexto` | `#372329`, `#F87171`, `#F87171` | faixa e texto de erro | igual |
| `AvisoFundo`, `AvisoBorda`, `AvisoTexto` | `#352B20`, `#FBBF24`, `#FBBF24` | faixa de aviso | igual |

`Veu` não é usado e sai.

Diferenças em relação ao pacote, por contraste medido:

- `TextMuted` (`#77869A`) dá 4,21:1 sobre a superfície. Fica só para controle desabilitado e indicador neutro; todo texto secundário usa `#94A3B8`, cujo pior caso é 4,88:1 (sobre a seleção).
- `BorderStrong` (`#40516A`) dá no máximo 2,35:1. O contorno de controle usa `#647DA4`, cujo pior caso é 3,72:1 (sobre a superfície).
- O texto sobre o azul é escuro (5,98:1). Branco daria 3,16:1.

Alternativa considerada: copiar os XAML do pacote (`DP.Brush.*`). Rejeitada: duplicaria o `Tema.xaml`, traria nomes em inglês e dezenas de recursos sem uso.

### 3. Alto contraste trocando o dicionário de cores

`Compartilhado/CoresAltoContraste.xaml` tem as mesmas chaves, apontando para as cores do sistema. O `App` decide qual dos dois entra, ao iniciar e quando `SystemParameters.HighContrast` muda. Como os estilos usam `DynamicResource`, a janela e os diálogos abertos mudam na hora. O remendo do `MainWindow.xaml.cs` sai.

Correspondência: superfícies usam `Window`; textos, linhas e bordas, `WindowText`; destaque e seleção, `Highlight` com texto `HighlightText`; desabilitado, `GrayText`.

O trabalho selecionado é exceção: o fundo fica `Window` e a seleção aparece pelo contorno (`SelecaoBorda` em `WindowText`). As contagens e o indicador dentro do item têm cor própria e ficariam ilegíveis sobre o `Highlight`. É por isso que `TrilhoSelecionado` e `Selecao` são chaves separadas, embora tenham o mesmo valor no tema escuro.

### 4. Barra de título do Windows em modo escuro

Uma chamada a `DwmSetWindowAttribute` (atributo 20, modo escuro) no `SourceInitialized` de cada janela. São dois pontos: a janela principal, no `App`, e `Dialogos.Mostrar`, por onde passam todos os diálogos. Com o alto contraste ligado, a chamada não é feita. O retorno é ignorado: num Windows sem suporte, a barra só continua clara.

Alternativas consideradas:

- **`WindowChrome` já nesta change.** Adiado para `shell-do-painel`: depende do layout novo e de um teste com a janela nativa do terminal, que pode bloquear o redimensionamento pela borda.
- **`ThemeMode` do WPF.** Escurece a barra, mas aplica o Fluent a todos os controles e ainda é experimental no .NET 10 (`WPF0001`).

### 5. Sem biblioteca de tema

O `Tema.xaml` já tem modelo para quase tudo que a tela usa, e a decisão de não trazer pacotes de tema continua valendo. WPF-UI e Material Design trocariam esses modelos por outros, com mais risco na convivência com a janela nativa do terminal, sem ganho para este escopo.

### 6. Estilos

- **Raios:** 8 para botão, campo, caixa de combinação, menu, dica e faixas de mensagem; 6 para itens de lista; 4 para a caixa de seleção. Os valores 8 e 6 ficam como recursos no `Tema.xaml`. O contorno de foco acompanha o raio do controle.
- **Barra de rolagem:** estilo implícito de 10 px, sem setas, com polegar arredondado em `BordaControle`, nas duas orientações. Clicar no trilho continua rolando uma página.
- **Fonte:** `FonteInstrumento` e o estilo `TextoInstrumento` saem, e os textos que os usavam herdam a Segoe UI da janela. `TextoNumero` mantém os algarismos de largura fixa. A Segoe UI Variable do pacote não existe no Windows 10, que é o ambiente do painel.

### 7. Verificação

- **Teste automático** dos dois dicionários: as chaves são as mesmas, e os pares de texto e fundo da decisão 2 atingem o contraste da spec. Uma chave que falta no alto contraste só apareceria com ele ligado, por isso o teste.
- **Nome de cor errado** num `DynamicResource` não dá erro, só perde a cor. Uma busca confere que todo nome usado nos XAML existe.
- **Capturas** da janela e dos diálogos com os dados de exemplo, antes e depois. Elas não entram no repositório.

## Risks / Trade-offs

- **O estilo da rolagem pode não chegar à barra do terminal**, que é do controle da Microsoft → conferir na captura. Se não chegar, ela fica clara nesta change e o caso é anotado para `shell-do-painel`. **Conferido em 12/12:** nenhuma faixa clara aparece no terminal; sem histórico para rolar, o polegar não foi visto.
- **O contorno preto do avião da tela inicial some no fundo escuro** → o corpo é cinza e branco e deve continuar legível. Se a captura mostrar que não, pôr a imagem sobre uma superfície elevada, sem criar outro arquivo.
- **Entre esta change e a próxima, o tema novo aparece no layout antigo** → é aceitável: cada change pode ser entregue e revertida sozinha.
- **As imagens do README mostram o visual antigo**, e já estavam desatualizadas desde a saída dos status → refazer uma vez só, no fim das três changes.
- **O alto contraste ligado com o painel aberto não muda a barra de título já escurecida**, se o Windows mantiver o atributo → conferir à mão; reabrir o painel resolve.
