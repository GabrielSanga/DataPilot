<#
.SYNOPSIS
    Gera uma pasta de exemplo com arquivos de status para testar o painel sem o container.

.DESCRIPTION
    As datas sao relativas a hora atual, entao a ordem e os tempos esperados sempre valem logo apos a geracao.
    Mistura arquivos validos, invalidos e antigos. Roteiro de conferencia no README.md.

.EXAMPLE
    ./scripts/exemplos/gerar-sessoes-exemplo.ps1
    dotnet run --project src/DataPilot.Wpf -- --pasta-status "$env:TEMP\datapilot-exemplo"
#>
param(
    [string]$Pasta = (Join-Path $env:TEMP 'datapilot-exemplo'),
    [string]$Dados = (Join-Path $env:TEMP 'datapilot-exemplo-demandas.json'),
    [string]$DadosVarias = (Join-Path $env:TEMP 'datapilot-exemplo-varias-demandas.json'),
    [string]$DadosLancamento = (Join-Path $env:TEMP 'datapilot-exemplo-lancamento.json'),
    [string]$DadosAguardando = (Join-Path $env:TEMP 'datapilot-exemplo-aguardando.json'),
    [string]$RaizFontes = (Join-Path $env:TEMP 'datapilot-exemplo-fontes'),
    [string]$DadosTrabalhos = (Join-Path $env:TEMP 'datapilot-exemplo-trabalhos.json')
)

$ErrorActionPreference = 'Stop'
$utf8 = New-Object System.Text.UTF8Encoding($false)
New-Item -ItemType Directory -Force -Path $Pasta | Out-Null
Get-ChildItem -Path $Pasta -File | Remove-Item -Force

$agora = [DateTimeOffset]::Now

function Gravar([string]$nome, [string]$conteudo) {
    $caminho = Join-Path $Pasta $nome
    [System.IO.File]::WriteAllText($caminho, $conteudo, $utf8)
    # O Windows reaproveita a data de criacao de um arquivo apagado ha pouco com o mesmo nome (tunelamento);
    # o vinculo automatico compara essa data, entao ela e fixada em "agora".
    [System.IO.File]::SetCreationTimeUtc($caminho, [DateTime]::UtcNow)
}

function Gravar-Dados([string]$conteudo) {
    [System.IO.File]::WriteAllText($Dados, $conteudo, $utf8)
}

function Gravar-DadosVarias([string]$conteudo) {
    [System.IO.File]::WriteAllText($DadosVarias, $conteudo, $utf8)
}

function Sessao([string]$id, [string]$agente, [string]$cwd, [TimeSpan]$idade) {
    Gravar "$id.json" (([ordered]@{ agente = $agente; session_id = $id; cwd = $cwd }) | ConvertTo-Json -Compress)
    # A data de inicio da sessao e a de criacao do arquivo, que o hook do container cria uma vez so.
    [System.IO.File]::SetCreationTimeUtc((Join-Path $Pasta "$id.json"), ($agora - $idade).UtcDateTime)
}

# Validos, na ordem esperada: do inicio mais recente para o mais antigo.
Sessao 'ex-agora'        'claude' '/workspace/Portal'           ([TimeSpan]::FromSeconds(10))
Sessao 'ex-2-min'        'codex'  '/workspace/Faturamento'      ([TimeSpan]::FromMinutes(2))
Sessao 'ex-5-min'        'codex'  '/workspace/Relatorios'       ([TimeSpan]::FromMinutes(5))
Sessao 'ex-1-h'          'claude' '/workspace/Estoque'          ([TimeSpan]::FromHours(1))
Sessao 'ex-3-h'          'claude' '/workspace/Compras/'        ([TimeSpan]::FromHours(3))
Sessao 'ex-1-d'          'claude' '/workspace/Antigo'           ([TimeSpan]::FromDays(1))

