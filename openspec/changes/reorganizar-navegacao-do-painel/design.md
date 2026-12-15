# Design

## Context

Motivação e escopo: ver `proposal.md`. Requisitos: ver `specs/`.

- A navegação de hoje é uma seleção só: `DemandaSelecionada`. "Sessões" é um `DemandaItem` com a chave sentinela `"\u0001sessoes"` e `EhSessoes = true`, e o `Detalhe.xaml` escolhe o modelo perguntando `DemandaSelecionada.EhSessoes`. Nulo mostra o avião.
- A lateral (`Lateral.xaml`) tem o botão "Novo trabalho", o filtro, o botão "Sessões" (estilo `BotaoSessoes`), o `ListBox` de trabalhos com o menu "Mais ações" e, no pé, "Mostrar arquivados" e "Configurações". O `Lateral.xaml.cs` sincroniza a seleção do `ListBox` com o view model e volta para a aba fixa a cada clique ou tecla na lista.
- A aba fixa se chama "Trabalho". O nome está em `AbasDeTerminal.MostrandoTrabalho`, `MostrarTrabalho()` e no comando `MostrarTrabalhoCommand` do `PainelViewModel`.
- Ctrl+N chama `NovaDemandaCommand`, e Ctrl+F chama `Lateral.FocarFiltro()`, os dois no `MainWindow.xaml.cs`.
- Já existem e continuam como estão: os modelos `LinhaSessao`, `LinhaLancamento` e `BaiaRepositorio`, o `FiltroDemandas`, o `FiltroSessoes`, o `VisaoAgrupada`, o `MaisAcoes` e o `SincronizacaoColecao`.
- Referência visual: os três mockups anexados na conversa (Sessões, lista de Trabalhos, detalhe do trabalho). Onde contradizem uma spec, vale a spec.

## Goals / Non-Goals

**Goals:**

- Uma noção explícita de "seção à mostra" no view model, no lugar da seleção sentinela.
- Sessões e Trabalhos com o mesmo esqueleto de tela, sem um controle novo genérico.
- Seções agênticas acionáveis, que não exigem mexer na navegação quando ganharem funcionalidade.

**Non-Goals:**

- Qualquer modelo de dados, serviço ou view de agentes, workflows e execuções.
- Lembrar a última seção entre aberturas do painel.
- Atalhos para trocar de seção ou para voltar do detalhe.
- Recolher a lateral.

## Decisions

### 1. Enum `Secao` e `DemandaSelecionada` só dentro de Trabalhos

O `PainelViewModel` ganha `Secao` (`Sessoes`, `Trabalhos`, `Agentes`, `Workflows`, `Execucoes`), com `[ObservableProperty] Secao _secao = Secao.Sessoes`, e um `MostrarSecaoCommand(Secao)` que:

1. troca a seção;
2. zera `DemandaSelecionada`, para que acionar "Trabalhos" sempre mostre a lista, inclusive estando no detalhe;
3. chama `Abas.MostrarPainel()`.

Dentro de Trabalhos, `DemandaSelecionada` nulo é a lista e um item é o detalhe. Fora de Trabalhos, ela fica nula.

- `MostrarSessoesCommand` sai: o botão usa `MostrarSecaoCommand` com `Secao.Sessoes`.
- `SelecionarPorChave`, usado ao criar um trabalho, passa a pôr `Secao.Trabalhos` antes de selecionar.
- A marca "DataPilot" chama `MostrarSecaoCommand(Secao.Sessoes)`.
- `EhSessoes`, `ChaveSessoes` e o parâmetro `sessoes` do construtor do `DemandaItem` saem. A lista fora de trabalhos passa para um `SessoesItem` próprio, com as coleções `Itens` e `Lancamentos`, a quantidade e o `NovaSessaoCommand`. O `DemandaItem` fica só com o que é de um trabalho.

Alternativas consideradas:

- Manter o sentinela e pôr outros sentinelas para as seções novas: cada seção agêntica viraria um `DemandaItem` falso.
- Uma pilha de navegação genérica: não há nada que a peça hoje, além de voltar do detalhe.

