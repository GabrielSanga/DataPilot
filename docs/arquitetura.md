# Arquitetura

Mapa curto do código. Para compilar e conferir, veja [desenvolvimento.md](desenvolvimento.md); para o produto, o [README](../README.md).

## Nomes: Demanda no código = Trabalho na tela

O código, o arquivo `demandas.json` e as specs dizem **Demanda**; a tela diz **Trabalho**. A seção **Sessões** é a demanda fixa `sem-demanda` (`RegrasDemanda.IdDemandaImplicita`).

## Organização por funcionalidade

O código é dividido por funcionalidade, e não por passo técnico: entender uma ação é abrir uma pasta e ler o fluxo de cima para baixo (View, command do ViewModel, Service, E/S). São dois projetos, `src/DataPilot.Core` e `src/DataPilot.Wpf`, e um de testes, `tests/DataPilot.Tests`, com as pastas `Core`, `Compartilhado`, `Painel` e `Features`.

### Onde cada código mora

| Lugar | O que entra |
|---|---|
| `src/DataPilot.Core` | Regra pura (sem E/S e sem estado de aplicação) usada por duas ou mais funcionalidades ou pela leitura do arquivo de dados. |
| `src/DataPilot.Wpf/Compartilhado` | E/S, ou regra com E/S, usada por duas ou mais funcionalidades. |
| `src/DataPilot.Wpf/Features/<Pasta>` | Tudo o que só uma funcionalidade usa. |
| `src/DataPilot.Wpf/Painel` | O shell: a janela principal, a navegação e a composição das funcionalidades na tela. Não é uma funcionalidade, e por isso fica fora de `Features`. |

Regra de formato do arquivo ou de segurança fica num lugar só, mesmo com dois usos. Código trivial sem regra pode ser copiado em cada pasta. Nada vai para o Core "por precaução".

### A tela mora no painel; a ação e a regra, na funcionalidade

- A dependência tem um sentido só: `Painel` → `Features` → `Compartilhado` → `Core`. Nenhum arquivo de `Features` cita o painel.
- `Features/<Pasta>` tem os Services, os diálogos e as regras. Os Services não guardam estado.
- O ViewModel da tela chama o Service e faz a pergunta de confirmação, ao lado da tela que pergunta.
- Uma seção nova nasce em `Painel/<Seção>`, com a sua View e o seu ViewModel, criado no construtor do `PainelViewModel`. A `MainWindow` a hospeda ao lado das outras, visível por uma propriedade `Mostrando*`, e o `PainelViewModel.Atualizar` entrega a ela a parte dela da visão.
- O que duas seções usam fica numa pasta própria do painel (`LinhaDeSessao`), para uma seção não depender de outra.
- Parte de tela só vira `UserControl` quando é usada em dois lugares ou tem ViewModel próprio. O resto da janela fica na `MainWindow.xaml`, marcado por comentários.

### A ordem dos membros

Toda classe segue a mesma ordem, para a leitura começar sempre pelo mesmo lugar:

1. Campos privados e os serviços que saem deles.
2. Partes e coleções recebidas ou criadas na construção, e eventos.
3. Construtor.
4. Estado da tela (`[ObservableProperty]`), com as propriedades calculadas ao lado do campo de que dependem.
5. Métodos públicos.
6. Commands.
7. Métodos privados e, por último, o `Dispose`.

Os arquivos grandes (a partir de umas 130 linhas), a `MainWindow` e o `App` marcam esses blocos com `#region "Nome"`, em português. Nos outros a ordem basta.

### O molde: Trabalho

Uma funcionalidade com diálogo que grava tem quatro peças, três delas em `src/DataPilot.Wpf/Features/Demanda` (na tela, a demanda é o trabalho):

| Arquivo | Papel |
|---|---|
| `Painel/Trabalhos/TrabalhosViewModel.cs` | O command `NovaDemanda`, que monta o view model e mostra a janela. |
| `DemandaWindow.xaml` e `.xaml.cs` | Os campos ligados por binding; o code-behind só define o `DataContext`, o foco e fecha em `Concluido`. |
| `DemandaViewModel.cs` | Valida o formato do campo e chama o Service. Herda de `DialogoViewModel`. |
| `DemandaService.cs` | Revalida, abre a edição e grava. |

O caminho de um clique, de cima para baixo:

1. O botão **Novo trabalho** aciona `NovaDemandaCommand`.
2. `NovaDemanda` cria o `DemandaViewModel` e chama `Dialogos.Mostrar`.
3. Enter ou "Criar trabalho" aciona `SalvarCommand`: `ValidateAllProperties`; com erro, o texto aparece abaixo do campo e o diálogo continua aberto.
4. `DemandaService.Criar` confere o título de novo e grava pela `Edicao`.
5. A recusa vai para `ErroGeral`; o sucesso dispara `Concluido`, e a janela fecha.

