# Spec Delta

## Purpose

Organiza a janela do painel em seções acionadas pela lateral, para que sessões, trabalhos e os recursos de IA agêntica convivam como partes iguais da ferramenta.

## ADDED Requirements

### Requirement: Seções da lateral
A lateral SHALL mostrar, de cima para baixo: o botão "Nova sessão"; o grupo "IA interativa", com "Sessões" e "Trabalhos"; o grupo "IA agêntica", com "Agentes", "Workflows" e "Execuções"; e, no pé, "Configurações". "Sessões" SHALL mostrar a quantidade de sessões e "Trabalhos" a quantidade de trabalhos listados, sem considerar o filtro de texto. A lateral SHALL NOT listar trabalhos nem sessões.

#### Scenario: Painel aberto
- **WHEN** o painel abre
- **THEN** a lateral mostra "Nova sessão", os grupos "IA interativa" e "IA agêntica" com as cinco seções, e "Configurações" no pé

#### Scenario: Quantidade de sessões
- **WHEN** "Sessões" reúne cinco sessões
- **THEN** a entrada "Sessões" da lateral mostra 5

#### Scenario: Quantidade de trabalhos
- **WHEN** a lista de "Trabalhos" reúne três trabalhos
- **THEN** a entrada "Trabalhos" da lateral mostra 3

#### Scenario: Muitos trabalhos
- **WHEN** existem vinte trabalhos
- **THEN** nenhum deles aparece na lateral, e todas as seções continuam à vista

### Requirement: Seção à mostra
Acionar uma entrada da lateral, pelo mouse, por Enter ou por Espaço, SHALL mostrar a tela dessa seção na aba fixa e SHALL marcar a entrada como selecionada, de forma visível e no nome acessível. Os terminais SHALL continuar abertos. Com um terminal à mostra, acionar a entrada da seção já selecionada SHALL voltar para a aba fixa.

#### Scenario: Trocar de seção
- **WHEN** "Sessões" está à mostra e o usuário aciona "Trabalhos"
- **THEN** a aba fixa mostra a lista de trabalhos, e "Trabalhos" fica marcada na lateral

#### Scenario: Voltar da aba de um terminal
- **WHEN** "Sessões" está selecionada, um terminal está à mostra e o usuário aciona "Sessões" com Enter
- **THEN** a aba fixa fica à mostra com as sessões, e a aba do terminal continua na faixa

### Requirement: Seção inicial
O painel SHALL abrir com "Sessões" à mostra. Acionar a marca "DataPilot" da barra de título SHALL mostrar "Sessões".

#### Scenario: Painel recém-aberto
- **WHEN** o painel abre
- **THEN** a aba fixa mostra "Sessões", e "Sessões" está marcada na lateral

#### Scenario: Marca com um trabalho aberto
- **WHEN** o detalhe de um trabalho está à mostra e o usuário aciona a marca "DataPilot"
- **THEN** a aba fixa passa a mostrar "Sessões"

### Requirement: Nova sessão pela lateral
O botão "Nova sessão" da lateral SHALL abrir uma sessão fora de trabalhos, pedindo o agente, o rótulo e a pasta do repositório no mesmo diálogo, como a ação "Nova sessão" de "Sessões", qualquer que seja a seção à mostra.

#### Scenario: Nova sessão com um trabalho aberto
- **WHEN** o detalhe do trabalho "Ajuste NF-e" está à mostra e o usuário aciona "Nova sessão" na lateral, escolhe a pasta `Faturamento` e o Claude
- **THEN** a sessão abre no terminal e aparece em "Sessões", e não no trabalho "Ajuste NF-e"

### Requirement: Seções ainda sem funcionalidade
"Agentes", "Workflows" e "Execuções" SHALL poder ser acionadas e SHALL mostrar só o nome da seção e o texto "Em breve", sem ações e sem indicador de estado na lateral.

#### Scenario: Abrir Agentes
- **WHEN** o usuário aciona "Agentes"
- **THEN** a aba fixa se chama "Agentes" e mostra o título "Agentes" e "Em breve", sem botões

#### Scenario: Execuções sem indicador
- **WHEN** há um terminal em execução
- **THEN** a entrada "Execuções" da lateral não mostra indicador

### Requirement: Cabeçalho das seções
"Sessões" e "Trabalhos" SHALL ter o mesmo cabeçalho: o título da seção à esquerda, a ação principal à direita e, abaixo, o campo de filtro seguido da opção de mostrar itens ocultos. Em "Sessões" SHALL ser "Nova sessão", "Filtrar por rótulo" e "Mostrar antigas"; em "Trabalhos", "Novo trabalho", "Filtrar trabalhos" e "Mostrar arquivados".

#### Scenario: Cabeçalho de Trabalhos
- **WHEN** o usuário aciona "Trabalhos"
- **THEN** a tela mostra o título "Trabalhos", o botão "Novo trabalho" à direita e, abaixo, "Filtrar trabalhos" e "Mostrar arquivados"

#### Scenario: Cabeçalho de Sessões
- **WHEN** o usuário aciona "Sessões"
- **THEN** a tela mostra o título "Sessões", o botão "Nova sessão" à direita e, abaixo, "Filtrar por rótulo" e "Mostrar antigas"
