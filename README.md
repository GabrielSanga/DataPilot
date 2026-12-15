<p align="center">
  <img src="docs/imagens/logo.png" width="160" alt="DataPilot">
</p>

<h1 align="center">DataPilot</h1>

<p align="center">
  <em>Várias sessões de IA trabalhando ao mesmo tempo. Um só painel para saber qual delas precisa de você.</em>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-2B3440?style=flat-square" alt="Windows 10 e 11">
  <img src="https://img.shields.io/badge/.NET-10-2B3440?style=flat-square" alt=".NET 10">
  <img src="https://img.shields.io/badge/Claude%20Code-suportado-2B3440?style=flat-square" alt="Claude Code">
  <img src="https://img.shields.io/badge/Codex-suportado-2B3440?style=flat-square" alt="Codex">
  <img src="https://img.shields.io/badge/licen%C3%A7a-MIT-2B3440?style=flat-square" alt="Licença MIT">
</p>

<p align="center">
  <img src="docs/imagens/trabalho.png" width="880" alt="Painel do DataPilot com um trabalho selecionado: dois repositórios, o progresso da change de cada um e as sessões, com o indicador verde nas que têm terminal aberto.">
</p>

---

O DataPilot é um painel para Windows que organiza as sessões do **Claude Code** e do **Codex** pelo trabalho a que pertencem. Em vez de procurar entre dezenas de abas de terminal, você vê de relance cada sessão, o repositório dela e quais estão com o terminal aberto no painel. Com um clique, você abre uma sessão nova ou volta à conversa certa.

## O que ele entrega

- **Trabalhos em vez de abas soltas.** Cada trabalho reúne os repositórios envolvidos e as sessões de IA de cada um.
- **Terminal aberto à vista.** O indicador da sessão fica verde enquanto o terminal dela está aberto no painel e volta ao cinza quando você o fecha. O andamento da conversa você acompanha no próprio terminal.
- **Abrir e retomar com um clique.** Cada sessão abre num terminal dentro do próprio painel, numa aba ao lado do trabalho, já no repositório certo e com um título que diz de onde ela é.
- **Progresso do OpenSpec por repositório.** O card de cada repositório mostra a change em andamento e quantas tarefas já foram concluídas.
- **Sessões avulsas no mesmo lugar.** Conversas iniciadas fora de um trabalho também aparecem, prontas para retomar ou organizar.

## Tudo organizado por trabalho

Um trabalho é uma entrega: uma correção, uma funcionalidade, um relatório. Ele pode envolver mais de um repositório, e cada repositório tem as próprias sessões. A lista à esquerda traz primeiro o trabalho com a sessão iniciada mais recentemente, e o indicador verde marca os que têm terminal aberto.

Criar um trabalho pede só um título. Para vincular um repositório, basta escolher a pasta, dentro de `C:\Fontes` ou `C:\openspec\ERP`.

| Indicador | Significado |
|---|---|
| 🟢 Verde | O terminal da sessão está aberto no painel |
| ⚪ Cinza | Sem terminal aberto |

## Sessões

Nem toda conversa nasce dentro de um trabalho. A área **Sessões** reúne as sessões avulsas, inclusive as abertas fora do painel, com o repositório de cada uma. Dela você retoma uma conversa, abre uma sessão nova em qualquer repositório ou vincula a sessão a um trabalho quando ela ganhar contexto.

<p align="center">
  <img src="docs/imagens/sessoes.png" width="880" alt="Área Sessões com quatro sessões avulsas, cada uma com o repositório, o tempo desde o início e o botão Retomar.">
</p>

## Abrir, retomar e organizar

Os diálogos são diretos: pedem só o que é necessário e mostram o erro junto do campo quando algo precisa de correção. Excluir uma sessão pede confirmação, e **Enter** não confirma a exclusão.

<table>
  <tr>
    <td align="center" width="50%">
      <img src="docs/imagens/nova-sessao.png" width="380" alt="Diálogo Nova sessão com a escolha entre Claude e Codex e um rótulo opcional."><br>
      <sub><b>Nova sessão:</b> escolha o agente e, se quiser, dê um rótulo.</sub>
    </td>
    <td align="center" width="50%">
      <img src="docs/imagens/trocar-change.png" width="380" alt="Diálogo Trocar change com a lista de changes do OpenSpec do repositório."><br>
      <sub><b>Change do OpenSpec:</b> as changes do repositório aparecem numa lista.</sub>
    </td>
  </tr>
  <tr>
    <td align="center" width="50%">
      <img src="docs/imagens/novo-trabalho.png" width="380" alt="Diálogo Novo trabalho com um único campo de título."><br>
      <sub><b>Novo trabalho:</b> basta o título.</sub>
    </td>
    <td align="center" width="50%">
      <img src="docs/imagens/excluir-sessao.png" width="380" alt="Confirmação Excluir esta sessão, com Cancelar como botão padrão."><br>
      <sub><b>Excluir:</b> a sessão sai do painel e a conversa é mantida.</sub>
    </td>
  </tr>
</table>

## Feito para o dia a dia

- **Teclado em primeiro lugar.** **Ctrl+N** abre uma sessão e **Ctrl+F** filtra a seção à mostra. As ações secundárias ficam num menu, aberto pelo botão direito ou por **Shift+F10**.
- **Calmo por padrão.** A janela usa cor só no indicador de terminal aberto. O resto fica neutro.
- **Acessível.** Com o alto contraste do Windows ligado, o painel adota as cores do sistema e escreve "terminal aberto" na linha da sessão com terminal aberto.
- **Separação de papéis.** Os agentes de IA rodam num container Docker, isolados da rede e das credenciais de quem usa o painel. O painel só lê o registro de início das sessões e nunca executa nada que venha delas.

## Requisitos

- Windows 10 ou 11 (x64)
- Docker Desktop com WSL2: o ambiente já traz o Claude Code e o Codex

A preparação do ambiente está em [docs/instalacao-container.md](docs/instalacao-container.md). A compilação, os dados de exemplo e os roteiros de verificação estão em [docs/desenvolvimento.md](docs/desenvolvimento.md). O mapa do código está em [docs/arquitetura.md](docs/arquitetura.md).

## Licença

Distribuído sob a licença [MIT](LICENSE).