# Arquivo do hook antigo, com status e data: continua aceito, e os campos a mais sao ignorados.
Gravar 'ex-formato-antigo.json' (([ordered]@{
    agente = 'codex'; session_id = 'ex-formato-antigo'; cwd = '/workspace/Legado'; status = 'aguardando'
    evento = 'Stop'; atualizado = $agora.ToString('o')
}) | ConvertTo-Json -Compress)
[System.IO.File]::SetCreationTimeUtc((Join-Path $Pasta 'ex-formato-antigo.json'), $agora.AddMinutes(-20).UtcDateTime)

# Texto problematico, mas valido: cwd com mais de 260 caracteres e com quebras de linha.
Sessao 'ex-cwd-longo'    'claude' ('/workspace/' + ('PastaMuitoLonga/' * 25) + 'Final') ([TimeSpan]::FromMinutes(30))
Sessao 'ex-cwd-controle' 'codex'  "/workspace`r`nLinhaDois`tTab"        ([TimeSpan]::FromMinutes(8))

# Antigos: ocultos por padrao (aparecem com "Mostrar antigas").
Sessao 'ex-antiga-7-d' 'claude' '/workspace/UmaSemana'  ([TimeSpan]::FromDays(7))
Sessao 'ex-antiga-4-d' 'codex'  '/workspace/QuatroDias' ([TimeSpan]::FromDays(4))

# Invalidos: nao devem aparecer nunca.
Gravar 'ex-json-ruim.json' 'isto nao e json'
Gravar 'ex-sem-cwd.json' '{"agente":"claude","session_id":"ex-sem-cwd"}'
Gravar 'ex-id-diferente.json' '{"agente":"claude","session_id":"outro-id","cwd":"/workspace/X"}'
Gravar 'ex-grande.json' ('{"agente":"claude","session_id":"ex-grande","cwd":"/workspace/X","enchimento":"' + ('x' * 20000) + '"}')
Gravar 'ex-temporario.123.tmp' '{"agente":"claude","session_id":"ex-temporario","cwd":"/workspace/X"}'

# Sessoes com identificador GUID, para o arquivo de dados de exemplo (Etapa 3):
#  - 0b6f1c2e... registrada em Faturamento, com cwd divergente: "Retomar" abre sem confirmacao em Faturamento;
#  - 11111111... registrada em Estoque;
#  - 22222222... NAO registrada (como a sessao criada por /clear): sem "Retomar".
Sessao '0b6f1c2e-5d1a-4c8e-9f3a-2b7d4e6a8c10' 'claude' '/home/node'         ([TimeSpan]::FromHours(2))
Sessao '11111111-2222-3333-4444-555555555555' 'claude' '/workspace/Estoque' ([TimeSpan]::FromMinutes(1))
Sessao '22222222-3333-4444-5555-666666666666' 'claude' '/workspace/Estoque' ([TimeSpan]::FromMinutes(1))

# Sessoes do arquivo de varias demandas (Etapa 4a). A 66666666... fica sem arquivo de status de proposito.
Sessao '33333333-4444-5555-6666-777777777777' 'claude' '/workspace/Faturamento' ([TimeSpan]::FromMinutes(3))
Sessao '55555555-6666-7777-8888-999999999999' 'claude' '/workspace/Estoque'     ([TimeSpan]::FromMinutes(1))
Sessao '77777777-8888-9999-aaaa-bbbbbbbbbbbb' 'claude' '/workspace/Faturamento' ([TimeSpan]::FromHours(2))
Sessao '88888888-9999-aaaa-bbbb-cccccccccccc' 'claude' '/workspace/Compras'     ([TimeSpan]::FromDays(5))

# Sessao do Codex NAO vinculada, com GUID (Etapa 4b): aparece em "Sessoes" com a acao "Vincular a um trabalho".
Sessao '99999999-aaaa-bbbb-cccc-dddddddddddd' 'codex' '/workspace/Faturamento' ([TimeSpan]::FromMinutes(2))

