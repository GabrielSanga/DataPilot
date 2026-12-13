# Proposal

## Why

O tema Graphite já está no painel, mas sobre a estrutura antiga: duas barras empilhadas no topo, "Sessões" escondida no fim da lista e abas que não mostram se o terminal está rodando. Esta é a segunda das três changes da modernização e refaz a moldura da janela, sem mudar o que cada ação faz.

## What Changes

- A barra de título do Windows e a barra superior viram uma só, do painel, com a marca "DataPilot" e os botões de minimizar, maximizar e fechar. Arrastar, duplo clique, menu do sistema e encaixe nas bordas continuam funcionando. Os diálogos mantêm a barra do Windows.
- A lateral passa a ter, de cima para baixo: **Novo trabalho**, o filtro, **Sessões** com a quantidade, **Meus trabalhos** e, no pé, **Mostrar arquivados** e **Configurações**. Só a lista de trabalhos rola.
- O item selecionado na lateral ganha uma barra azul à esquerda, e a lateral fica mais estreita por padrão (260 em vez de 300).
- A aba à mostra ganha fundo próprio e a linha azul em cima. Cada aba de terminal mostra o indicador verde enquanto o agente está em execução.
- Um rodapé mostra quantos terminais estão abertos.
- O `MainWindow.xaml` é dividido: a lateral e a faixa de abas passam a ter arquivo próprio.

Do mockup, ficam de fora:

- O subtítulo "Developer Workspace" e o texto "Docker Workspace" do rodapé: a spec pede textos em português, e o painel não mede o estado do Docker.
- A seção "Terminais abertos" da lateral: repetiria a faixa de abas, que está sempre à vista.
- O nome do trabalho na primeira aba: ela continua se chamando "Trabalho", como na spec.

Ficam para `cards-e-sessoes`: cards de repositório, linhas de sessão, cores e ícones do Claude e do Codex (também nas abas) e a separação do detalhe em arquivo próprio. Nada de orquestração entra aqui.

## Capabilities

### New Capabilities

Nenhuma.

### Modified Capabilities

- `padroes-de-interface`: entra a barra de título do painel.
- `lista-de-sessoes`: "Sessões" sai do fim da lista e vai para cima dos trabalhos.
- `demandas`: a mesma mudança de lugar, no requisito da demanda `sem-demanda`.
- `terminais-do-painel`: entram o indicador em cada aba e a contagem de terminais abertos; redimensionar pela borda da janela passa a ser exigido também com um terminal à mostra.

## Impact

- `Features/Painel`: `MainWindow.xaml` e `.cs`, uma view nova para a lateral e `PainelViewModel.cs` ("Sessões" deixa de ser um item da coleção de trabalhos).
- `Features/Terminais`: uma view nova para a faixa de abas, `AbasDeTerminal.cs` e `TerminalAberto.cs`.
- `Compartilhado`: estilos no `Tema.xaml` e a abertura do menu "Mais ações", que passa a ser usada por mais de uma view.
- `App.xaml.cs`: a janela principal deixa de pedir a barra de título escura do Windows.
- Testes de `AbasDeTerminal`; `docs/desenvolvimento.md` e `docs/arquitetura.md`.
- Nenhum pacote novo. Dados, sessões, scripts e container não mudam.
