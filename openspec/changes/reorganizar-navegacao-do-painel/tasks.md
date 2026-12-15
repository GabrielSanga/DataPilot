# Tasks

## 1. Seção no view model e aba fixa

- [x] 1.1 Em `AbasDeTerminal`, renomear `MostrandoTrabalho` para `MostrandoPainel` e `MostrarTrabalho()` para `MostrarPainel()`, junto com o comando do `PainelViewModel`, os usos em `MainWindow.xaml(.cs)`, `FaixaDeAbas.xaml`, `Lateral.xaml.cs` e `AbasDeTerminalTests` (decisão 6). Verificar com `dotnet test --filter AbasDeTerminal`
- [x] 1.2 Criar o enum `Secao` em `Features/Painel` e, no `PainelViewModel`, a propriedade `Secao` (início em `Sessoes`), `TituloSecao`, `IconeSecao` e `MostrarSecaoCommand`, que troca a seção, zera `DemandaSelecionada` e mostra a aba fixa (decisão 1). Tirar `MostrarSessoesCommand`. Fazer `SelecionarPorChave` pôr `Secao.Trabalhos`. Verificar que a solução compila
- [x] 1.3 Tirar `EhSessoes`, `ChaveSessoes` e o parâmetro `sessoes` do `DemandaItem`; `_sessoes` deixa de ser atribuído a `DemandaSelecionada`. Verificar com `grep EhSessoes` que nada sobra e com `dotnet test DataPilot.slnx`
- [x] 1.4 No fim do `Aplicar`, voltar para a lista quando `DemandaSelecionada` não estiver mais em `Demandas` (decisão 8). Verificar no painel com os dados de exemplo: arquivar o trabalho aberto com "Mostrar arquivados" desligado mostra a lista; com ele ligado, o detalhe continua
- [x] 1.5 Ligar o texto, o ícone e o nome acessível da aba fixa da `FaixaDeAbas` a `TituloSecao` e `IconeSecao`. Verificar que a aba acompanha a seção e que Ctrl+Tab, saindo do último terminal, volta para ela

## 2. Tempo do trabalho

- [x] 2.1 Acrescentar `Tempo` a `DemandaNaVisao`, calculado sobre a sessão mais recente e vazio sem sessões (decisão 7), e copiar para `DemandaItem.Tempo`. Cobrir em `VisaoAgrupadaTests`: trabalho com sessão de 2 dias mostra "2 d", sem sessões fica vazio, lançamento pendente não conta. Verificar com `dotnet test --filter VisaoAgrupada`

## 3. Lateral de navegação

- [x] 3.1 Criar o conversor `IgualA` em `Compartilhado`, no formato de `TodosVerdadeiros`, com um teste em `tests/DataPilot.Tests/Compartilhado` (igual, diferente, nulo). Verificar com `dotnet test --filter IgualA`
- [x] 3.2 Refazer o `Lateral.xaml`: "Nova sessão" (`BotaoPrincipal`, comando `Sessoes.NovaSessaoCommand`, dica "Nova sessão (Ctrl+N)"), os grupos "IA INTERATIVA" e "IA AGÊNTICA" com as cinco entradas no estilo `BotaoNavegacao` (o `BotaoSessoes` renomeado), a quantidade e o indicador em "Sessões", o indicador em "Trabalhos", nenhum em "Execuções", e "Configurações" no pé (decisão 2). Tirar do `Lateral.xaml.cs` o código do `ListBox`. Verificar com o mouse e pelo teclado (Tab, Enter, Espaço) que cada entrada mostra a sua seção, fica marcada e anuncia "selecionada", e que acionar a seção já selecionada com um terminal à mostra volta para a aba fixa
- [ ] 3.3 Verificar no tema escuro e no alto contraste que a entrada selecionada se distingue e que o foco é visível em todas as entradas

## 4. Telas das seções