### 2. Lateral com botões, e a seção marcada por um conversor de igualdade

Cada entrada é um `Button` com o estilo de hoje, `BotaoSessoes`, renomeado para `BotaoNavegacao`, com `Command="{Binding MostrarSecaoCommand}"` e `CommandParameter="{x:Static painel:Secao.X}"`. A marcação de selecionado continua no `Tag`, ligado a `Secao` por um conversor `IgualA` (novo em `Compartilhado`, no mesmo formato de `TodosVerdadeiros`), com o mesmo `x:Static` como `ConverterParameter`.

Os títulos dos grupos, "IA INTERATIVA" e "IA AGÊNTICA", são `TextBlock` com o estilo `TextoMeta`, como o "Meus trabalhos" de hoje. A quantidade de sessões e o indicador de terminal aberto ficam à direita de "Sessões"; o indicador também aparece em "Trabalhos", vindo de qualquer trabalho com terminal aberto.

Sai do `Lateral.xaml.cs` tudo o que era do `ListBox`: sincronização de seleção, `PreviewMouseLeftButtonDown`, `PreviewKeyDown` e o `FocarFiltro`.

Alternativas consideradas:

- `ListBox` de seções: exige sincronização de seleção como a que está saindo, e setas em vez de Tab mudam o padrão de teclado da janela.
- `RadioButton`: a semântica é de escolha de opção, e o leitor de tela anunciaria "botão de opção" para algo que é navegação.
- Cinco propriedades booleanas (`EmSessoes`, `EmTrabalhos`...): mais código no view model e mais uma notificação por seção nova.

### 3. Seções como painéis irmãos no `Detalhe.xaml`, não como modelos

O `ContentControl` que troca de modelo dá lugar a três painéis irmãos na raiz do `Detalhe`, cada um visível só com a sua seção, por uma propriedade do `PainelViewModel` (`MostrandoSessoes`, `MostrandoListaDeTrabalhos`, `MostrandoDetalheDoTrabalho`, `MostrandoEmBreve`) e o `BoolParaVisibilidade`:

- **Sessões**: o conteúdo atual de `DetalheSessoes`, ligado a `Sessoes`.
- **Trabalhos**: a lista, visível com `DemandaSelecionada` nula, e o detalhe, que é o `ContentControl` com o modelo `DetalheDemanda` ligado a `DemandaSelecionada`.
- **Em breve**: um só painel para as três seções agênticas, com o título vindo de `TituloSecao` (decisão 6) e o texto "Em breve".

O motivo é o Ctrl+F: com os campos de filtro fora de `DataTemplate`, eles têm `x:Name` acessível e o `Detalhe` expõe `FocarFiltro()`, que foca `CampoFiltroRotulo` ou `CampoFiltroTrabalhos` conforme a seção e não faz nada no detalhe nem nas seções em breve. Os modelos de linha e de card continuam como `DataTemplate`.

Alternativa considerada: manter o `ContentControl` com um modelo por seção e procurar o campo com `ContentTemplate.FindName` ou percorrendo a árvore visual. Funciona, mas depende de o modelo já estar aplicado e é mais difícil de ler.

### 4. Cabeçalho repetido, sem controle novo

Sessões e Trabalhos usam a mesma marcação: uma linha com o título (`TamIdentificador`, `SemiBold`) e o botão principal (`BotaoPrincipal`) à direita, e abaixo uma linha com o campo de filtro (largura 330, ícone de lupa e texto de espera) e a `CheckBox`. São duas cópias da mesma estrutura no mesmo arquivo, com bindings diferentes.

O campo com texto de espera já existe duas vezes hoje (lateral e Sessões) e continua existindo duas vezes, as duas agora no `Detalhe.xaml`.

Alternativa considerada: um `UserControl` `CabecalhoSecao` com propriedades de dependência para título, comando, texto do filtro e caixa de seleção. Para duas telas, a quantidade de código das propriedades passa a da marcação repetida. Vale extrair quando a primeira seção agêntica ganhar tela.

### 5. Linha do trabalho: botão da linha e "Mais ações" lado a lado

