# Tasks

## 1. Hook do container

- [x] 1.1 Reduzir o `docker/painel/hook.mjs` ao `SessionStart`: validar o agente e o `session_id`, montar `{agente, session_id, cwd}` e criar `<pasta>/<id>.json` com `writeFileSync(..., { flag: 'wx' })`. Ignorar `EEXIST` e qualquer outro evento. Tirar o mapa de status, as notificações, a checagem de "não regredir", o temporário com `rename` e o marcador `.criado`. Manter: nada na saída padrão, sempre código 0, e o comentário de regras no topo atualizado. Verificar com o grupo do hook no `verificar.sh` (1.3)
- [x] 1.2 Deixar só o `SessionStart` no `docker/painel/claude-managed-settings.json` e no `docker/painel/codex-hooks.json`, mudando a `description` deste para "registra o início de cada sessão em /status". Verificar que os dois arquivos são JSON válidos (`node -e 'JSON.parse(require("fs").readFileSync(...))'`)
- [x] 1.3 Refazer no `docker/testes/verificar.sh` os grupos `hook:`:
  - `SessionStart` cria o arquivo com exatamente `agente,session_id,cwd`;
  - um segundo `SessionStart` não altera o conteúdo nem o inode/mtime;
  - `UserPromptSubmit`, `Stop`, `Notification` e `PostToolUse` não criam arquivo;
  - nenhum `.criado` nem `.tmp` na pasta;
  - o agente `codex` grava `codex`, e um agente desconhecido não grava nada;
  - os casos atuais de identificador inválido, entrada que não é JSON, pasta inexistente e silêncio continuam.
  
  Remover `gravar_status` e os grupos de ordem, escrita atômica e notificações. Verificar rodando o script no container como no seu cabeçalho, com `Falhas: 0`
- [x] 1.4 Atualizar o comentário do `docker/entrypoint.sh` sobre o aviso ("o início das sessões do Codex não será registrado") e, em `docs/instalacao-container.md`, a atualização do container: o Codex pede confiança nos hooks de novo depois desta versão. Verificar lendo a seção atualizada

## 2. Leitura da pasta de status

- [x] 2.1 Em `src/DataPilot.Core/Sessao.cs`, remover `StatusGravado`, `StatusExibido`, `Status` e `Atualizado` do record `Sessao`, e tornar obrigatória a data de criação (`CriadaEm`). Ajustar `Constantes` se algo deixar de ser usado. Verificar que `DataPilot.Core` compila
- [x] 2.2 Em `Features/Painel/PastaDeStatus/ValidadorStatus.cs`, exigir só `agente`, `session_id` (igual ao nome do arquivo) e `cwd` começando com `/`, e ignorar os demais campos. Ajustar `ValidadorStatusTests`: arquivo do hook antigo com seis campos aceito, `status` desconhecido aceito, falta de qualquer um dos três recusada. Verificar com `dotnet test --filter ValidadorStatus`
- [x] 2.3 Em `LeitorPasta.cs`, tirar a data de início do próprio `.json` (`CreationTimeUtc`) em vez do marcador, mantendo a recusa de atalhos e o cache por (modificado, criado, tamanho). Ajustar `LeitorPastaTests`: data vinda do `.json`, marcador `.criado` ignorado (sem gerar sessão e sem mudar a data), `.json` atalho ignorado, arquivo vazio ou cortado ignorado e lido na releitura seguinte. Verificar com `dotnet test --filter LeitorPasta`
- [x] 2.4 Ajustar `VinculoAutomatico.Calcular` à data obrigatória e fazer o `Aplicar` devolver os pares (lançamento, sessão) gravados, em vez da contagem. Ajustar `VinculoAutomaticoCorrespondenciaTests`, `VinculoAutomaticoAplicacaoTests`, `VinculoPorLancamentoTests` e `Helpers/ApoioVinculoAutomatico.cs`. Verificar com `dotnet test --filter Vinculo`

## 3. Chave das abas e estado dos terminais

- [x] 3.1 No `AbrirSessaoService.RegistrarEAbrir` e no `ReabrirLancamento`, passar o id do lançamento como chave da aba do Codex novo (hoje vai `null`). Verificar em `AbrirSessaoDemandaTests` e `ReabrirLancamentoTests` que o comando do Codex novo leva o id do lançamento
- [x] 3.2 Em `TerminalAberto`, tornar a chave (`SessaoId`) alterável e observável. Em `AbasDeTerminal`, acrescentar a troca de chave (de lançamento para sessão) e a lista das chaves com aba `Ativo`. Verificar em `AbasDeTerminalTests`:
  - a troca de chave faz "Retomar" da sessão mostrar a mesma aba;
  - a lista muda ao abrir, ao fim do processo e ao fechar;
  - duas abas de Codex novo, com lançamentos diferentes, continuam separadas.