- [x] 4.1 Trocar o `ContentControl` da raiz do `Detalhe.xaml` por painéis irmãos por seção (decisão 3): Sessões, com o cabeçalho novo (título, "Nova sessão", "Filtrar por rótulo", "Mostrar antigas") e as linhas de hoje; e o painel "Em breve", com `TituloSecao`. Tirar o avião e a orientação de nada selecionado. Verificar que o painel abre em Sessões, que Agentes, Workflows e Execuções mostram só o título e "Em breve", e que o filtro de rótulo e "Mostrar antigas" funcionam como antes
- [x] 4.2 Montar no painel de Trabalhos a lista com o mesmo cabeçalho ("Novo trabalho", "Filtrar trabalhos", "Mostrar arquivados") e as linhas da decisão 5 (ícone, título, resumo, tempo, indicador, "Mais ações", seta), ligada a `DemandasFiltradas`, e a orientação de lista vazia. Mover `MenuDemanda` para o `Detalhe.xaml`. Verificar pelo mouse e pelo teclado: Tab passa pela linha e pelo "Mais ações", Enter entra no trabalho, Shift+F10 abre o menu sem entrar, o filtro e Esc funcionam, e "Mostrar arquivados" mostra os arquivados identificados
- [x] 4.3 No `DetalheDemanda`, acrescentar o link "Todos os trabalhos" e o "Mais ações" ao lado de "Vincular repositório". Verificar que o link volta para a lista com o filtro mantido, que acionar "Trabalhos" na lateral também volta, e que editar, arquivar e desarquivar funcionam pelo menu do detalhe
- [x] 4.4 Verificar com a janela no tamanho mínimo (820) e maximizada que os cabeçalhos não cortam o botão principal, que os cards continuam passando a duas colunas e que nenhuma tela tem rolagem horizontal

## 5. Atalhos e marca

- [x] 5.1 No `MainWindow.xaml.cs`, Ctrl+N passa a executar `Sessoes.NovaSessaoCommand`; Ctrl+F mostra a aba fixa e chama `Detalhe.FocarFiltro()`, que foca o filtro de Sessões ou de Trabalhos e não faz nada no detalhe nem nas seções em breve; a marca "DataPilot" mostra Sessões. Tirar o atalho da dica de "Novo trabalho" (decisão 9). Verificar cada atalho em cada seção, e que com o foco num terminal Ctrl+N e Ctrl+F vão para o agente

## 6. Documentação e conferência

- [x] 6.1 Atualizar "Organização da tela", o parágrafo do filtro e a tabela de ações em `docs/desenvolvimento.md`, e as linhas de `Features/Painel`, `Features/Terminais` e `Compartilhado` em `docs/arquitetura.md`. Verificar com `grep -n "Meus trabalhos\|aba \"Trabalho\"\|Ctrl+N" docs` que nada descreve a lateral ou os atalhos antigos
- [ ] 6.2 Percorrer os roteiros de `docs/desenvolvimento.md` com os dados de exemplo e dois terminais de verdade: abrir sessão pela lateral com um trabalho aberto (vai para Sessões), retomar dentro de um trabalho, trocar de seção com terminais à mostra, fechar abas e fechar o painel. Nenhum processo `OpenConsole.exe` sobra
- [x] 6.3 Rodar `dotnet test DataPilot.slnx` e `openspec validate reorganizar-navegacao-do-painel --strict`

## 7. Ajustes da revisão

- [x] 7.1 Separar `SessoesItem` do `DemandaItem` (decisão 1) e trocar os estilos de visibilidade do `Detalhe.xaml` pelas propriedades `Mostrando*` (decisão 3). Cobrir em `PainelViewModelTests` que cada seção mostra uma tela só
- [x] 7.2 Refazer a lista filtrada só quando o resultado do filtro muda, e avisar quando nenhum trabalho casa. Cobrir em `PainelViewModelTests`
- [x] 7.3 Pôr "Vincular repositório" antes de "Mais ações" na ordem do Tab, cortar o título longo do detalhe com reticências e levar o texto de espera dos filtros para o estilo de `TextBox` do `Tema.xaml`

## Workflow follow-up

- Arquivar a change com `openspec-archive-change` depois da conferência na tela.