Cada linha é um `Grid` com dois botões irmãos, no mesmo padrão da aba de terminal em `FaixaDeAbas.xaml`:

- um `Button` que ocupa a linha inteira e entra no trabalho (`DemandaSelecionada = item`), com o ícone de pasta, o título, o resumo, o tempo, o indicador e a seta;
- o botão "Mais ações" por cima, à direita, antes da seta, com o `MenuDemanda` de hoje.

Não há botão dentro de botão, então Tab passa pelos dois e Shift+F10 continua abrindo o menu. A lista é um `ItemsControl` (sem seleção), com o filtro aplicado pelo `DemandasFiltradas` de hoje.

O cabeçalho do detalhe ganha o link "Todos os trabalhos" (`BotaoDiscreto` com ícone de seta, que zera `DemandaSelecionada`) e o mesmo botão "Mais ações" ao lado de "Vincular repositório". `MenuDemanda` e o modelo da linha saem do `Lateral.xaml` para os recursos do `Detalhe.xaml`.

Alternativa considerada: `ListBox` com `ItemTrilho`. A seleção não teria função, porque entrar no trabalho já troca de tela.

### 6. Aba fixa com o nome da seção

`AbasDeTerminal` continua sem saber de seções: `MostrandoTrabalho` vira `MostrandoPainel` e `MostrarTrabalho()` vira `MostrarPainel()`, junto com o comando do `PainelViewModel` e os usos em `MainWindow.xaml.cs` e nos testes. Um nome que diz "Trabalho" ficaria errado em quatro das cinco seções.

O `PainelViewModel` expõe `TituloSecao` e `IconeSecao`, calculados a partir de `Secao`, e notificados por `[NotifyPropertyChangedFor]`. A `FaixaDeAbas` liga o texto, o ícone e o nome acessível da aba fixa a eles. O painel "Em breve" usa o mesmo `TituloSecao`.

### 7. Tempo do trabalho a partir da sessão mais recente

`DemandaNaVisao` ganha `Tempo`, com `RegrasExibicao.TempoDecorrido(RegrasExibicao.Idade(...))` sobre a data que `VisaoAgrupada.MaisRecente` já calcula para ordenar. Sem sessões, `Tempo` fica vazio. O `DemandaItem` copia para uma propriedade `Tempo`. Lançamentos pendentes continuam fora, como na ordem.

### 8. Trabalho aberto que sai da lista

No fim do `Aplicar`, se `DemandaSelecionada` não estiver mais em `Demandas` (deletado, ou arquivado com "Mostrar arquivados" desligado), ela passa a nulo e a tela volta para a lista. O filtro de texto não conta: ele só esconde linhas da lista e não afeta o detalhe aberto.

### 9. Atalhos

- Ctrl+N passa a executar `Sessoes.NovaSessaoCommand`, que já pede a pasta e depois o agente. O botão da lateral usa o mesmo comando e mostra "Nova sessão (Ctrl+N)" na dica. "Novo trabalho" perde o atalho da dica.
- Ctrl+F passa a chamar `Detalhe.FocarFiltro()` (decisão 3). Se o terminal estiver à mostra, antes mostra a aba fixa, para o campo estar visível.

## Risks / Trade-offs

- [Trocar de trabalho passa a custar dois cliques, entrar e voltar, em vez de um] → Aceito na escolha da opção (A). Acionar "Trabalhos" na lateral também volta para a lista, de qualquer tela.
- [Ctrl+N muda de sentido para quem já usa o painel] → A dica do botão da lateral mostra o atalho, e o comportamento novo, nova sessão, é o mais frequente.
- [Painéis ocultos continuam com bindings ativos] → São três painéis com as coleções que já existem hoje; o custo não muda em relação aos modelos atuais.
- [Duas cópias do cabeçalho podem divergir] → Ficam no mesmo arquivo, lado a lado; a extração fica para quando houver a terceira tela (decisão 4).
- [Testes do `AbasDeTerminal` dependem dos nomes] → A renomeação é mecânica e entra na mesma tarefa que muda a classe.

## Migration Plan

Sem migração: o arquivo de dados, a pasta de status e os scripts não mudam. Voltar atrás é reverter o commit.
