# Tasks

## 1. Separação do detalhe, sem mudar o visual

- [x] 1.1 Criar `Features/Painel/Detalhe` com os modelos, os menus, a tela inicial e os dois métodos de evento (decisão 1 do design), mantendo a faixa de mensagens e a `AreaTerminais` no `MainWindow.xaml`. Verificar que a solução compila e que não sobra recurso, `x:Name` ou `using` sem uso no `MainWindow`
- [x] 1.2 Conferir com os dados de exemplo (roteiros de `docs/desenvolvimento.md`): selecionar um trabalho e "Sessões", voltar ao início, filtrar por rótulo e limpar com Esc, abrir os menus pelo botão e por Shift+F10, retomar uma sessão, trocar de aba e voltar sem o terminal reiniciar. Tudo igual a antes

## 2. Cores e identidade do agente

- [x] 2.1 Criar as cinco cores da decisão 2 no `Cores.xaml` e no `CoresAltoContraste.xaml`. Em `CoresTests`, incluir `AgenteClaude` e `AgenteCodex` (4,5 sobre o próprio quadro, `SuperficieRebaixada`, `Superficie`, `SuperficieElevada` e `Navegacao`) e, sobre `SuperficieElevada`, `Destaque`, `DestaqueClaro` e `BordaControle` (3,0). Verificar com `dotnet test --filter CoresTests`
- [x] 2.2 Criar `SeloAgente` e `NomeAgente` no `Tema.xaml` (decisão 3). Verificar que Claude e Codex aparecem com símbolo e cor diferentes
- [x] 2.3 Incluir `Agente` no `ComandoTerminal` e expô-lo em texto no `TerminalAberto`. Testar que uma sessão nova e uma retomada levam o agente certo, nos dois agentes. Verificar com `dotnet test DataPilot.slnx`

## 3. Cards e linhas

- [x] 3.1 Refazer a linha da sessão e a do lançamento (decisão 5). Verificar no card e em "Sessões": com e sem rótulo, rótulo de 40 caracteres na largura mínima da janela, identificador inválido com o motivo à vista e lançamento pendente com "aguardando a primeira mensagem"
- [x] 3.2 Refazer o card de repositório com o botão tracejado (decisão 4). Verificar com change e progresso, sem change, change não encontrada, repositório sem sessão e trabalho arquivado
- [x] 3.3 Criar o conversor `LarguraDoCard`, com teste para 1079, 1080 e 1081, e ligar ao `WrapPanel` (decisão 6). Verificar que os cards passam a duas colunas e voltam a uma ao mudar a janela e a divisória da lateral, sem rolagem horizontal
- [x] 3.4 Pôr o ícone em **Vincular repositório** e deixar **Nova sessão**, em "Sessões", como botão principal com ícone. Verificar que os dois funcionam pelo mouse e pelo teclado

## 4. Abas

- [x] 4.1 Pôr o símbolo do agente na aba, entre o indicador e o título. Verificar com uma aba do Claude e uma do Codex, em execução e encerradas
- [x] 4.2 Verificar com quinze abas que o indicador e o símbolo continuam à vista e que a dica mostra o título inteiro

## 5. Diálogo Nova sessão

- [x] 5.1 Trocar `EscolhaBotao` por `EscolhaAgente` e refazer a escolha (decisão 7). Verificar que o Claude vem escolhido, que Tab, setas e Espaço trocam o agente, que um rótulo inválido mantém o diálogo aberto com o erro, e que Enter e Esc funcionam como antes

## 6. Conferência e documentação

- [x] 6.1 Percorrer o detalhe e o diálogo só com o teclado: a ordem do Tab segue a tela e o foco é sempre visível, inclusive no botão tracejado
- [ ] 6.2 Ligar o alto contraste do Windows com o painel aberto: cards, linhas, símbolos, abas e a opção escolhida no diálogo ficam legíveis
- [x] 6.3 Atualizar "Organização da tela" e os roteiros que citam os cards em `docs/desenvolvimento.md`, e a linha de `Features/Painel` em `docs/arquitetura.md`
- [x] 6.4 Refazer as seis imagens de `docs/imagens` com os dados de exemplo (decisão 8) e conferir os textos alternativos do `README.md`. Verificar que nenhuma mostra dado real nem o visual antigo
- [x] 6.5 Rodar `dotnet test DataPilot.slnx` e `openspec validate cards-e-sessoes --strict`
