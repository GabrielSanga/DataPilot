# Desenvolvimento e verificação

Guia técnico do DataPilot (o mapa do código está em [arquitetura.md](arquitetura.md)): como compilar, gerar os dados de exemplo e conferir cada funcionalidade. Os comandos são executados na raiz do repositório. Para a visão geral do produto, veja o [README](../README.md).

## Painel

Requer o SDK do .NET 10.

```bash
dotnet build
dotnet test
dotnet run --project src/DataPilot.Wpf
```

O painel lê `C:\ProgramData\Painel\sessoes` por padrão e nunca escreve nela.

As sessões abrem no container Docker ([instalacao-container.md](instalacao-container.md), que também traz a verificação dos scripts do container).

### Nomes na tela e no arquivo

Na tela, o que o arquivo de dados, o código e as specs chamam de **demanda** é o **trabalho**, e a seção que reúne as sessões fora de trabalhos é **Sessões** (a demanda fixa `sem-demanda`, que o painel cria sozinho quando precisa). Neste README, "trabalho" e "Sessões" são os nomes da tela; `demandas.json`, `sem-demanda` e `openspecChange` são os do arquivo.

### Pasta de exemplo e roteiro de conferência

Para ver o painel sem o container, gere os dados de exemplo (datas relativas ao momento da geração). O script cria a pasta de status, uma raiz de fontes de exemplo e os arquivos de dados, tudo em `$TEMP`:

```bash
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/exemplos/gerar-sessoes-exemplo.ps1
```

Para conferir só as sessões lidas da pasta de status (a seção **Sessões**), use um arquivo de dados que não existe; ele só seria criado numa alteração:

```bash
dotnet run --project src/DataPilot.Wpf -- --pasta-status "$TEMP/datapilot-exemplo" --dados "$TEMP/datapilot-vazio.json"
```

Logo após gerar, a janela deve mostrar:

- Em **Sessões**: da sessão iniciada mais recentemente para a mais antiga (`ex-agora` no topo, `ex-1-d` no fim), todas com o indicador cinza, porque nenhuma tem terminal aberto. `ex-formato-antigo`, gravado pelo hook antigo com `status` e `atualizado`, aparece normalmente.
- `ex-cwd-longo` com a pasta cortada em 260 caracteres (indicação `…`) e `ex-cwd-controle` sem quebras de linha.
- Não aparecem: os arquivos inválidos (`ex-json-ruim`, `ex-sem-cwd`, `ex-id-diferente`, `ex-grande`, `.tmp`).
- Ocultas até marcar **Mostrar antigas** (dentro de **Sessões**): `ex-antiga-7-d` e `ex-antiga-4-d`, iniciadas há mais de 3 dias.
- Passar o mouse sobre uma linha mostra a pasta completa e o identificador (e "Terminal aberto", quando há).

## Integração contínua (CI)

Todo pull request e todo push na `main` rodam o [ci.yml](../.github/workflows/ci.yml) no GitHub Actions: build e testes do painel no Windows, com o SDK do .NET 10, e testes do MCP do TFS no Docker. Os comandos são os mesmos deste guia.

O restore usa `--locked-mode`: se um pacote do painel mudar sem o `packages.lock.json` novo no commit, o CI falha.

## Publicar uma versão

Com a `main` verde, crie a tag e envie. O número segue o padrão `vMAIOR.MENOR.CORREÇÃO`:

```powershell
git switch main
git pull
git tag v1.2.0
git push origin v1.2.0
```

O [release.yml](../.github/workflows/release.yml) repete o CI, publica as imagens do ambiente (`datapilot-agente`, `datapilot-proxy` e `datapilot-mcp-tfs`) no GHCR com a tag da versão, gera o executável com o .NET incluído, empacota com o Velopack, junto com o `docker/compose.yml`, e publica no GitHub Releases. Se algo falhar antes, o release não é publicado.

Na primeira publicação, os três pacotes nascem privados no GHCR. Torne-os públicos uma vez (no GitHub, **Packages**, cada pacote, **Package settings**, **Change visibility**), senão o Docker de quem usa não consegue baixá-los. As imagens não levam segredo: a senha do TFS só é montada na hora de rodar.

As novidades que o usuário lê no sino vêm do [NOVIDADES.md](../NOVIDADES.md): o texto abaixo do número da versão publicada. Antes da tag, acrescente a versão no topo e deixe as anteriores:

```text
## 1.2.0

- O que mudou, para quem usa

## 1.1.0

- ...
```

É opcional: sem o número da versão no arquivo, ela sai sem novidades.

Uma versão publicada não se refaz: para corrigir, publique a seguinte. Mudanças em `docker/` vão na atualização: ao abrir, o painel instalado roda `docker compose up` com as imagens da própria versão, e o compose só recria os containers que mudaram ([instalacao-container.md](instalacao-container.md)).

## Atualização automática

