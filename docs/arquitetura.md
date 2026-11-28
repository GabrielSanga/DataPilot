# Arquitetura

Mapa curto do código. Para compilar e conferir, veja [desenvolvimento.md](desenvolvimento.md); para o produto, o [README](../README.md).

## Nomes: Demanda no código = Trabalho na tela

O código, o arquivo `demandas.json` e as specs dizem **Demanda**; a tela diz **Trabalho**. A entrada **Sessões** é a demanda fixa `sem-demanda` (`RegrasDemanda.IdDemandaImplicita`).

## Organização por funcionalidade

O código está passando da divisão por passo técnico para a divisão por funcionalidade: entender uma ação deve ser abrir uma pasta e ler o fluxo de cima para baixo (View, command do ViewModel, Service, E/S). A mudança acontece em fases; os mapas abaixo mostram o estado atual, e o plano está em `openspec/changes/fatias-por-funcionalidade`.

### Onde cada código mora

| Lugar | O que entra |
|---|---|
| `DataPilot.Core` | Regra pura (sem E/S e sem estado de aplicação) usada por duas ou mais funcionalidades ou pela leitura do arquivo de dados. |
| `src/DataPilot.Wpf/Compartilhado` | E/S, ou regra com E/S, usada por duas ou mais funcionalidades. |
| `src/DataPilot.Wpf/Features/<Pasta>` | Tudo o que só uma funcionalidade usa. |

Regra de formato do arquivo ou de segurança fica num lugar só, mesmo com dois usos. Código trivial sem regra pode ser copiado em cada pasta. Nada vai para o Core "por precaução".

### Um `partial` do `PainelViewModel` por funcionalidade

- `Features/Painel/PainelViewModel.cs` é o único arquivo com campos e construtor: estado da tela, `Recarregar`, a faixa de mensagem, o filtro e a seleção.
- Cada funcionalidade acrescenta um `PainelViewModel.<Pasta>.cs` na pasta dela, com os commands, e obtém o Service dela por uma propriedade. Os Services não guardam estado.
- Um `partial` nunca chama o de outra pasta.
- Os itens da lista (`Features/Painel/Itens`) chamam o painel diretamente.

### Gravação: edição explícita com `using`

A leitura do `demandas.json` fica num lugar só (`ArquivoDeDados.Carregar`). Quem grava abre uma edição:

```csharp
using var edicao = arquivo.Editar();      // pega a trava e relê
if (!edicao.Ok) return Resultado.Falha(edicao.Erro);
// regras sobre o arquivo relido e mudanças nos nós de edicao.Raiz
return edicao.Gravar();                   // temporário e troca; uma vez só
```

A edição é curta e síncrona: dentro dela não há `await`, Docker nem diálogo, porque a trava pertence à thread que a pegou. Sair sem `Gravar` não grava nada. Os nós que duas ou mais funcionalidades usam ficam na `Edicao`.

### Um padrão de erro

| Situação | Forma |
|---|---|
| Falha que o usuário precisa ver (validação, regra, ambiente) | `Resultado` ou `Resultado<T>`, sempre com a mensagem |
| Bug ou estado impossível | Exceção que ninguém captura no caminho; o `App` a mostra na faixa do painel e recarrega |
| Registro de arquivo que não serve | Ignorado sem mensagem |
| Usuário cancelou | Não é erro |
| Estado contínuo (dados ou pasta de status indisponíveis) | Estado da tela (`EstadoDados`, `RetratoPasta`) |

### Validação em dois níveis

1. O diálogo valida o formato do campo.
2. Quem grava aplica a regra de negócio e chama de novo a mesma função de formato (`ValidadorEntrada`) antes de gravar ou montar o comando.

Ficam fora dos dois níveis a leitura defensiva dos arquivos (dado não confiável, editável à mão) e a guarda do comando do terminal, que impede `;` nos argumentos.

## Core (`src/DataPilot.Core`): regras e acesso a arquivos