# Arquivo de dados de exemplo (fora da pasta de status, que so le arquivos .json de sessao).
$criada = $agora.AddDays(-1).ToString('o')
$recente = $agora.AddHours(-2).ToString('o')
Gravar-Dados @"
{
  "demandas": [
    {
      "id": "sem-demanda",
      "titulo": "Sem demanda",
      "arquivada": false,
      "repositorios": [
        {
          "nome": "Faturamento",
          "pasta": "Faturamento",
          "sessoes": [
            { "agente": "claude", "execucao": "container", "sessionId": "0b6f1c2e-5d1a-4c8e-9f3a-2b7d4e6a8c10", "rotulo": "implementacao", "criadaEm": "$criada" }
          ]
        },
        {
          "nome": "Estoque",
          "pasta": "Estoque",
          "sessoes": [
            { "agente": "claude", "execucao": "container", "sessionId": "11111111-2222-3333-4444-555555555555", "criadaEm": "$criada" }
          ]
        }
      ]
    }
  ]
}
"@

# Arquivo de dados com varias demandas (Etapa 4a), para ver a tela agrupada:
#  - sem-demanda: as sessoes da Etapa 3 (aparece sempre que tem repositorios);
#  - CHG-142: Faturamento e Estoque (com uma sessao sem arquivo de status);
#  - CHG-150: a MESMA pasta Faturamento, com a propria sessao, iniciada ha 2 horas (por isso vem antes de CHG-142);
#  - CHG-099: arquivada (so aparece com "Mostrar arquivadas");
#  - CHG-200: demanda sem repositorios.
$variasJson = @"
{
  "demandas": [
    {
      "id": "sem-demanda",
      "titulo": "Sem demanda",
      "arquivada": false,
      "repositorios": [
        {
          "nome": "Faturamento",
          "pasta": "Faturamento",
          "sessoes": [
            { "agente": "claude", "execucao": "container", "sessionId": "0b6f1c2e-5d1a-4c8e-9f3a-2b7d4e6a8c10", "rotulo": "implementacao", "criadaEm": "$criada" }
          ]
        },
        {
          "nome": "Estoque",
          "pasta": "Estoque",
          "sessoes": [
            { "agente": "claude", "execucao": "container", "sessionId": "11111111-2222-3333-4444-555555555555", "criadaEm": "$criada" }
          ]
        }
      ]
    },
    {
      "id": "CHG-142",
      "titulo": "Ajuste NF-e",
      "criadaEm": "$criada",
      "arquivada": false,
      "repositorios": [
        {
          "nome": "Faturamento",
          "pasta": "Faturamento",@@LANCAMENTOS@@
          "sessoes": [
            { "agente": "claude", "execucao": "container", "sessionId": "33333333-4444-5555-6666-777777777777", "rotulo": "implementacao", "criadaEm": "$criada" }
          ]
        },
        {
          "nome": "Estoque",
          "pasta": "Estoque",@@LANCAMENTOS_ESTOQUE@@
          "sessoes": [
            { "agente": "claude", "execucao": "container", "sessionId": "55555555-6666-7777-8888-999999999999", "rotulo": "ajuste de saldo", "criadaEm": "$criada" },
            { "agente": "claude", "execucao": "container", "sessionId": "66666666-7777-8888-9999-aaaaaaaaaaaa", "rotulo": "sem arquivo de status", "criadaEm": "$criada" }
          ]
        }
      ]
    },
    {
      "id": "CHG-150",
      "titulo": "Relatorio mensal",
      "criadaEm": "$criada",
      "arquivada": false,
      "repositorios": [
        {
          "nome": "Faturamento",
          "pasta": "Faturamento",
          "sessoes": [
            { "agente": "claude", "execucao": "container", "sessionId": "77777777-8888-9999-aaaa-bbbbbbbbbbbb", "criadaEm": "$recente" }
          ]
        }
      ]
    },
    {
      "id": "CHG-099",
      "titulo": "Concluida",
      "criadaEm": "$criada",
      "arquivada": true,
      "repositorios": [
        {
          "nome": "Compras",
          "pasta": "Compras",
          "sessoes": [
            { "agente": "claude", "execucao": "container", "sessionId": "88888888-9999-aaaa-bbbb-cccccccccccc", "criadaEm": "$criada" }
          ]
        }
      ]
    },
    {
      "id": "CHG-200",
      "titulo": "Sem repositorios ainda",
      "criadaEm": "$criada",
      "arquivada": false,
      "repositorios": []
    }
  ]
}
"@

