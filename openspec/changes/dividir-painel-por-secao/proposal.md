# Proposal

## Why

O `PainelViewModel` reúne cinco papéis: a navegação, a tela de Sessões, a tela de Trabalhos, a leitura dos dados e a faixa de mensagem. Além disso, recebe as ações de seis funcionalidades por `partial`. Os sete arquivos são uma classe só, com os mesmos campos privados, e a atualização da tela passa por cinco métodos de nomes parecidos (`Receber`, `RecarregarDados`, `Recarregar`, `Aplicar`, `Concluir`). Para entender uma tela é preciso ler todas.

A hora é agora porque Agentes, Workflows e Execuções ainda não têm tela: com uma estrutura por seção, cada uma nasce no lugar certo, em vez de virar mais um pedaço do painel.

## What Changes

- **Um ViewModel e uma View por seção.** Sessões e Trabalhos ganham `SessoesViewModel`/`SessoesView` e `TrabalhosViewModel`/`TrabalhosView`, cada um com a sua lista, o seu filtro e as suas opções. A `MainWindow` as hospeda, e `Detalhe`, `Lateral` e `FaixaDeAbas`, usados uma vez só, deixam de ser arquivos à parte.
- **O `PainelViewModel` fica só com a janela:** a seção à mostra, as abas, a montagem das partes e a distribuição dos dados para as seções.
- **A leitura dos dados sai para `DadosDoPainel`,** com um caminho único: reler, avisar que mudou, atualizar as telas.
- **A mensagem de erro fica no `DadosDoPainel`,** que conclui as ações. A variante de informação, que ninguém usa, é apagada.
- **As ações de sessão saem para `AcoesDeSessao`** (nova, retomar, abrir lançamento, excluir, cancelar lançamento), porque as mesmas linhas aparecem em Sessões e nos cards de um trabalho.
- **Os seis `partial` do `PainelViewModel` deixam de existir.** As pastas de `Features` ficam com os Services e os diálogos e deixam de conhecer o painel.
- **A arquitetura documentada muda** em `docs/arquitetura.md`: sai a regra do `partial` por funcionalidade e entra a de um ViewModel por seção.

Fora desta change:
- qualquer mudança de tela (menos a posição da mensagem de erro, que passa a ficar com os avisos no topo da janela), de texto, de atalho, do `demandas.json` ou da pasta de status;
- mover regra de negócio: ela já está nos Services e no Core, e continua lá;
- as telas de Agentes, Workflows e Execuções;
- Prism, contêiner de injeção de dependência, mediator, messenger ou outra dependência nova;
- renomear `Demanda` para `Trabalho` no código.

## Capabilities

### New Capabilities

Nenhuma.

### Modified Capabilities

Nenhuma. É uma refatoração sem mudança de requisito, por isso a change usa `skip_specs: true`. As specs `navegacao-do-painel` (da change `reorganizar-navegacao-do-painel`), `lista-de-sessoes`, `demandas`, `terminais-do-painel` e `padroes-de-interface` servem de referência do que não pode mudar.

## Impact

- **Código:**
  - `src/DataPilot.Wpf/Painel`: quase todos os arquivos mudam, com pastas novas para as seções e para as linhas de sessão.
  - `src/DataPilot.Wpf/Features`: saem os seis `PainelViewModel.<Pasta>.cs`, e a `FaixaDeAbas` passa a fazer parte da `MainWindow`. Services, diálogos e regras não mudam.
  - `src/DataPilot.Wpf/App.xaml.cs`: só o tratamento do erro inesperado, que passa a chamar o `DadosDoPainel`.
- **Testes:** os 673 atuais continuam passando. Quatro dos seis testes do `PainelViewModelTests` passam para o `TrabalhosViewModel`, e entram testes do `DadosDoPainel`.
- **Documentação:** `docs/arquitetura.md`.
- **Dependência de ordem:** parte do código de `reorganizar-navegacao-do-painel` e do commit que tirou o Painel de `Features`.