Quando a pasta tem o nome de um tipo (`Demanda`), o nome curto aponta para o namespace. Onde o tipo é usado, um alias **depois** da linha do `namespace` resolve: `using Demanda = Core.Demanda;` (nos testes, que têm uma pasta `Core`, o nome completo: `DataPilot.Core.Demanda`). Pelo mesmo motivo, o método `Repositorio` da edição é chamado com o nome completo: `ArquivoDeDados.Edicao.Repositorio`. Em `Painel/Visao`, a pasta e o tipo `Visao` têm o mesmo nome; fora dela, o mesmo tipo de alias resolve.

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
| Bug ou estado impossível | Exceção que ninguém captura no caminho; o `App` a mostra no diálogo ativo (`DialogoViewModel.ErroGeral`) ou na faixa do painel, e recarrega |
| Registro de arquivo que não serve | Ignorado sem mensagem |
| Usuário cancelou | Não é erro |
| Estado contínuo (dados ou pasta de status indisponíveis) | Estado da tela (`EstadoDados`, `RetratoPasta`) |

### Validação em dois níveis

1. O diálogo valida o formato do campo.
2. Quem grava aplica a regra de negócio e chama de novo a mesma função de formato (`ValidadorEntrada`) antes de gravar ou montar o comando.

Ficam fora dos dois níveis a leitura defensiva dos arquivos (dado não confiável, editável à mão) e a guarda do comando do terminal, que recusa argumento com espaço ou aspas.

## Core (`src/DataPilot.Core`): regras puras

Sem subpastas, no namespace `DataPilot.Core`, sem ler nem gravar arquivos e sem processos.

| Arquivo | O que tem |
|---|---|
| `Sessao.cs` | A sessão lida de um arquivo de status (agente, identificador, pasta de trabalho e data de início). |
| `Demanda.cs` | Os registros do arquivo de dados (`Demanda`, repositório, sessão, lançamento, excluída) e o `EstadoDados`. |
| `Resultado.cs` | `Resultado` e `Resultado<T>`. |
| `Constantes.cs` | Os caminhos padrão e o nome do container dos agentes. |
| `LocaisContainer.cs` | As pastas do Windows que o container enxerga. |
| `Agentes.cs` | O enum de agente e a ficha de cada um: nome no arquivo, nome na tela e se aceita o identificador de sessão criado pelo painel. |
| `RegrasDemanda.cs` | Restrições de demanda e validade do lançamento. |
| `ValidadorEntrada.cs` | Regras e mensagens de pasta, rótulo, título, identificadores e acesso ao TFS. |
| `ConfiguracaoTfs.cs` | Endereço, coleção e usuário do TFS, sem a senha. |
| `PedidoVinculo.cs` | `PedidoVinculo` (só agente e identificador cruzam do arquivo de status) e `RegrasVinculo`. |
| `TextoExibicao.cs` | Limpa e corta todo texto não confiável antes de ele ir para a tela, e escreve as quantidades ("2 sessões"). |
| `ChaveSessao.cs` | A chave que identifica uma sessão (agente e identificador, sem diferenciar maiúsculas). |

## Compartilhado (`src/DataPilot.Wpf/Compartilhado`)

| Arquivo | O que tem |
|---|---|
| `ArquivoDeDados.cs`, `ArquivoDeDados.Edicao.cs` | Leem e gravam o `demandas.json` como árvore JSON, preservando campos desconhecidos. Só carregam sessões e lançamentos com `execucao` igual a `container`; os demais continuam no arquivo. |
| `LeituraSegura.cs` | Único lugar que conhece as regras de leitura de arquivos e pastas em que o agente grava (sem atalhos, com limite, UTF-8 estrito). |
| `EscolhaDePasta.cs` | Valida a pasta escolhida para um repositório e lista as pastas da raiz dos fontes. |
| `Dialogos.cs`, `DialogoViewModel.cs`, `ConfirmacaoWindow.xaml` | Perguntas, abertura de diálogos e a base dos view models deles. |
| `SincronizacaoColecao.cs`, `TodosVerdadeiros.cs`, `IgualA.cs` | Atualização das listas no lugar e conversores. |
| `CorDoAgente.cs` | Pinta o nome de um agente com a cor dele. |
| `MaisAcoes.cs` | Abre o menu "Mais ações" alinhado ao botão. |
| `Tema.xaml`, `Cores.xaml`, `CoresAltoContraste.xaml`, `BarraDeTitulo.cs` | Fontes, raios e estilos; as cores do tema escuro e as do alto contraste (o `App` escolhe uma das duas); e a barra de título escura dos diálogos. |

## Painel (`src/DataPilot.Wpf/Painel`)

