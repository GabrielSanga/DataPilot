# Proposal

## Why

O painel tem um visual claro e neutro, que contrasta com o terminal escuro que hoje ocupa a maior parte do tempo de uso. O pacote de modernização define uma identidade escura, "Graphite", e esta é a primeira de três changes que a aplicam. Ela também corrige o alto contraste: a spec o exige na janela e nos diálogos, mas desde o commit `b86d93f` só a faixa de abas o segue, e um tema escuro sem essa correção pioraria o problema.

## What Changes

- A janela, os diálogos, os menus e as dicas passam a usar o tema escuro Graphite, com azul como cor de destaque. O tema é único e não segue o modo claro ou escuro do Windows.
- A barra de título continua a do Windows, agora em modo escuro.
- Botões, campos, menus e dicas ganham cantos mais arredondados, e as barras de rolagem passam a ter estilo próprio.
- Todo o texto passa a usar a Segoe UI. A Bahnschrift sai.
- O alto contraste do Windows volta a valer para a janela inteira e os diálogos, também quando é ligado com o painel aberto.
- A posição, o tamanho e o comportamento de tudo na tela continuam iguais.

Ficam para as próximas changes:

- `shell-do-painel`: barra de título própria, lateral com "Sessões" no topo, abas e rodapé.
- `cards-e-sessoes`: cards de repositório, linhas de sessão e o diálogo Nova sessão com cards de agente.

A orquestração de agentes não faz parte de nenhuma das três.

## Capabilities

### New Capabilities

Nenhuma.

### Modified Capabilities

- `padroes-de-interface`: entram o tema escuro e o contraste mínimo de textos e controles. O requisito de alto contraste já existe e não muda; o painel volta a cumpri-lo.

## Impact

- `src/DataPilot.Wpf/Compartilhado`: `Tema.xaml`, dois dicionários de cores novos, `Dialogos.cs` e a chamada que escurece a barra de título.
- `App.xaml` e `App.xaml.cs`: ordem dos dicionários e troca para o alto contraste.
- `MainWindow.xaml`, `ConfirmacaoWindow.xaml` e `TerminalView.xaml`: só os nomes das cores e das fontes. Em `MainWindow.xaml.cs`, sai o alto contraste parcial.
- Testes: um arquivo novo para os dicionários de cores.
- `docs/desenvolvimento.md` e `docs/arquitetura.md`: descrição do tema e da fonte.
- Nenhum pacote novo. Dados, sessões, terminais, scripts e container não mudam.
