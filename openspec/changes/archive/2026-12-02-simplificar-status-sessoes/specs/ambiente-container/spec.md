# Spec Delta

## MODIFIED Requirements

### Requirement: Hooks configurados pelo ambiente
O hook de `SessionStart` do Claude Code e do Codex SHALL vir configurado no ambiente, apontando para o hook em `/opt/painel`, sem passo manual além da confirmação de confiança que o Codex exige. Nenhum outro evento de hook SHALL ser configurado pelo ambiente. A configuração do Claude Code SHALL ficar num local que o usuário dos agentes não pode alterar. O hook do container SHALL cumprir o contrato do arquivo de status, da validação do identificador e do silêncio definidos em `status-de-sessao`.

#### Scenario: Sessão nova no container
- **WHEN** uma sessão do Claude Code é aberta no container
- **THEN** surge em `C:\ProgramData\Painel\sessoes` o arquivo de status dessa sessão, com `agente`, `session_id` e `cwd`

#### Scenario: Agente tenta desligar os hooks do Claude
- **WHEN** um processo do agente tenta alterar a configuração de hooks do Claude Code definida pelo ambiente
- **THEN** a operação é negada e os hooks continuam valendo

#### Scenario: Primeira sessão do Codex
- **WHEN** o Codex é aberto pela primeira vez no container, ou pela primeira vez depois de a configuração de hooks do painel mudar
- **THEN** ele pede para confiar nos hooks do painel e, depois de confirmados, registra o início das sessões seguintes sem nova confirmação