O `App.xaml.cs` cria o `ArquivoDeDados`, o `Processos` e o `PainelViewModel`, e trata o erro inesperado.

| Pasta | O que tem |
|---|---|
| `Painel` | A tela principal e o ciclo de leitura: `MainWindow` (a janela inteira: barra de título, avisos e mensagem de erro, menu das seções, abas, a tela da seção ou "Em breve", terminais e rodapé), `PainelViewModel` (a seção à mostra, em `Secao`, as abas e a montagem das partes) e `DadosDoPainel` (lê o arquivo de dados e a pasta de status, avisa que mudou e guarda o erro à mostra). |
| `Painel/LinhaDeSessao` | O que Sessões e os cards de um trabalho usam: `AcoesDeSessao` (nova, retomar, abrir lançamento, excluir e cancelar, com as perguntas; implementa `ITerminais`), `SessaoItem`, `LancamentoItem`, `LinhaSessao` e `LinhaLancamento`. |
| `Painel/Sessoes` | A seção **Sessões**: `SessoesViewModel` (lista, filtro por rótulo e "Mostrar antigas") e `SessoesView`. |
| `Painel/Trabalhos` | A seção **Trabalhos**: `TrabalhosViewModel` (lista, filtro, "Mostrar arquivados", trabalho aberto e as ações de trabalho e de repositório, com as perguntas), `TrabalhosView`, `DemandaItem` e `CardItem`. |
| `Painel/Visao` | Regras de tela puras: `VisaoAgrupada` monta a visão (tipo `Visao`), com `RegrasExibicao`, `FiltroDemandas` e `FiltroSessoes`. |

## Funcionalidades (`src/DataPilot.Wpf/Features`)

| Pasta | O que tem |
|---|---|
| `Features/PastaDeSessoes` | `MonitorPasta` e `LeitorPasta` leem a pasta de status, `ValidadorStatus` valida cada arquivo e `VinculoAutomatico` liga sessões novas a lançamentos pendentes e grava o vínculo. |
| `Features/Configuracoes` | Mostra a pasta das sessões e o arquivo de trabalhos em uso e, no painel instalado, edita o acesso ao TFS, cada assunto numa aba. |
| `Features/Demanda` | Criar, editar, arquivar e desarquivar trabalhos (veja "O molde"): `DemandaWindow`, `DemandaViewModel` e `DemandaService`, com as regras de quem pode ser editado e arquivado. |
| `Features/Repositorio` | Vincular e remover repositórios: `RepositorioService`. A pasta é escolhida em `AcoesDeSessao.EscolherPasta`. |
| `Features/AbrirSessao` | Abrir e retomar sessões: `NovaSessaoWindow`, `NovaSessaoViewModel`, `EscolherRepositorioWindow` e `AbrirSessaoService` (registra, abre e desfaz quando o terminal não abre). `ComandoTerminal` monta o comando do `docker exec`; `Terminal` confere e inicia o container antes de abrir; `Processos` (`IProcessos`) e o terminal do painel (`ITerminais`) são as interfaces trocadas por falsos nos testes. |
| `Features/Terminais` | Os terminais da janela principal: `AbasDeTerminal` e `TerminalAberto` (regras e commands das abas, sem controle WPF), `AreaTerminais` (empilha os terminais), `TerminalView` (hospeda o controle, observa o fim do processo, o encerra e trata copiar e colar) e `Colagem` (marca o texto colado para o agente). |
| `Features/Atualizacao` | `Atualizador` (`IAtualizador`): procura, baixa e instala a versão nova pelo Velopack. O `Main` do `App.xaml.cs` roda o Velopack antes do WPF, e o sino do rodapé (`MainWindow` e `PainelViewModel`) mostra a versão e as novidades. |
| `Features/Ambiente` | `PreparadorDoAmbiente`: no painel instalado, roda `docker compose up` com o `compose.yml` do pacote, as imagens da versão instalada e a configuração local. Depois de salvar o acesso ao TFS, também faz o proxy reler as regras e reinicia o `mcp-tfs`. `PastaDoAmbiente`: cria `C:\ProgramData\Painel\ambiente`, com acesso só para o usuário e o sistema, e lê e grava os arquivos dela. `AcessoTfs`: valida e grava o que é do TFS: `tfs.json` (endereço, coleção e usuário), `segredos\tfs_senha` e a regra do proxy, `proxy\tfs.conf`. Uma configuração nova ganha a própria classe e o próprio arquivo, como `AcessoTfs`. O rodapé mostra "Preparando o ambiente..." enquanto isso. |
| `Features/RemoverSessao` | Excluir uma sessão e cancelar um lançamento: `RemoverSessaoService`. |

## Container (`docker/`)

