# Proposal

## Why

O painel nasceu para criar e retomar terminais de IA, e a lateral ainda é uma lista de trabalhos com "Sessões" pendurada em cima. O próximo passo do DataPilot é o modo agêntico (agentes, workflows e execuções), e ele precisa de lugar na navegação. Esta change faz de Sessões e Trabalhos duas seções iguais entre outras, com o mesmo padrão de tela, e reserva as seções agênticas sem funcionalidade.

## What Changes

- A lateral passa a ser só navegação: o botão **Nova sessão**, o grupo **IA interativa** (Sessões e Trabalhos, cada um com a quantidade), o grupo **IA agêntica** (Agentes, Workflows, Execuções) e, no pé, Configurações. A lista de trabalhos, o filtro e "Mostrar arquivados" saem da lateral.
- **Sessões** e **Trabalhos** ganham o mesmo cabeçalho: título, ação principal à direita ("Nova sessão" / "Novo trabalho") e uma barra com o filtro e a caixa de seleção ("Mostrar antigas" / "Mostrar arquivados").
- **Trabalhos** mostra a lista de trabalhos na área principal. Cada linha tem o título, o resumo, o tempo da sessão mais recente, o indicador de terminal aberto, o menu "Mais ações" e a seta para entrar. Entrar abre o detalhe de hoje, com os cards de repositório, o link "Todos os trabalhos" para voltar e o menu "Mais ações" também no cabeçalho.
- **Agentes**, **Workflows** e **Execuções** podem ser acionadas e mostram só o título e "Em breve".
- A aba fixa da faixa deixa de se chamar "Trabalho" e passa a ter o nome e o ícone da seção à mostra.
- O painel abre em Sessões, e a marca "DataPilot" leva a Sessões. A tela do avião, sem nada selecionado, deixa de existir.
- **BREAKING** (atalho): Ctrl+N passa a abrir uma nova sessão sem trabalho, a ação principal da lateral, em vez de um novo trabalho. Ctrl+F foca o filtro da seção à mostra.

Do mockup, ficam de fora:

- O ponto verde em "Execuções": a seção ainda não faz nada, então não mostra estado. O indicador de terminal aberto aparece em "Sessões" e "Trabalhos".
- O separador "·" no resumo do trabalho: continua a vírgula de hoje.

Fica para changes futuras: qualquer funcionalidade de agentes, workflows e execuções, e atalhos de navegação entre seções.

## Capabilities

### New Capabilities

- `navegacao-do-painel`: as seções da lateral, a seção à mostra, a aba fixa com o nome da seção e as seções ainda sem funcionalidade.

### Modified Capabilities

- `lista-de-sessoes`: a tela passa a ser por seção; a lista de trabalhos e o filtro vão para a área principal; "Sessões" deixa de ser uma entrada acima dos trabalhos; o trabalho ganha o tempo da sessão mais recente e o menu também no detalhe; sai o estado "nenhuma demanda selecionada".
- `terminais-do-painel`: a aba fixa deixa de ser "Trabalho" e passa a ser a da seção; acionar uma seção ou um trabalho volta para ela.
- `padroes-de-interface`: Ctrl+N abre nova sessão e Ctrl+F foca o filtro da seção; o nome da ação de criar e da entrada fixa.
- `demandas`: a demanda `sem-demanda` passa a ser a seção "Sessões"; "Mostrar arquivados" fica na tela de Trabalhos.

## Impact

- `Features/Painel`: `Lateral.xaml` e `.cs` (viram navegação), `Detalhe.xaml` (escolha da tela por seção, lista de trabalhos, "Em breve", voltar), `PainelViewModel.cs` (seção à mostra, fim da seleção sentinela de "Sessões"), `MainWindow.xaml.cs` (Ctrl+N, Ctrl+F e a marca), `Itens/DemandaItem.cs`, `Itens/SessoesItem.cs` (novo, a lista fora de trabalhos) e `Visao/VisaoAgrupada.cs` (tempo da sessão mais recente).
- `Features/Terminais`: `FaixaDeAbas.xaml` e `AbasDeTerminal.cs` (nome da aba fixa).
- `Compartilhado`: um conversor de igualdade para marcar a seção à mostra.
- Testes de `AbasDeTerminal` e de `VisaoAgrupada`; `docs/desenvolvimento.md` e `docs/arquitetura.md`.
- Nenhum pacote novo. Arquivo de dados, sessões, scripts e container não mudam.