| Pasta | O que tem |
|---|---|
| `Models` | Tipos do domínio sem dependência de outra pasta: `Sessao`, `Demanda` e os registros do arquivo de dados, `Resultado`, `Constantes`, `Configuracoes` (nome do container), `LocaisContainer` (pastas do Windows vistas pelo container), `Agentes` (nome do agente), `ChaveSessao` e `RegrasDemanda` (restrições e validade do lançamento). |
| `Arquivos` | `LeituraSegura`: único lugar que lê arquivos e pastas em que o agente grava (sem atalhos, com limite, UTF-8 estrito). |
| `Validation` | `ValidadorEntrada`: regras e mensagens de pasta, rótulo, título, change e identificadores. |
| `Monitoring` | `MonitorPasta` e `LeitorPasta` leem a pasta de status; `ValidadorStatus` valida cada arquivo. |
| `Persistence` | `ArquivoDeDados` (partial por assunto) e a `Edicao`: leem e gravam o `demandas.json` como árvore JSON, preservando campos desconhecidos. Só carrega sessões e lançamentos com `execucao` igual a `container`; os demais continuam no arquivo. |
| `Linking` | `VinculoAutomatico` liga sessões a lançamentos pendentes; `PedidoVinculo` e `RegrasVinculo` cuidam do vínculo manual. |
| `Display` | `VisaoAgrupada` monta a visão; `RegrasExibicao`, `ResumoCabecalho`, `FiltroDemandas` e `TextoExibicao` são regras de tela. |
| `OpenSpec` | Progresso das changes (`LocalizadorTasks`, `LeitorTasks`, `ContadorTarefas`) e escolha de pasta e de change. |
| `Sessions` | `AberturaSessao` abre e retoma sessões; `MontadorComando` monta o comando do `docker exec`; `DisparadorContainer` confere e inicia o container antes de o `DisparadorProcesso` (`Disparo.cs`) abrir o terminal. |

## WPF (`src/DataPilot.Wpf`): liga tela e Core

| Pasta | O que tem |
|---|---|
| `Features/Painel` | `MainWindow` e `PainelViewModel`, que traduz as ações da tela em chamadas ao Core; em `Itens`, os `*Item` (que expõem a visão) e `Sinal`. |
| `Compartilhado` | `Dialogos` (perguntas e diálogos), `ConfirmacaoWindow`, `SincronizacaoColecao`, `TodosVerdadeiros` e o tema (`Tema.xaml`). |
| `Views` | Diálogos que ainda não foram para a pasta da funcionalidade. Os que gravam recebem do painel o callback `aplicar`. |

## Container (`docker/`)

| Caminho | O que é |
|---|---|
| `Dockerfile`, `compose.yml`, `entrypoint.sh` | Imagem do agente (CLIs fixados por versão) e os serviços `agente` e `proxy`, com a rede interna e as montagens. |
| `proxy/squid.conf` | Destinos liberados. |
| `painel/abrir.sh`, `painel/hook.mjs` | Abertura e retomada das sessões e hook de status. O hook também cria o marcador `<id>.criado`, a única fonte da data de início da sessão, porque a montagem não preserva a data de criação do arquivo substituído. |
| `painel/claude-managed-settings.json`, `painel/codex-hooks.json` | Configuração dos hooks. |
| `testes/verificar.sh` | Verificação dos scripts, dentro do container. |

## Um ciclo de leitura

1. `MonitorPasta` relê a pasta de status (`LeitorPasta` + `ValidadorStatus`) e entrega um retrato ao `PainelViewModel`.
2. O view model recarrega o `demandas.json` (`ArquivoDeDados.Carregar`).
3. `VinculoAutomatico.Aplicar` liga sessões novas a lançamentos pendentes e grava cada vínculo.
4. `VisaoAgrupada.Montar` combina trabalhos, sessões registradas e sessões lidas, e `RegrasExibicao` calcula status e ordem.
5. Os itens de tela são atualizados a partir da visão.