Gravar-DadosVarias $variasJson.Replace('@@LANCAMENTOS@@', '').Replace('@@LANCAMENTOS_ESTOQUE@@', '')

# Arquivo de dados com um lancamento pendente (Etapa 4c): igual ao de varias demandas, mas o repositorio Faturamento de
# CHG-142 tem um lancamento do Codex de uma hora atras, com rotulo. A sessao 99999999... do Codex, criada agora na pasta
# Faturamento, e vinculada sozinha a esse card ao abrir o painel. "Remover" a devolve a "Nao vinculadas" e ela nao volta.
$lancamentoJson = '"lancamentos": [ { "id": "aaaaaaaa-1111-4111-8111-aaaaaaaaaaaa", "agente": "codex", "execucao": "container", "rotulo": "ajuste automatico", "criadoEm": "' +
    $agora.AddHours(-1).ToString('o') + '" } ],'
[System.IO.File]::WriteAllText($DadosLancamento,
    $variasJson.Replace('@@LANCAMENTOS@@', $lancamentoJson).Replace('@@LANCAMENTOS_ESTOQUE@@', ''), $utf8)

# Arquivo de dados com lancamentos pendentes SEM sessao correspondente (Etapa 4d): o repositorio Estoque de CHG-142 tem
# dois lancamentos do Codex, um de 5 minutos atras (com rotulo) e um de 3 horas atras (sem rotulo). Nao ha sessao do Codex
# na pasta Estoque, entao nada os vincula: o card mostra as duas linhas "aguardando a primeira mensagem", a mais recente
# primeiro, com a acao "Cancelar". O repositorio Faturamento de CHG-142 fica sem lancamento.
$aguardandoJson = '"lancamentos": [ ' +
    '{ "id": "bbbbbbbb-2222-4222-8222-bbbbbbbbbbbb", "agente": "codex", "execucao": "container", "criadoEm": "' + $agora.AddHours(-3).ToString('o') + '" }, ' +
    '{ "id": "cccccccc-3333-4333-8333-cccccccccccc", "agente": "codex", "execucao": "container", "rotulo": "aguardando exemplo", "criadoEm": "' + $agora.AddMinutes(-5).ToString('o') + '" } ],'
[System.IO.File]::WriteAllText($DadosAguardando,
    $variasJson.Replace('@@LANCAMENTOS@@', '').Replace('@@LANCAMENTOS_ESTOQUE@@', $aguardandoJson), $utf8)

# Raiz de fontes de exemplo, com as pastas dos repositorios, para usar com --raiz-fontes.
function Remover-RaizExemplo([string]$raiz) {
    if (-not (Test-Path -LiteralPath $raiz)) { return }
    if ((Split-Path -Leaf $raiz) -notlike 'datapilot-exemplo*') {
        throw "Recusado: a raiz de exemplo '$raiz' deve ter nome iniciado por 'datapilot-exemplo'."
    }
    # Juncoes saem primeiro, so o atalho, para nunca apagar o conteudo do destino.
    Get-ChildItem -LiteralPath $raiz -Recurse -Force -Directory -ErrorAction SilentlyContinue |
        Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint } |
        ForEach-Object { [System.IO.Directory]::Delete($_.FullName) }
    Remove-Item -LiteralPath $raiz -Recurse -Force
}