- [x] 3.3 No `PainelViewModel`, depois do `VinculoAutomatico.Aplicar`, trocar a chave das abas pelos pares devolvidos. No `AbrirLancamento`, mostrar a aba em execução do lançamento, se houver, sem chamar o serviço, como o "Retomar" já faz. Verificar com um teste de view model, ou manualmente: abrir o Codex novo, enviar a primeira mensagem, e a linha da sessão vinculada fica verde; "Retomar" nela mostra a mesma aba
- [x] 3.4 Fazer o painel reconstruir a visão quando uma aba muda de estado ou entra e sai da faixa (eventos de `TerminalAberto.Estado` e de `AbasDeTerminal.Terminais`), com a mesma rotina que já preserva a seleção. Verificar manualmente que fechar uma aba deixa o indicador cinza sem mexer na seleção

## 4. Visão e itens da lista

- [x] 4.1 Em `Features/Painel/Visao/RegrasExibicao.cs`:
  - remover `StatusExibido`, `Texto`, `Resumo`, `ExigeConfirmacao` e as constantes de inatividade;
  - `SessaoExibida` passa a ter a data de início e o booleano de terminal aberto;
  - ordenar pela data de início, da mais recente para a mais antiga;
  - `EhAntiga` passa a valer para não registradas com início há mais de 3 dias e sem terminal aberto.
  
  Reescrever `RegrasExibicaoTests` sobre essas regras, inclusive data no futuro como "agora". Verificar com `dotnet test --filter RegrasExibicao`
- [x] 4.2 Em `VisaoAgrupada.cs`:
  - receber as chaves com aba ativa;
  - usar a `criadaEm` do registro como início das sessões registradas e a data do arquivo para as demais;
  - ordenar os trabalhos pela sessão mais recente, com os sem sessões depois e os arquivados por último;
  - marcar o trabalho e "Sessões" quando alguma sessão ou lançamento tiver aba ativa;
  - trocar `TemSessaoEmAndamento` por terminal aberto;
  - remover o uso de `ResumoCabecalho` e apagar `ResumoCabecalho.cs`.
  
  Ajustar `VisaoAgrupadaTests`, `SessoesNaVisaoTests`, `LancamentoNaVisaoTests` e `ResumoEstruturadoTests` (apagar o que só cobria status). Verificar com `dotnet test --filter Visao`
- [x] 4.3 Em `Features/Painel/Itens`, apagar `Sinal.cs` e trocar o nível de sinal de `SessaoItem`, `LancamentoItem` e `DemandaItem` pelo booleano `TerminalAberto`, com o texto acessível "terminal aberto". Em `PainelViewModel.Demanda.cs`, a confirmação ao arquivar passa a dizer que o trabalho tem terminal aberto. Verificar que a solução compila e que `dotnet test` passa
- [x] 4.4 No `PainelViewModel` e no `MainWindow.xaml`, remover o alerta do topo, o resumo do cabeçalho, "Ir para a próxima" e o atalho F8. No `MainWindow.xaml` e no `Tema.xaml`:
  - o indicador redondo fica verde com terminal aberto e cinza sem;
  - o item do trabalho mostra o indicador verde só quando tem aba ativa;
  - saem as faixas e as cores por status;
  - com alto contraste, a linha com aba ativa mostra "terminal aberto" em texto.
  
  Verificar no app: F8 não faz nada, e não sobra recurso de status órfão no `Tema.xaml` (`grep -i "atencao\|aguardando\|executando" src/DataPilot.Wpf` sem resultados de status)

## 5. Documentação

- [x] 5.1 Atualizar `README.md`, `docs/PRD.md`, `docs/arquitetura.md` e `docs/desenvolvimento.md`:
  - status e alerta dão lugar ao indicador de terminal aberto;
  - o hook só registra o início;
  - a data de criação vem do `.json`, e não mais do marcador (inclusive o parágrafo do vínculo automático em `desenvolvimento.md`);
  - sai o F8.
  
  Verificar com `grep -niE "precisa de aten|aguardando voc|\.criado|F8|inativa" README.md docs/*.md` sem menções ao comportamento antigo

## 6. Verificação integrada

- [x] 6.1 Rodar `dotnet test` e o `verificar.sh` no container reconstruído (`docker compose up -d --build`, sem `-v`). Verificar que os dois terminam sem falhas
- [x] 6.2 **[manual]** No app, conferir os cenários de `lista-de-sessoes` e `vinculo-de-sessao`:
  - "Retomar" uma sessão do Claude fica verde e, ao fechar a aba, cinza;
  - o Codex novo fica verde no lançamento e continua verde depois da primeira mensagem, já como sessão;
  - `/clear` gera sessão nova em "Sessões";
  - arquivar um trabalho com aba aberta pede confirmação;
  - sessões antigas não registradas ficam ocultas até "Mostrar antigas", exceto com aba aberta.

## Workflow follow-up

- Arquivar a change `terminal-embutido` antes de arquivar esta, porque os deltas de `padroes-de-interface` partem do texto dela.
