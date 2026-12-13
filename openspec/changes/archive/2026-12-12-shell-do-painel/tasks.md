# Tasks

## 1. Barra de título

- [x] 1.1 No `MainWindow.xaml`, trocar a barra superior pela barra de 48 com `WindowChrome` (decisão 1 do design): marca com o avião e "DataPilot", os três botões, a margem interna ao maximizar e a folga de 6 à direita dos terminais. Mover a engrenagem só em 3.2. Tirar `BarraDeTitulo.Escurecer` da janela principal no `App.xaml.cs`. Verificar que a solução compila e que arrastar, duplo clique, Alt+Espaço, botão direito, Win+setas, minimizar, maximizar, restaurar e fechar funcionam
- [x] 1.2 Com um terminal de verdade à mostra, redimensionar pelas quatro bordas e pelos cantos, e maximizar. Verificar que o terminal acompanha, que nada fica cortado nem cobre a barra de tarefas e, se houver outro monitor, que o mesmo vale na escala dele. Anotar o resultado no design. Se a borda não funcionar com o terminal, parar e rever a decisão 1

## 2. Separação em views, sem mudar o visual

- [x] 2.1 Mover `BoolParaVisibilidade` para o `Tema.xaml` (sai do `MainWindow.xaml` e do `VincularRepositorioWindow.xaml`) e o corpo de `MaisAcoes_Click` para um método estático em `Compartilhado`. Verificar que os menus "Mais ações" do trabalho, do repositório e do lançamento abrem alinhados ao botão, e pelo Shift+F10
- [x] 2.2 Criar `Features/Painel/Lateral` com tudo da coluna esquerda e o código que só ela usa (decisão 3). Verificar que Ctrl+F foca o filtro e Esc o limpa
- [x] 2.3 Criar `Features/Terminais/FaixaDeAbas` com as abas. Verificar que Ctrl+Tab passa por todas e que, ao voltar para "Trabalho" a partir de um terminal, o foco sai dele
- [x] 2.4 Conferir a separação com os dados de exemplo (roteiros de `docs/desenvolvimento.md`): selecionar pelo mouse e pelas setas, clicar no trabalho já selecionado com um terminal à mostra, filtrar, arquivar e mostrar arquivados, fechar aba. Tudo igual a antes. Rodar `dotnet test DataPilot.slnx`

## 3. Lateral

- [x] 3.1 No `PainelViewModel`, expor `Sessoes`, criar o comando que a seleciona e tirá-la da coleção `Demandas`, com as exceções que existiam para ela (decisão 2). Verificar que a seleção se mantém em "Sessões" quando a tela é atualizada, e que "Início" e a criação de um trabalho continuam funcionando
- [x] 3.2 Montar a ordem nova: Novo trabalho, filtro, "Sessões" com ícone e quantidade, título "Meus trabalhos", lista e, no pé, Mostrar arquivados e Configurações, que sai da barra de título. Verificar que, com muitos trabalhos, só a lista rola
- [x] 3.3 Aplicar ao item selecionado a barra azul à esquerda, em "Sessões" e nos trabalhos, o ícone de pasta nos trabalhos e a largura de 260 (mínimo 220). Verificar no tema escuro e no alto contraste que o item selecionado se distingue

## 4. Abas e rodapé

- [x] 4.1 Refazer o estilo da aba: altura 36, fundo próprio e linha azul em cima na aba à mostra, ícone em "Trabalho". Verificar com uma, cinco e quinze abas que elas encolhem e a dica mostra o título inteiro
- [x] 4.2 Fazer `Ativo` notificar em `TerminalAberto` e pôr o indicador na aba, com o `PontoTerminal` (decisão 4). Verificar que fica verde ao abrir e cinza quando o agente encerra
- [x] 4.3 Criar em `AbasDeTerminal` o texto da contagem, com testes em `AbasDeTerminalTests`: nenhum, um, dois com um encerrado, e o aviso de mudança ao abrir, encerrar e fechar. Verificar com `dotnet test --filter AbasDeTerminal`
- [x] 4.4 Pôr o rodapé de 26 com a contagem no `MainWindow.xaml` e passar a margem do detalhe para 24. Verificar que o número muda sem trocar de tela

## 5. Conferência e documentação

- [x] 5.1 Percorrer a janela só com o teclado: a ordem do Tab segue a tela, o foco é sempre visível e "Sessões" abre com Enter e Espaço
- [x] 5.2 Ligar o alto contraste com o painel aberto: barra de título, lateral, abas e rodapé usam as cores do sistema
- [x] 5.3 Com dois terminais de verdade: digitar, trocar de aba, fechar uma aba, fechar o painel pelo botão novo e cancelar, depois confirmar. Nenhum processo `OpenConsole.exe` sobra
- [x] 5.4 Atualizar "Organização da tela" em `docs/desenvolvimento.md` e as linhas de `Features/Painel`, `Features/Terminais` e `Compartilhado` em `docs/arquitetura.md`. Verificar que os docs não dizem mais que "Sessões" fica no fim
- [x] 5.5 Rodar `dotnet test DataPilot.slnx` e `openspec validate shell-do-painel --strict`