| Caminho | O que é |
|---|---|
| `compose.yml` | Os serviços `agente`, `proxy` e `mcp-tfs`, com a rede interna (faixa fixa; o `mcp-tfs` tem IP fixo) e as montagens. As imagens são `ghcr.io/gabrielsanga/<nome>:<versão>`, publicadas pelo `release.yml`; sem `DATAPILOT_VERSAO`, a tag é `local`, construída com `--build`. |
| `agente/Dockerfile` | Imagem do agente, com os CLIs fixados por versão. |
| `proxy/Dockerfile`, `proxy/squid.conf` | Imagem do proxy, com os destinos liberados. Inclui as regras locais de `local/proxy/` e recusa ao `mcp-tfs` qualquer destino que elas não liberem. |
| `local/proxy/` | Regras locais do proxy. O `tfs.conf` (fora do git, modelo em [instalacao-container.md](instalacao-container.md)) libera o TFS só para o IP do `mcp-tfs`. |
| `local/segredos/` | Senha do usuário de serviço do TFS (`tfs_senha`, fora do git), montada só no `mcp-tfs`. No painel instalado, `tfs.json`, `segredos/` e `proxy/` ficam em `C:\ProgramData\Painel\ambiente` (`PASTA_AMBIENTE`). |
| `agente/abrir.sh`, `agente/hook.mjs` | Abertura e retomada das sessões e o hook do `SessionStart`, que cria `<id>.json` uma vez só, sem regravar; a data de criação desse arquivo é a data de início da sessão. |
| `agente/encerrar.sh` | Encerra no container os agentes de uma sessão. O painel chama ao fechar a aba, e o `abrir.sh`, antes de abrir. |
| `agente/agentes/<agente>.sh` | O que muda de um agente para outro no `abrir.sh`: as funções `novo` e `retomar`. O nome do arquivo é o do agente e o do comando dele. |
| `agente/claude-managed-settings.json`, `agente/codex-requirements.toml` | Configuração gerenciada dos hooks, em `/etc/claude-code` e `/etc/codex`: vale sem confirmação, e os agentes não conseguem alterá-la. |
| `agente/regras-padrao.md` | Texto padrão do `CLAUDE.md` e do `AGENTS.md` globais, que a imagem leva para os volumes novos. |
| `agente/claude-managed-mcp.json` | Servidor MCP do TFS para o Claude Code, em `/etc/claude-code` (com controle exclusivo dos servidores MCP). |
| `agente/codex-config.toml` | O mesmo servidor MCP para o Codex, em `/etc/codex`. O `config.toml` do usuário, no volume, tem prioridade sobre ele. |
| `agente/testes/verificar.sh` | Verificação dos scripts, dentro do container. |

## Servidores MCP (`mcps/`)

Cada servidor tem o código, os testes e o Dockerfile na própria pasta. O `docker/compose.yml` só os sobe.

| Caminho | O que é |
|---|---|
| `tfs/` | Servidor MCP de leitura do TFS, em Python e em camadas: `tools` (funções MCP, validação dos parâmetros e registro das chamadas), `services` (regras: período, SL, diff, decodificação, limites), `tfs` (o único que fala HTTP, com NTLM pelo proxy) e `models`. Tem o próprio Dockerfile; os testes rodam no estágio `teste`. |

## Um ciclo de leitura

Tudo o que muda a tela passa por `DadosDoPainel` e termina no evento `Mudou`:

- a pasta de status mudou: `Receber`;
- uma ação terminou: `Concluir` (relê e, se falhou, mostra o erro);
- o erro inesperado: `Recarregar`;
- uma aba ou uma opção de tela mudou: `Avisar`, sem reler o arquivo.

1. `MonitorPasta` relê a pasta de status (`LeitorPasta` + `ValidadorStatus`), por aviso do sistema de arquivos ou a cada 5 segundos, e entrega um retrato ao `DadosDoPainel.Receber`, na thread da tela.
2. `DadosDoPainel` recarrega o `demandas.json` (`ArquivoDeDados.Carregar`).
3. `VinculoAutomatico.Aplicar` liga sessões novas a lançamentos pendentes, grava cada vínculo e devolve os pares, com os quais a aba aberta pelo lançamento passa a ser a da sessão (`AbasDeTerminal.TrocarSessao`). Só então `Mudou` é disparado, uma vez.
4. O `PainelViewModel` ouve `Mudou`: `VisaoAgrupada.Montar` combina trabalhos, sessões registradas e sessões lidas, com as sessões que têm aba em execução (`AbasDeTerminal.SessoesEmExecucao`), e `RegrasExibicao` calcula a ordem (início mais recente primeiro) e o que fica oculto.
5. Os itens de tela são atualizados no lugar a partir da visão.

Os passos 1 e 3 ficam em `Features/PastaDeSessoes` e o 4 em `Painel/Visao`.