O painel instalado procura uma versão nova nos releases do GitHub ao abrir, com o [Velopack](https://docs.velopack.io/), baixa em segundo plano e marca o sino do rodapé com um ponto amarelo. O sino abre as novidades da versão e o botão **Reiniciar e atualizar**; sem versão nova, mostra a versão em uso. Quem ignora o sino recebe a versão na próxima abertura. Compilado e aberto direto da pasta, o painel não procura atualização.

### Como testar sem publicar

Gere duas versões com um nome de teste, para não mexer no DataPilot instalado. O `vpk` tem de ser da mesma versão do pacote `Velopack` do `.csproj`.

```powershell
dotnet tool install -g vpk --version 1.2.161
foreach ($v in '1.1.0', '1.2.0') {
  dotnet publish src\DataPilot.Wpf -c Release -r win-x64 --self-contained -p:Version=$v -o "$env:TEMP\datapilot-$v"
  vpk pack --packId DataPilotTeste --packVersion $v --packDir "$env:TEMP\datapilot-$v" --mainExe DataPilot.exe --shortcuts None -o "$env:TEMP\datapilot-versoes-$v"
}
```

Instale a primeira e abra o painel apontando para a pasta da segunda. O sino deve ganhar o ponto amarelo, e o botão deve abrir a 1.2.0. As novidades só aparecem se o `vpk pack` receber um arquivo de texto em `--releaseNotes`:

```powershell
& "$env:TEMP\datapilot-versoes-1.1.0\DataPilotTeste-win-Setup.exe" --silent | Out-Null
& "$env:LOCALAPPDATA\DataPilotTeste\current\DataPilot.exe" --versoes "$env:TEMP\datapilot-versoes-1.2.0" --dados "$env:TEMP\datapilot-teste.json"
```

No fim, remova-o em **Aplicativos e recursos** do Windows.

Instalado, o painel de teste também prepara o ambiente, com as imagens da versão de teste e o mesmo projeto `datapilot` do ambiente de verdade. Use números de versões já publicadas, senão o rodapé mostra que a imagem não existe.

## Dependências do terminal

O terminal dentro do painel usa três pacotes, com versão exata no `DataPilot.Wpf.csproj` e hash fixado no `packages.lock.json`:

| Pacote | Versão | Por que é confiável |
|---|---|---|
| `Microsoft.Windows.Console.ConPTY` | `1.25.261109001` | Publicado pela Microsoft (dono verificado e prefixo reservado no NuGet). Pacote, `conpty.dll` e `OpenConsole.exe` assinados pela Microsoft. |
| `CI.Microsoft.Terminal.Wpf` | `1.25.260303002` | Repacote de uma conta não verificada (`CI2NugetRepackageTeam`), sem scripts de build. O que importa é que os dois binários têm assinatura Authenticode válida da Microsoft (Windows Terminal 1.25 Preview, commit `9ae724a` do `microsoft/terminal`). |
| `EasyWindowsTerminalControl` | `1.0.38` | Mantenedor individual (`MitchCapper`), licença MIT, DLL **sem assinatura**. A confiança vem da revisão do código no commit público `0741a4b`, apontado pelo pacote: sem rede, registro, carga dinâmica ou conteúdo em Base64; os P/Invoke são só de ConPTY e processo; a única escrita em arquivo é um log opcional, desligado. |

O app e os testes são só **x64**, porque a DLL do controle é marcada como AMD64. O `OpenConsole.exe` é copiado pelo `.csproj` para a pasta do `conpty.dll`; sem ele, o terminal cai no console do Windows, mais antigo.

### Como atualizar

Troque a versão no `.csproj`, rode `dotnet restore --force-evaluate`, repita as três conferências abaixo e só então versione o `packages.lock.json` novo.

1. **Assinatura dos binários da Microsoft** (PowerShell, com as versões novas nos caminhos). Os quatro têm de aparecer como `Valid` e `Microsoft Corporation`:

   ```powershell
   $p = "$env:USERPROFILE\.nuget\packages"
   $conpty = "$p\microsoft.windows.console.conpty\1.25.261109001"
   $wpf = "$p\ci.microsoft.terminal.wpf\1.25.260303002"
   Get-AuthenticodeSignature "$conpty\runtimes\win-x64\native\conpty.dll", "$conpty\build\native\runtimes\x64\OpenConsole.exe", "$wpf\lib\net8.0-windows7.0\Microsoft.Terminal.Wpf.dll", "$wpf\runtimes\win-x64\native\Microsoft.Terminal.Control.dll" |
     Format-List @{n='Arquivo';e={Split-Path $_.Path -Leaf}}, Status, @{n='Assinante';e={$_.SignerCertificate.Subject}}
   ```

2. **Diferença do código do `EasyWindowsTerminalControl`** entre o commit revisado e o da versão nova (campo `repository` do `.nuspec` do pacote). Leia a diferença inteira:

   ```powershell
   git clone https://github.com/MitchCapper/EasyWindowsTerminalControl
   git -C EasyWindowsTerminalControl diff 0741a4b <commit novo>
   ```

3. **Varredura de referências** na DLL do controle. Na 1.0.38 saem só os atributos `Assembly*`, `System.IO`, `conpty.dll`, `KERNEL32.dll`, a própria DLL e o endereço do repositório; qualquer nome de rede, registro, carga dinâmica ou Base64 que apareça precisa ser explicado:

   ```powershell
   $dll = "$env:USERPROFILE\.nuget\packages\easywindowsterminalcontrol\1.0.38\lib\net10.0-windows7.0\EasyWindowsTerminalControl.dll"
   $bytes = [IO.File]::ReadAllBytes($dll)
   $texto = [Text.Encoding]::UTF8.GetString($bytes) + [Text.Encoding]::Unicode.GetString($bytes)
   [regex]::Matches($texto, 'System\.Net[\w.]*|System\.IO[\w.]*|\w*Registry\w*|Assembly\w*|LoadFrom\w*|LoadFile\w*|LoadLibrary\w*|FromBase64\w*|\w*Socket\w*|HttpClient|WebClient|https?://[^\s\x00"<]+|\w+\.dll') | ForEach-Object Value | Sort-Object -Unique
   ```

## MCP do TFS

O código fica em `mcps/tfs` (organização em [arquitetura.md](arquitetura.md)). Não precisa de Python no Windows: os testes rodam no estágio `teste` da imagem, e a construção falha se algum teste falhar.

```powershell
docker build --target teste mcps\tfs
```

As dependências diretas ficam em `requirements.in` e `requirements-teste.in`. Os `requirements*.txt` travam versão e hash de tudo, e a imagem só instala com `--require-hashes`. Depois de mudar um `.in`, gere os dois de novo num container:

```powershell
docker run --rm -v "${PWD}\mcps\tfs:/w" -w /w python:3.12-slim sh -c "pip install -q pip-tools && pip-compile -q --generate-hashes --strip-extras --allow-unsafe -o requirements.txt requirements.in && pip-compile -q --generate-hashes --strip-extras --allow-unsafe -o requirements-teste.txt requirements-teste.in"
```

O SDK do MCP está na versão 2.x, em que o antigo `FastMCP` se chama `MCPServer`.

## Trabalhos, Sessões, abrir e retomar

### Organização da tela

A janela usa o tema escuro Graphite, com azul de destaque, qualquer que seja o modo claro ou escuro do Windows, inclusive na barra de título, que é do próprio painel: a marca **DataPilot** (leva a **Sessões**) e os botões de minimizar, maximizar e fechar, com o arrastar, o duplo clique, o menu do sistema e o encaixe do Windows. Os diálogos mantêm a barra do Windows. Fica calma por padrão: o verde é só do indicador das sessões com terminal aberto. Abaixo da barra há a lateral, a área da seção e um rodapé com a quantidade de terminais em execução.

- **Lateral (à esquerda):** **Nova sessão**, o grupo **IA interativa** (**Sessões** e **Trabalhos**, cada um com a quantidade), o grupo **IA agêntica** (**Agentes**, **Workflows** e **Execuções**, ainda só com "Em breve") e, no pé, **Configurações**. A seção à mostra ganha uma barra azul à esquerda; **Sessões** e **Trabalhos** mostram o indicador verde quando têm terminal aberto. O botão à esquerda da marca retrai a lateral numa faixa só com os ícones e a expande de novo. O painel abre em **Sessões**, com a lateral expandida.
- **Trabalhos:** o título, **Novo trabalho**, o filtro, **Mostrar arquivados** e uma linha por trabalho, com o título, as contagens em frase (`2 repositórios, 3 sessões`), o indicador verde, "Mais ações" e a seta; o identificador do trabalho nunca aparece. A lista é ordenada pela sessão iniciada mais recentemente (a `criadaEm` do registro); trabalhos sem sessões vêm depois, na ordem do arquivo, e os arquivados por último.
- **Detalhe de um trabalho:** **Todos os trabalhos** (volta para a lista), o título, **Vincular repositório**, "Mais ações" e um card por repositório: ícone, nome e "Mais ações"; as linhas das sessões; e, embaixo, o botão tracejado **Nova sessão**. Com 1080 de largura ou mais na área (janela por volta de 1400), os cards ficam em duas colunas. **Sessões** tem o mesmo cabeçalho da lista de trabalhos (**Nova sessão**, o filtro e **Mostrar antigas**) e as linhas das sessões, sem card. Erros e mensagens de operação aparecem numa faixa no topo desta área, com um botão para fechá-la.

A **linha da sessão** mostra, nesta ordem, um indicador redondo (verde enquanto o terminal da sessão está em execução numa aba do painel, cinza sem terminal ou com a aba encerrada), o agente (símbolo e nome na cor dele, como no diálogo de nova sessão), o rótulo (em branco quando não há; o que não cabe termina em reticências) e as ações. As sessões de um card vêm da iniciada mais recentemente para a mais antiga. "Terminal aberto" fica na dica (ao passar o mouse) e no nome acessível do indicador; com o **alto contraste** do Windows ligado, aparece em texto na linha. A linha do lançamento pendente do Codex segue a mesma regra.

O trabalho aberto e a rolagem não mudam sozinhos quando um terminal abre ou fecha ou a ordem dos trabalhos muda, nem quando você filtra. Se o trabalho aberto sair da lista (arquivado com os arquivados ocultos, ou deletado), a tela volta para a lista.

### Filtro

- **Filtro** (**Ctrl+F** leva o foco ao filtro da seção à mostra, **Sessões** ou a lista de **Trabalhos**; **Esc** limpa o texto): o de trabalhos compara com o título e os nomes dos repositórios, sem diferenciar maiúsculas nem acentos (`relatorio` acha "Relatório mensal").

### Menus "Mais ações" e atalhos

Cada linha e cada bloco mostra só a ação principal; o resto fica no menu "Mais ações" (botão `…`, o botão direito, a tecla de menu ou **Shift+F10** sobre a linha).

| Onde | Ações visíveis | No menu |
|---|---|---|
| Sessão | Retomar, Excluir (lixeira) | (sem menu) |
| Lançamento pendente | Abrir | Cancelar |
| Repositório | Nova sessão | Remover repositório |
| Trabalho | Vincular repositório | Editar, Arquivar ou Desarquivar |
| Seção Sessões | Nova sessão | (sem menu) |

Atalhos: **Ctrl+N** (nova sessão sem trabalho), **Ctrl+F** (filtro da seção) e **Ctrl+Tab** / **Ctrl+Shift+Tab** (aba seguinte e anterior). Com o foco num terminal, só os de trocar de aba ficam com o painel; o resto vai para o agente. O foco do teclado sempre aparece como um contorno azul de 2 px. Os diálogos não têm texto de ajuda permanente: **Enter** aciona o botão principal (que leva o nome da ação) e **Esc** cancela; uma restrição violada aparece como erro junto do campo, sem fechar o diálogo nem apagar o que foi digitado. As confirmações (excluir sessão, remover repositório, arquivar com terminal aberto, fechar um terminal em execução, fechar o painel com terminais em execução) são do próprio painel, têm o botão nomeado pela ação e **Cancelar** como padrão, então Enter não confirma uma exclusão.

Com o **alto contraste** do Windows ligado, a janela e os diálogos passam a usar as cores do sistema e a linha com terminal aberto mostra "terminal aberto" em texto. A troca vale na hora, também com o painel aberto. Todo o texto usa a Segoe UI.

### Ações

- **Novo trabalho** (topo de **Trabalhos**): só o título (1 a 80 caracteres). O painel gera o identificador interno (`t` e 8 dígitos hexadecimais), que não aparece na tela. **Editar** (menu do trabalho) altera só o título.
- **Arquivar** e **Desarquivar** (menu do trabalho). Arquivar um trabalho com terminal aberto pede confirmação. **Mostrar arquivados** (topo de **Trabalhos**) exibe os arquivados; eles não oferecem "Nova sessão" nem "Vincular repositório", mas "Retomar" continua disponível. **Sessões** não pode ser editada nem arquivada.
- **Vincular repositório** (topo do trabalho): abre a escolha de pasta do Windows, já em `C:\Fontes`, e aceita só pastas dentro de `C:\Fontes` ou `C:\openspec\ERP`, que o container enxerga. Uma pasta **direta** de `C:\Fontes` com nome `[A-Za-z0-9_.-]` é gravada só pelo nome, como antes; outra pasta desses locais é gravada pelo caminho completo (até 260 caracteres, sem atalho nem junção). Uma pasta recusada mostra o erro e nada é vinculado. O mesmo repositório pode estar em vários trabalhos, cada um com as próprias sessões. **Remover repositório** (menu do repositório) pede confirmação quando há sessões registradas no trabalho e não afeta o mesmo repositório em outros trabalhos.
- **Nova sessão** (pé do card do repositório): o diálogo pede só o agente (Claude ou Codex, em dois cards, com uma marca no escolhido) e um rótulo (obrigatório, até 40 caracteres, sem `;`) e abre, numa aba do painel, um terminal que chama o `abrir.sh` no container, pelo `docker exec`. O título da aba é `agente [- rótulo]`, sem o trabalho nem o repositório, também em **Sessões**. A sessão nova do Claude fica registrada no repositório desse trabalho.
- **Retomar** (linha da sessão): abre a conversa num terminal do painel. Se o terminal dessa sessão já estiver em execução, só mostra a aba dele (o mesmo vale para **Abrir** no lançamento pendente), sem verificar o Docker nem abrir outro processo; uma aba encerrada da mesma sessão dá lugar ao terminal novo.
- **Abas de terminal** (à direita da lateral): a aba fixa mostra a seção, com o nome e o ícone dela, e cada terminal ganha uma aba, com o indicador à esquerda e o título no centro. Acionar uma seção na lateral volta para a aba fixa. Os terminais ocultos continuam rodando. Quando o processo termina, a aba fica marcada como **encerrada**, com a última saída visível, até ser fechada. Fechar a aba de um terminal em execução, ou o painel com terminais em execução, pede confirmação e encerra o processo. Sem o processo pronto em 15 segundos, a aba diz que o terminal não iniciou. No terminal, **Tab** e **Shift+Tab** vão para o agente e o foco não sai dele; **Ctrl+C** copia o texto selecionado (sem seleção, vai para o agente), **Ctrl+V** cola e o botão direito copia a seleção ou cola.
- **Excluir** (lixeira na linha de toda sessão): depois de confirmar, tira a sessão do painel de vez. O registro sai de `demandas.json` e o identificador entra na lista `excluidas`; ela não aparece mais em lugar nenhum nem é vinculada sozinha. A conversa e a pasta de status não são tocadas. Não há "desfazer" na tela: para trazer a sessão de volta, apague o item de `excluidas` no arquivo.

Sessões registradas aparecem sempre no seu trabalho, sem esconder as antigas; as que não têm arquivo de status aparecem normalmente.

O comando é montado só com dados do arquivo de dados ou da escolha na tela, nunca com valores lidos de arquivos de status, com uma única exceção: o identificador e o agente de uma sessão que você retoma a partir de **Sessões** (ver abaixo). O `docker` é iniciado direto num pseudoconsole, sem shell, e nenhum argumento pode ter espaço nem aspas. Requer o ambiente do container.

### Sessões

**Sessões** reúne as sessões que não estão em nenhum trabalho: as abertas sem trabalho (**Nova sessão** nessa área), as que o painel não abriu (as do Codex e a sessão nova que o Claude cria depois de um `/clear`) e os lançamentos pendentes delas. Cada linha mostra o repositório. A opção **Mostrar antigas** fica nessa área e vale só para as sessões não registradas (as iniciadas há mais de 3 dias ficam ocultas por padrão, exceto com terminal aberto).

- **Nova sessão** (topo da área): abre o mesmo diálogo do agente e do rótulo, com mais o campo **Pasta do repositório**: **Escolher...** abre a escolha de pasta do Windows, e o caminho escolhido aparece no campo. Vale a mesma regra de pasta de **Vincular repositório**; uma pasta recusada mostra o motivo abaixo do campo, sem fechar o diálogo, e cancelar a escolha mantém a anterior. A pasta é vinculada a **Sessões**, se ainda não estiver, e a sessão abre e fica registrada nela.
- **Filtrar por rótulo** (topo da área): mostra só as sessões e os lançamentos pendentes com o texto no rótulo, sem diferenciar maiúsculas nem acentos. As sessões sem rótulo (como as que o painel não abriu) somem enquanto houver texto. **Esc** limpa. A quantidade na lateral continua contando todas.
- **Retomar** numa sessão registrada em Sessões: abre no repositório do registro. Numa sessão que o painel não registrou, o painel pergunta o **repositório** entre as pastas diretas de `C:\Fontes` (vem pré-selecionada a de mesmo nome que o último segmento da pasta de trabalho da sessão), registra a sessão em Sessões, nesse repositório, com `vinculadaEm`, e abre a conversa. Se o repositório escolhido não coincide com a pasta de trabalho, o painel avisa que a retomada pode não encontrar a conversa e só segue se você confirmar. Só identificadores no formato GUID (8-4-4-4-12) podem ser retomados; para os demais **Retomar** fica desabilitado, com o motivo na própria linha, e **Excluir** continua disponível.
- Do arquivo de status cruzam para `demandas.json` apenas o **identificador** e o **agente**: ao retomar uma sessão, por correspondência com um lançamento e ao **excluir** (aí vale a regra do hook, `[A-Za-z0-9_-]` até 100 caracteres, e o identificador só é comparado). A pasta de trabalho e a data do arquivo de status nunca são gravadas.

### Vínculo automático do Codex

O Codex cria o identificador da sessão depois de aberto, então o painel não o conhece ao abrir a aba. Em **Nova sessão** com o Codex, o painel grava no repositório do card um **lançamento pendente** (agente, rótulo e data) em `demandas.json`, antes de abrir o terminal; se o terminal não abrir, o lançamento é desfeito. "Nova sessão" do Claude e **Retomar** não geram lançamento.

O Codex só dispara o `SessionStart`, e o hook só cria o arquivo de status, ao receber a primeira mensagem. Quando surge uma sessão do Codex ainda não registrada, com identificador GUID, cuja pasta de trabalho termina no nome do repositório (sem diferenciar maiúsculas) e cujo arquivo `<id>.json` foi criado na data do lançamento ou depois, o painel a registra naquele trabalho e repositório, com o rótulo do lançamento e `vinculadaEm`, sem outra ação. A data de criação é lida do sistema de arquivos; o hook cria o arquivo uma vez só e não o regrava, nem na retomada (verificado em `docker/testes/verificar.sh`). A aba aberta pelo lançamento passa a ser a da sessão no mesmo instante, então a linha continua verde e **Retomar** mostra essa aba. Sessões excluídas nunca são vinculadas.

Limites:

- Cada lançamento vincula **uma** sessão e deixa de existir ao ser usado; por isso uma sessão excluída não volta sozinha.
- Um lançamento não usado vale por **24 horas** (e é removido ao gravar outro no mesmo repositório). Trabalho arquivado ou repositório removido não vinculam.
- Havendo vários lançamentos pendentes para a mesma pasta, vale o **mais recente** anterior à criação da sessão. Com o mesmo repositório em dois trabalhos e dois cliques sem mensagem entre eles, as sessões podem cair no trabalho trocado; exclua a sessão e abra outra, ou vincule à mão.
- Uma sessão antiga do Codex na mesma pasta, criada antes do clique, continua em **Sessões**.
- Uma sessão do Codex aberta à mão na mesma pasta, depois do clique e antes da sessão do painel, pode ocupar o lançamento; **Excluir** e o vínculo manual corrigem.
- Continuam manuais: sessões abertas fora do painel, a criada por `/clear` no Claude e a segunda conversa no mesmo terminal do Codex.
- Do arquivo de status só o identificador e o agente são gravados; o nome da pasta e a data de criação do arquivo apenas são comparados com o lançamento, nunca gravados nem usados em comandos.

#### Roteiro do vínculo automático (Etapa 4c)

O script de exemplo também gera `datapilot-exemplo-lancamento.json`: o de vários trabalhos com um lançamento pendente do Codex (rótulo `ajuste automatico`) no card `Faturamento` de `CHG-142` ("Ajuste NF-e"), de uma hora atrás. A sessão de exemplo do Codex `99999999-aaaa-bbbb-cccc-dddddddddddd` (pasta `Faturamento`) é criada na hora da geração, portanto depois do lançamento. Trabalhe numa cópia, porque o vínculo grava no arquivo:

```bash
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/exemplos/gerar-sessoes-exemplo.ps1
cp "$TEMP/datapilot-exemplo-lancamento.json" "$TEMP/datapilot-automatico.json"
dotnet run --project src/DataPilot.Wpf -- --pasta-status "$TEMP/datapilot-exemplo" --dados "$TEMP/datapilot-automatico.json"
```

- Em **Trabalhos**, entre em "Ajuste NF-e": a sessão do Codex aparece direto no card `Faturamento`, com o rótulo `ajuste automatico`, e não aparece em **Sessões**. O trabalho selecionado não muda.
- No arquivo copiado, o lançamento sumiu e a sessão tem `agente`, `sessionId`, `rotulo`, `criadaEm` e `vinculadaEm`, sem a pasta de trabalho.
- **Excluir** a sessão (lixeira da linha, confirmando): ela some do painel e não é vinculada de novo.
- Com `datapilot-exemplo-varias-demandas.json` (sem lançamento) a mesma sessão fica em **Sessões**.

### Sessão ainda sem mensagem (Etapa 4d)

Uma sessão que ainda não recebeu a primeira mensagem se comporta de um jeito diferente em cada agente.

**Codex: a linha "aguardando a primeira mensagem".** Entre o clique em **Nova sessão** e a primeira mensagem, o Codex não cria arquivo de status. Nesse intervalo o card mostra uma linha para o lançamento pendente, depois das sessões registradas, com o agente, o rótulo (quando houver) e o texto "aguardando a primeira mensagem". Com vários lançamentos, o mais recente vem primeiro.

- A linha não é uma sessão: só tem **Abrir** e, no menu "Mais ações", **Cancelar** (sem **Retomar** nem **Excluir**). Ela não entra na quantidade de sessões do trabalho nem na ordem da lista.
- Quando a primeira mensagem chega e o vínculo automático acontece, a linha dá lugar à sessão na mesma atualização da tela.
- Lançamentos vencidos (mais de 24 horas) e os de trabalho arquivado não são mostrados.
- **Abrir** abre o Codex de novo no mesmo repositório, com o rótulo do lançamento. Serve para a aba fechada antes da primeira mensagem: como ainda não existe conversa, é o equivalente a retomar. O lançamento é reaproveitado, então o card continua com uma linha só, e a data dele passa a ser a desse clique (as 24 horas recomeçam). Se a aba anterior ainda estiver aberta, a primeira das duas a receber mensagem fica no card e a outra vai para **Sessões**.
- **Cancelar** remove só aquele lançamento de `demandas.json`, sem confirmar e sem fechar a aba. Se a aba continuar aberta e receber uma mensagem, a sessão vai para **Sessões** e pode ser vinculada à mão. Cancelar um lançamento que outra janela do painel acabou de usar não altera nada.

**Claude: retomar uma sessão fechada antes da primeira mensagem.** O Claude só grava a conversa depois da primeira mensagem, então `claude --resume` não encontra uma sessão fechada antes disso e termina com erro. O `abrir.sh` trata esse caso: se a retomada do Claude terminar com código diferente de 0 em menos de 30 segundos, ele avisa "A conversa ainda nao tem mensagens" e inicia o Claude com `--session-id` e o mesmo identificador, de modo que o registro e o arquivo de status continuam valendo. Uma retomada que falha depois de 30 segundos e a retomada do Codex nunca têm segunda tentativa. O comando montado pelo painel não muda.

#### Roteiro da linha do lançamento pendente (Etapa 4d)

O script de exemplo também gera `datapilot-exemplo-aguardando.json`: o de vários trabalhos com dois lançamentos pendentes do Codex no card `Estoque` de `CHG-142`, um de 5 minutos atrás (rótulo `aguardando exemplo`) e um de 3 horas atrás (sem rótulo). Não há sessão do Codex na pasta `Estoque`, então nada os vincula. Trabalhe numa cópia, porque **Cancelar** grava no arquivo:

```bash
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/exemplos/gerar-sessoes-exemplo.ps1
cp "$TEMP/datapilot-exemplo-aguardando.json" "$TEMP/datapilot-aguardando.json"
dotnet run --project src/DataPilot.Wpf -- --pasta-status "$TEMP/datapilot-exemplo" --dados "$TEMP/datapilot-aguardando.json"
```

- Em **Trabalhos**, entre em "Ajuste NF-e": o card `Estoque` mostra as duas sessões e, depois delas, duas linhas do Codex "aguardando a primeira mensagem" (primeiro a de rótulo `aguardando exemplo`, depois a sem rótulo), cada uma com **Abrir** e, no menu "Mais ações", **Cancelar**. O resumo do trabalho continua `2 repositórios, 3 sessões`.
- **Cancelar** (menu da linha) a linha `aguardando exemplo`: só ela some, a sem rótulo continua, o trabalho continua selecionado e o arquivo copiado perde só aquele lançamento.
- Para ver a substituição pela sessão, com o painel aberto crie na pasta de status um arquivo de uma sessão do Codex com `cwd` `/workspace/Estoque` (GUID novo, com `agente` `codex`, `session_id` e `cwd`): a linha restante é substituída pela sessão, sem o lançamento no arquivo, e o trabalho selecionado não muda.
- Com `datapilot-exemplo-varias-demandas.json` (sem lançamento) o card `Estoque` não mostra nenhuma linha de lançamento.

#### Roteiro da retomada sem mensagem (Etapa 4d)

1. Rode a verificação dos scripts do container ([instalacao-container.md](instalacao-container.md), passo 6): a última linha deve terminar com `Falhas: 0`.
2. No painel, abra uma sessão **nova do Claude** pelo card, feche a aba **sem digitar nada** (não use `/exit`) e acione **Retomar**: o terminal avisa que a conversa ainda não tem mensagens, o Claude abre com o mesmo identificador, a linha do card fica verde e continua valendo.
3. Numa sessão do Claude com mensagens, feche a aba e acione **Retomar**: a conversa volta com o histórico e não há aviso.

### Raiz dos fontes

A escolha de pasta abre em `C:\Fontes`, e os repositórios gravados só pelo nome ficam nela. Para usar outra raiz, sem tocar em `C:\Fontes`:

```bash
dotnet run --project src/DataPilot.Wpf -- --raiz-fontes "$TEMP/datapilot-exemplo-fontes"
```

### Arquivo de dados

O painel guarda trabalhos, repositórios, sessões abertas por ele e as sessões excluídas em `%APPDATA%\Painel\demandas.json`. O arquivo só é criado na primeira alteração. A lista `excluidas` guarda, para cada sessão excluída, `agente`, `sessionId` e `excluidaEm`. O arquivo gravado pelas versões anteriores é lido sem conversão: o campo `openspecChange` é ignorado e continua no arquivo, e o arquivo sem `excluidas` é carregado normalmente. Sessões e lançamentos sem `execucao` igual a `container` não são carregados, mas continuam no arquivo. Recomenda-se copiar o arquivo antes do primeiro uso da versão nova. Se existir e não puder ser lido, o painel mostra um aviso com o caminho, não grava nada e desabilita criar e alterar trabalhos, abrir e retomar (a lista continua funcionando). Para usar outro arquivo, sem tocar nos dados reais:

```bash
dotnet run --project src/DataPilot.Wpf -- --dados "$TEMP/meus-dados.json"
```

Ao carregar, entradas inválidas são desconsideradas: trabalho com `id` ou título fora das regras ou com `id` repetido (vale o primeiro), repositório com pasta inválida ou repetida no mesmo trabalho, sessão com identificador que não seja GUID ou agente desconhecido, identificador de sessão repetido no arquivo (vale a primeira) e item de `excluidas` com agente desconhecido ou identificador fora da regra do hook.

### Roteiro de verificação

Com os arquivos gerados pelo script (`datapilot-exemplo` e `datapilot-exemplo-varias-demandas.json`):

```bash
dotnet run --project src/DataPilot.Wpf -- --pasta-status "$TEMP/datapilot-exemplo" --dados "$TEMP/datapilot-exemplo-varias-demandas.json"
```

- **Trabalhos** mostra, nesta ordem: "Relatorio mensal" (sessão iniciada há 2 horas), "Ajuste NF-e" (sessões de 1 dia), e "Sem repositorios ainda" (nenhum repositório, nenhuma sessão). "Concluida" só aparece com **Mostrar arquivados**, por último e marcada como arquivada.
- Em "Ajuste NF-e": dois cards, `Faturamento` e `Estoque`; em `Estoque`, as sessões "ajuste de saldo" e "sem arquivo de status", as duas com o indicador cinza e **Retomar**. Retomar uma deixa a linha, o trabalho e o card verdes; fechar a aba os devolve ao cinza, sem mudar a seleção.
- `Faturamento` aparece em "Ajuste NF-e", em "Relatorio mensal" e em **Sessões**, cada um com a própria sessão.
- Em **Sessões**, as sessões registradas de `Faturamento` e `Estoque` têm **Retomar**, e a linha mostra o repositório de abertura (vale o registrado).
- Em "Sem repositorios ainda", a área orienta a vincular um repositório e não há cards.
- Para ver o aviso de dados indisponíveis, aponte `--dados` para um arquivo com texto que não seja JSON: **Novo trabalho** e as ações dos trabalhos ficam desabilitados e o arquivo não é alterado.
- Para ver o estado de nenhum trabalho, aponte `--dados` para um arquivo que não existe: **Trabalhos** orienta a criar um trabalho ou usar **Sessões**.

Com os dados reais (grupo 6 de `openspec/changes/archive/2026-11-14-etapa-4a-demandas/tasks.md`): copie o `demandas.json`, abra o painel com `--dados` apontando para a cópia e confira que **Sessões** traz os repositórios e as sessões do container, e que **Retomar** abre a conversa certa.

### Roteiro de trabalhos e sessões

O script também gera `datapilot-exemplo-trabalhos.json`, no formato novo: trabalhos com repositórios e sessões, as sessões de **Sessões** (a sessão `11111111-...`, registrada em `Estoque`, e as lidas da pasta de status) e **uma sessão excluída** (`22222222-3333-4444-5555-666666666666`, do Claude em `Estoque`), que existe na pasta de status mas não aparece em lugar nenhum. Trabalhe numa cópia, porque criar, excluir e vincular gravam no arquivo:

```bash
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/exemplos/gerar-sessoes-exemplo.ps1
cp "$TEMP/datapilot-exemplo-trabalhos.json" "$TEMP/datapilot-trabalhos.json"
dotnet run --project src/DataPilot.Wpf -- --pasta-status "$TEMP/datapilot-exemplo" --dados "$TEMP/datapilot-trabalhos.json" --raiz-fontes "$TEMP/datapilot-exemplo-fontes"
```

Confira na tela:

- **Sem identificador:** nenhum texto da janela nem dos diálogos mostra o identificador de um trabalho. **Novo trabalho** abre um diálogo só com o título, sem texto de ajuda; um título vazio mostra o erro junto do campo.
- **Sessões:** a quantidade confere e a sessão excluída não aparece. Cada linha mostra o indicador, o agente, o repositório, **Retomar** e a lixeira.
- **Linha de sessão num trabalho:** sem rótulo o lugar fica em branco, só **Retomar** e a lixeira, sem menu. Com o terminal aberto, "Terminal aberto" aparece na dica e, com o alto contraste ligado, em texto.
- **Excluir:** a lixeira abre a confirmação "Excluir esta sessão?" com os botões **Excluir sessão** e **Cancelar**; **Enter** cancela.

Conferência manual com sessões reais (grupo 5 de `openspec/changes/archive/2026-11-26-trabalhos-e-sessoes/tasks.md`):

1. Crie um trabalho só com o título e vincule um repositório de `C:\Fontes` pela escolha de pasta: o card dele aparece e nenhum identificador aparece.
2. Tente vincular uma pasta fora de `C:\Fontes` (por exemplo `C:\Windows`): o painel mostra o erro e nada é vinculado.
3. Em **Sessões**, use **Nova sessão** para abrir uma sessão do Claude e uma do Codex: as duas aparecem lá e **Retomar** abre a conversa certa. Abra uma sessão à mão, pelo `docker exec`, e retome-a por **Sessões** escolhendo o repositório.
4. Exclua uma sessão de um trabalho e uma de **Sessões**: elas somem do painel, inclusive depois de reabri-lo, e **Enter** na confirmação não exclui.
5. Abra uma sessão por um trabalho cujo título contém `;`: o título da aba usa `,` no lugar.

### Roteiro do design e da usabilidade

Abra o painel com os exemplos (o arquivo de dados é uma cópia, porque ações como excluir e arquivar gravam nele):

```bash
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/exemplos/gerar-sessoes-exemplo.ps1
cp "$TEMP/datapilot-exemplo-aguardando.json" "$TEMP/datapilot-design.json"
dotnet run --project src/DataPilot.Wpf -- --pasta-status "$TEMP/datapilot-exemplo" --dados "$TEMP/datapilot-design.json" --raiz-fontes "$TEMP/datapilot-exemplo-fontes"
```

- **Seções:** o painel abre em **Sessões**; **Agentes**, **Workflows** e **Execuções** mostram só o título e "Em breve"; a aba fixa acompanha o nome da seção.
- **Filtro:** em **Trabalhos**, **Ctrl+F** leva ao campo; `estoque` mostra "Ajuste NF-e"; `relatorio` acha "Relatorio mensal"; **Esc** limpa o filtro.
- **Indicador:** todas as linhas começam cinza; **Abrir** na linha `aguardando a primeira mensagem` deixa ela e o trabalho verdes, e o menu dela tem **Cancelar**.
- **Cards e sessões:** maximize a janela (monitor de 1920) e os dois cards de "Ajuste NF-e" ficam lado a lado; no tamanho padrão voltam a uma coluna, sem rolagem horizontal. Claude e Codex têm símbolo e cor diferentes nas linhas e no diálogo de nova sessão.
- **Menus:** com o foco no cabeçalho de um repositório, **Shift+F10** abre "Mais ações" (Remover repositório).
- **Diálogos:** **Ctrl+N** abre o diálogo da nova sessão, com o campo da pasta; **Esc** cancela.
- **Confirmação:** a lixeira de uma sessão abre a confirmação com os botões "Excluir sessão" e "Cancelar"; **Enter** cancela.
- **Faixa de erro:** com `--dados` apontando para um arquivo somente leitura, arquivar um trabalho mostra a faixa de erro no topo da janela, com os avisos, e o botão de fechar, e o resto da janela segue utilizável.

Conferência manual (grupo 6 de `openspec/changes/archive/2026-11-18-design-e-usabilidade/tasks.md`):

1. Use o painel com sessões reais por um dia: as sessões com terminal aberto e as mais recentes são a primeira coisa que se vê.
2. Percorra a janela e todos os diálogos só com o teclado: o foco é sempre visível e os atalhos e menus funcionam.
3. Ligue o alto contraste do Windows com o painel aberto: a janela e os diálogos passam a usar as cores do sistema e a linha com terminal aberto mostra "terminal aberto" em texto.
