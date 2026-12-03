# Proposal

## Why

O status das sessões (executando, aguardando, precisa de atenção, inativa) depende de seis eventos de hook por agente, de uma regra de inatividade por tempo e de escrita atômica contra leituras do Windows. É muito código, tem bugs difíceis de reproduzir e exige estudar os hooks de cada harness novo. Com o terminal embutido no painel, o andamento de uma sessão se vê na própria aba, e o status perdeu a maior parte do valor.

## What Changes

- **BREAKING** O painel deixa de mostrar o status das sessões. Saem a regra de inatividade, as cores por status, a ordem por urgência, o resumo e o alerta do topo, "Ir para a próxima" (e o F8) e a faixa das sessões que precisam do usuário.
- A linha da sessão passa a ter um indicador verde enquanto o terminal dela está aberto no painel, e neutro quando não está. O mesmo vale para a linha de um lançamento pendente aberto e para o item do trabalho na lista.
- As sessões passam a ser ordenadas pela mais recente. Os trabalhos passam a ser ordenados pela sessão mais recente, sem depender de status.
- O hook do container passa a tratar só o `SessionStart`. Ele grava uma única vez `<session_id>.json` com `agente`, `session_id` e `cwd`, e nunca o regrava. Saem o mapa de eventos, as notificações, a regra contra eventos fora de ordem, a escrita atômica com novas tentativas e o marcador `.criado`.
- O hook continua necessário: é por ele que o painel descobre o identificador de uma sessão nova do Codex, que não aceita receber um identificador na abertura (conferido no Codex 0.172.0), e as sessões criadas por `/clear`.
- O aviso ao arquivar um trabalho passa a valer quando ele tem terminal aberto, e não mais quando tem sessão em andamento.

## Capabilities

### New Capabilities

Nenhuma.

### Modified Capabilities

- `status-de-sessao`: o hook passa a só registrar o início da sessão, num arquivo gravado uma única vez e com três campos.
- `leitura-de-status`: valida o contrato de três campos e passa a tirar a data de criação do próprio `<session_id>.json`, sem marcador.
- `lista-de-sessoes`: sai tudo que deriva do status; entra o indicador de terminal aberto e a ordem pela sessão mais recente.
- `vinculo-de-sessao`: a sessão vinculada pelo lançamento herda o terminal aberto do lançamento.
- `demandas`: o aviso ao arquivar passa a olhar os terminais abertos.
- `ambiente-container`: os hooks configurados ficam reduzidos ao `SessionStart`.
- `padroes-de-interface`: sai o F8; o alto contraste mostra "terminal aberto" em texto; o exemplo de plural deixa de usar status.

## Impact

- Container: `docker/painel/hook.mjs`, `claude-managed-settings.json`, `codex-hooks.json`, `docker/testes/verificar.sh`. Mudar o `codex-hooks.json` faz o Codex pedir confiança nos hooks mais uma vez.
- Painel: `Features/Painel/PastaDeStatus` (leitura e validação), `Features/Painel/Visao` (regras de exibição, visão agrupada, resumo do cabeçalho), `Features/Painel/Itens` (sinal, itens de sessão e de trabalho), `Features/Terminais` (estado dos terminais por sessão e por lançamento), `Features/Demanda` (arquivar), `MainWindow.xaml` e `Tema.xaml`, e `DataPilot.Core/Sessao.cs` (enums de status).
- Testes do painel e do `verificar.sh` que cobrem o status saem ou mudam.
- Arquivos antigos da pasta de status (com `status`, `evento`, `atualizado` e os marcadores `.criado`) continuam legíveis: os campos a mais são ignorados.
- Depende da change `terminal-embutido`, que deve ser arquivada antes desta: esta change altera requisitos que ela modifica.
