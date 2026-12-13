# Spec Delta

## ADDED Requirements

### Requirement: Tema escuro
Com o alto contraste do Windows desligado, o painel SHALL usar um tema escuro único na janela principal, nos diálogos, nos menus, nas dicas e nas barras de rolagem do painel, inclusive na barra de título. O tema SHALL NOT depender do modo claro ou escuro do Windows.

#### Scenario: Windows em modo claro
- **WHEN** o Windows está em modo claro e o usuário abre o painel
- **THEN** a janela principal aparece escura, inclusive a barra de título

#### Scenario: Diálogo aberto
- **WHEN** o usuário abre o diálogo de novo trabalho
- **THEN** o diálogo aparece com o mesmo tema escuro da janela, inclusive a barra de título

#### Scenario: Lista maior que a área
- **WHEN** um trabalho tem mais repositórios do que cabem na área à mostra
- **THEN** a barra de rolagem aparece com as cores do tema escuro

### Requirement: Contraste mínimo
Com o alto contraste do Windows desligado, todo texto do painel SHALL ter contraste de pelo menos 4,5:1 com o fundo em que aparece. O contorno dos campos, o indicador de foco e o indicador de terminal aberto SHALL ter pelo menos 3:1. Controles desabilitados e o conteúdo do terminal ficam fora desta regra.

#### Scenario: Texto secundário no item selecionado
- **WHEN** um trabalho está selecionado na lista
- **THEN** as contagens dele têm contraste de pelo menos 4,5:1 com o fundo da seleção

#### Scenario: Botão principal
- **WHEN** o usuário olha o botão "Novo trabalho", com ou sem o mouse sobre ele
- **THEN** o texto do botão tem contraste de pelo menos 4,5:1 com o fundo azul

#### Scenario: Campo vazio
- **WHEN** o usuário olha um campo de texto vazio e sem foco
- **THEN** o contorno do campo tem contraste de pelo menos 3:1 com o fundo ao redor