Remover-RaizExemplo $RaizFontes
foreach ($repo in 'Faturamento', 'Estoque', 'Compras', 'Portal') { New-Item -ItemType Directory -Force -Path (Join-Path $RaizFontes $repo) | Out-Null }

# Arquivo de dados "Trabalhos e Sessoes": o de varias demandas, sessoes em "Sessoes" (sem-demanda) e UMA SESSAO EXCLUIDA
# (22222222..., do Claude em Estoque): ela existe na pasta de status, mas nao aparece em lugar nenhum do painel.
# Use uma copia, porque criar, excluir e vincular gravam no arquivo.
$trabalhosJson = @"
{
  "demandas": [
    {
      "id": "sem-demanda", "titulo": "Sem demanda", "arquivada": false,
      "repositorios": [
        { "nome": "Faturamento", "pasta": "Faturamento", "sessoes": [
            { "agente": "claude", "execucao": "container", "sessionId": "0b6f1c2e-5d1a-4c8e-9f3a-2b7d4e6a8c10", "rotulo": "implementacao", "criadaEm": "$criada" } ] },
        { "nome": "Estoque", "pasta": "Estoque", "sessoes": [
            { "agente": "claude", "execucao": "container", "sessionId": "11111111-2222-3333-4444-555555555555", "criadaEm": "$criada" } ] }
      ]
    },
    {
      "id": "t3f9a1c20", "titulo": "Ajuste NF-e", "criadaEm": "$criada", "arquivada": false,
      "repositorios": [
        { "nome": "Faturamento", "pasta": "Faturamento", "sessoes": [
            { "agente": "claude", "execucao": "container", "sessionId": "33333333-4444-5555-6666-777777777777", "rotulo": "implementacao", "criadaEm": "$criada" } ] },
        { "nome": "Estoque", "pasta": "Estoque", "sessoes": [
            { "agente": "claude", "execucao": "container", "sessionId": "55555555-6666-7777-8888-999999999999", "rotulo": "ajuste de saldo", "criadaEm": "$criada" },
            { "agente": "claude", "execucao": "container", "sessionId": "66666666-7777-8888-9999-aaaaaaaaaaaa", "criadaEm": "$criada" } ] }
      ]
    },
    {
      "id": "t7b20d4e1", "titulo": "Relatorio mensal", "criadaEm": "$criada", "arquivada": false,
      "repositorios": [
        { "nome": "Faturamento", "pasta": "Faturamento", "sessoes": [
            { "agente": "claude", "execucao": "container", "sessionId": "77777777-8888-9999-aaaa-bbbbbbbbbbbb", "criadaEm": "$criada" } ] },
        { "nome": "Portal", "pasta": "Portal", "sessoes": [] }
      ]
    },
    {
      "id": "t0000c0de", "titulo": "Sem repositorios ainda", "criadaEm": "$criada", "arquivada": false,
      "repositorios": []
    }
  ],
  "excluidas": [
    { "agente": "claude", "execucao": "container", "sessionId": "22222222-3333-4444-5555-666666666666", "excluidaEm": "$criada" }
  ]
}
"@
[System.IO.File]::WriteAllText($DadosTrabalhos, $trabalhosJson, $utf8)

Write-Output "Raiz de fontes de exemplo criada em: $RaizFontes"
Write-Output "Arquivo de dados de trabalhos e sessoes criado em: $DadosTrabalhos"
Write-Output "Pasta de exemplo criada em: $Pasta"
Write-Output "Arquivo de dados de exemplo criado em: $Dados"
Write-Output "Arquivo de dados de varias demandas criado em: $DadosVarias"
Write-Output "Arquivo de dados com lancamento pendente criado em: $DadosLancamento"
Write-Output "Arquivo de dados com lancamentos aguardando a primeira mensagem criado em: $DadosAguardando"
