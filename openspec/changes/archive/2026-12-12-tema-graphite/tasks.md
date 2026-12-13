# Tasks

## 1. Cores e alto contraste

- [x] 1.1 Antes de mudar qualquer coisa, capturar com os dados de exemplo (roteiros de `docs/desenvolvimento.md`) a tela sem seleção, um trabalho, **Sessões** e cada diálogo, e guardar numa pasta temporária. Verificar que há uma captura de cada, para comparar em 4.1
- [x] 1.2 Criar `Compartilhado/Cores.xaml` com a tabela da decisão 2 do design, mesclá-lo antes do `Tema.xaml` no `App.xaml` e tirar as cores do `Tema.xaml`. Verificar que a solução compila
- [x] 1.3 Trocar os nomes antigos pelos novos em `Tema.xaml`, `MainWindow.xaml`, `ConfirmacaoWindow.xaml` e `TerminalView.xaml`, escolhendo cada um pelo papel (texto, borda ou preenchimento). Verificar com uma busca que nenhum nome antigo sobrou (`Nevoa`, `Papel`, `Trilho`, `Grafite`, `GrafiteClaro`, `SobreGrafite`, `Realce`, `Veu`) e que todo `DynamicResource` dos XAML existe em `Cores.xaml`
- [x] 1.4 Criar `Compartilhado/CoresAltoContraste.xaml` com as mesmas chaves e as cores do sistema (decisão 3). No `App.xaml.cs`, escolher o dicionário ao iniciar e quando `SystemParameters.HighContrast` mudar. Remover `AplicarAltoContraste` e `ParametrosDoSistemaMudaram` do `MainWindow.xaml.cs`. Verificar à mão: ligar e desligar o alto contraste com a janela e um diálogo abertos muda os dois na hora
- [x] 1.5 Criar `tests/DataPilot.Tests/Compartilhado/CoresTests.cs`: os dois dicionários têm as mesmas chaves; os pares de texto e fundo usados no tema escuro têm pelo menos 4,5:1; contorno de campo, foco e indicador de terminal aberto têm pelo menos 3:1. Verificar com `dotnet test --filter Cores`

## 2. Controles e fonte

- [x] 2.1 No `Tema.xaml`, criar os raios 8 e 6 como recursos e aplicá-los aos botões, campos, caixas, listas, menus, dicas e contornos de foco; no `MainWindow.xaml`, às faixas de mensagem. Verificar nas capturas que nada foi cortado nem mudou de posição
- [x] 2.2 Dar aos itens de lista, da caixa de combinação e do menu o par `Selecao` e `SobreSelecao`, e ao trabalho selecionado o `TrilhoSelecionado`. Verificar que o item ativo se distingue pelo teclado, no tema escuro e no alto contraste
- [x] 2.3 Criar o estilo implícito da `ScrollBar`, vertical e horizontal. Verificar com um trabalho de muitos repositórios: arrastar o polegar, clicar no trilho e usar a roda do mouse funcionam. Conferir também a barra do terminal e anotar o resultado no design
- [x] 2.4 Remover `FonteInstrumento` e `TextoInstrumento` e os usos no `MainWindow.xaml`; `TextoNumero` deixa de depender deles. Verificar com `grep -ri "Instrumento\|Bahnschrift" src --include=*.xaml` sem resultados

## 3. Barra de título

- [x] 3.1 Criar em `Compartilhado` a chamada que escurece a barra de título (decisão 4) e usá-la na janela principal, no `App.xaml.cs`, e em `Dialogos.Mostrar`. Verificar com o Windows em modo claro que a barra da janela e a de cada diálogo aparecem escuras, sem piscar claro ao abrir

## 4. Conferência e documentação

- [x] 4.1 Repetir as capturas de 1.1 e comparar: mesma posição de tudo, nenhuma área clara sobrando (menus, dicas, caixas abertas, rolagem, faixas de aviso e de erro) e o avião da tela inicial legível
- [x] 4.2 Conferir com um terminal de verdade: abrir uma sessão, digitar, trocar de aba, redimensionar a janela e fechar a aba. O comportamento é o mesmo de antes e nenhum processo `OpenConsole.exe` sobra
- [x] 4.3 Percorrer a janela e os diálogos só com o teclado, e conferir que o foco é sempre visível, inclusive sobre o botão principal
- [x] 4.4 Em `docs/desenvolvimento.md`, atualizar a descrição da tela, do foco, do alto contraste e da fonte; em `docs/arquitetura.md`, a linha do `Tema.xaml`, com os dicionários de cores e a barra de título. Verificar com `grep -niE "bahnschrift|grafite|cockpit" docs/*.md` sem menções ao visual antigo
- [x] 4.5 Rodar `dotnet test DataPilot.slnx` e verificar que tudo passa (644 testes antes desta change, mais os novos)
