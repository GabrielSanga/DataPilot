# Proposal

## Why

O tema e a moldura Graphite já estão no painel, mas o conteúdo ainda é o antigo: repositórios em blocos soltos, linhas de sessão coladas e Claude e Codex diferenciados só pelo nome. Esta é a última das três changes da modernização e leva o visual novo aos cards, às sessões e ao diálogo Nova sessão, sem mudar o que cada ação faz.

## What Changes

- Cada repositório passa a ser um card com fundo próprio: ícone, nome, change, barra de progresso na largura do card, sessões e, embaixo, um botão tracejado **Nova sessão**.
- Com espaço, os cards ficam em duas colunas. Na largura padrão da janela, continua uma.
- Cada sessão e cada lançamento pendente vira uma linha com contorno próprio, na mesma ordem de hoje.
- Claude e Codex ganham símbolo e cor próprios nas linhas, nas abas e no diálogo Nova sessão, sempre junto do nome.
- No diálogo Nova sessão, o agente é escolhido em dois cards, com uma marca no escolhido.
- **Nova sessão**, em "Sessões", vira botão azul, e **Vincular repositório** ganha ícone.
- O detalhe do trabalho e o de "Sessões" saem do `MainWindow.xaml` para um arquivo próprio.
- As seis telas do README são refeitas. As atuais mostram até os status que já saíram do painel.

Do mockup, ficam de fora:

| Item | Motivo |
|---|---|
| Quadros com totais de repositórios, sessões e terminais | a lateral e o rodapé já mostram, e a spec não quer soma no topo do trabalho |
| "Sessões" em cards | a lista compara melhor muitas sessões e usa a mesma linha do trabalho |
| "Última utilização" | o painel mostra o tempo desde o início da sessão, não o último uso |
| "Sem rótulo" | a spec deixa o lugar em branco |
| Repositório no diálogo Nova sessão | a spec pede só o agente e o rótulo |
| Caminho "Trabalhos / …" e subtítulos | repetem o título |
| Símbolo do Claude em forma de sol | lembra o logotipo oficial; entra um símbolo genérico |
| Card com destaque ao passar o mouse ou ao ser selecionado | o card não é clicável |

Nada de orquestração entra aqui.

## Capabilities

### New Capabilities

Nenhuma.

### Modified Capabilities

- `padroes-de-interface`: entra a identificação do agente por símbolo e cor.
- `lista-de-sessoes`: entra a disposição dos cards conforme a largura.

## Impact

- `Features/Painel`: `MainWindow.xaml` e `.cs`, uma view nova para o detalhe e um conversor para a largura do card.
- `Features/AbrirSessao`: `NovaSessaoWindow.xaml` e `ComandoTerminal.cs`, que passa a informar o agente.
- `Features/Terminais`: `TerminalAberto.cs` e `FaixaDeAbas.xaml`.
- `Compartilhado`: cores novas nos dois dicionários e estilos no `Tema.xaml`.
- Testes de cores, do comando do terminal, das abas e da largura do card; `README.md`, `docs/imagens`, `docs/desenvolvimento.md` e `docs/arquitetura.md`.
- Nenhum pacote novo. Dados, sessões, scripts e container não mudam.
