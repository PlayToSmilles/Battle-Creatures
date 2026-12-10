# Build e execução Windows

Ferramentas previamente instaladas: Windows 11 Pro x64, Git 2.54.0.windows.1, SDK .NET 10.0.300 e 10.0.302, runtime .NET 10.0.10. Foi escolhido **SDK 10.0.302** em `global.json`, alvo `net10.0` e **MonoGame.Framework.DesktopGL 3.8.6.1**, versão estável consultada no NuGet. Não foram instalados SDKs, templates globais ou componentes Windows nesta etapa.

Pacotes de teste fixados: Microsoft.NET.Test.Sdk 17.14.1, xUnit 2.9.3 e runner Visual Studio 3.1.4. Dependências transitivas e hashes estão nos `packages.lock.json`. DesktopGL traz SDL 2.32.10.2, OpenAL 1.24.3.4 e NVorbis 0.10.4 pelos pacotes MonoGame; não é preciso instalar SDL globalmente. Não se usa MGCB: PNGs são carregados diretamente, e fonte/terreno/VFX são primitivas originais.

No PowerShell, a partir de `D:\dev\Pokemon`:

```powershell
dotnet restore LivingEmerald.sln
dotnet build LivingEmerald.sln -c Release
dotnet test LivingEmerald.sln -c Release
dotnet run --project src/LivingEmerald.Game -c Release
```

Publicação autocontida Windows x64, sem exigir SDK/runtime .NET no computador que executa:

```powershell
dotnet publish src/LivingEmerald.Game/LivingEmerald.Game.csproj -c Release -r win-x64 --self-contained true -o artifacts/windows
& .\artifacts\windows\LivingEmerald.Game.exe
```

Manter **toda a pasta publicada**, inclusive DLLs nativas, runtime e `assets/`. A GPU precisa suportar o OpenGL usado pelo DesktopGL. O build e a execução são nativos no Windows; não executar comandos WSL. O executável não lê ROM e não depende do projeto arquivado.

PLE-002: a execução normal começa no modo manual. WASD/setas movem, mouse mira, 1–4 atacam, Tab alterna para autônomo, R reinicia e Esc sai. Aguarde o fim da ação caso Tab mostre troca agendada. A confirmação física de WASD/setas, Tab e Esc foi fornecida pelo responsável nesta etapa. A mira pelo mouse foi acrescentada em seguida, conforme sua solicitação. Consulte o [relatório da PLE-002](PLE-002_REPORT.md) para as evidências e resultados atuais.

Configuração opcional, com escala inteira:

```powershell
& .\artifacts\windows\LivingEmerald.Game.exe --width 640 --height 360 --scale 2
```

Diagnóstico reproduzível (janela real, não teste headless):

```powershell
& .\artifacts\windows\LivingEmerald.Game.exe --auto-demo --smoke-seconds 100 --capture D:\dev\Pokemon\docs\evidence\replay.png --report D:\dev\Pokemon\docs\evidence\replay.json
```

`--auto-demo` emite ordens normais assim que disponíveis, priorizando Tackle/Water Gun/Mud-Slap; não altera atributos ou regras de combate. Sem a opção, o jogador deve ordenar cada ataque. `--smoke-seconds` encerra a execução após o tempo de simulação. `--capture` salva PNGs do RenderTarget no primeiro lançamento, impacto, onda e resultado; `--report` salva diagnóstico no encerramento. Esses diagnósticos não são salvamentos do jogo.

Logs e TRX da PLE-002 em `docs/evidence/ple002/` (os da PLE-001 foram preservados). Não declarar validação visual só por existir uma imagem; o relatório indica quais capturas foram inspecionadas. Para restaurar recursos, usar o commit e URLs individuais de `assets/provenance/imported-assets.json`, verificando SHA-256; não clonar toda a coleção.

Fontes de compatibilidade: [MonoGame: requisitos .NET](https://docs.monogame.net/articles/getting_started/1_setting_up_your_os_for_development_windows.html), [pacote estável](https://www.nuget.org/packages/MonoGame.Framework.DesktopGL/3.8.6.1), [DesktopGL](https://docs.monogame.net/articles/getting_started/platforms.html).

## Revisão reproduzível da PLE-003.1

Os 64 testes incluem os 53 anteriores, regressão com assinatura capturada antes da alteração e testes da timeline sem GPU. Nenhuma ferramenta, dependência NuGet adicional ou componente Windows foi instalado nesta etapa. O teste referencia o Game para acessar a timeline; MonoGame permanece fora do Core.

```powershell
& .\artifacts\windows\LivingEmerald.Game.exe --vfx-review --capture D:\dev\Pokemon\docs\evidence\ple003-1\local-review\review.png --report D:\dev\Pokemon\docs\evidence\ple003-1\local-review\runtime.json
.\scripts\Build-VfxContactSheets.ps1 -Evidence .\docs\evidence\ple003-1\local-review
```

O modo leva cerca de 75 segundos e encerra ao completar 20 cenários; requer a mesma GPU/janela do jogo. Cria a pasta de destino, sequências PNG amostradas a cada seis frames e em torno dos eventos reais, além de JSON com eventos e verificações de reset. As folhas são recortes ampliados por inteiro dessas imagens, com frame/tempo/evento, não imagens sintéticas. Use uma pasta nova para cada execução, evitando misturar capturas antigas. Evidência final da entrega em `docs/evidence/ple003-1/final/`; execuções preliminares permanecem na raiz da etapa. Relatório: [PLE-003.1](PLE-003.1_REPORT.md).

## PLE-003.2 — Diagnóstico dos impactos

```powershell
& .\artifacts\windows\LivingEmerald.Game.exe --impact-review --capture D:\dev\Pokemon\docs\evidence\ple003-2\local-review\impact.png --report D:\dev\Pokemon\docs\evidence\ple003-2\local-review\runtime.json
.\scripts\Build-ImpactContactSheets.ps1 -Evidence .\docs\evidence\ple003-2\local-review
```

São 16 cenários, cerca de 62 s de updates, com capturas reais e logs por frame. Use pasta nova. Inclui Tackle/água acertando e errando, diagonais, pedra, borda, impactos consecutivos, golpe letal (fixture com HP inicial 3), atributos, reset após impacto, mira sob tremor, lama e bolha. `--vfx-review` anterior permanece disponível. Diagnósticos não alteram a execução normal, que começa manual.

Nenhuma dependência, ferramenta global ou componente de sistema foi instalado na PLE-003.2. Build/test/publicação continuam pelos comandos anteriores. Executável autocontido mantém a pasta inteira e não usa WSL. Evidência final desta etapa em `docs/evidence/ple003-2/verified/`; relatório em [PLE-003.2_REPORT](PLE-003.2_REPORT.md).



## PLE-003.3 — Diagnóstico de movimento durante ataques

```powershell
& .\artifacts\windows\LivingEmerald.Game.exe --movement-review --capture D:\dev\Pokemon\docs\evidence\ple003-3\local-review\movement.png --report D:\dev\Pokemon\docs\evidence\ple003-3\local-review\runtime.json
.\scripts\Audit-ImpactReview.ps1 -Evidence .\docs\evidence\ple003-3\local-review -Movement
.\scripts\Build-ImpactContactSheets.ps1 -Evidence .\docs\evidence\ple003-3\local-review -Movement
```

O mesmo diagnóstico real foi estendido com 13 cenários (~42 s), entradas comuns e registro das fases, multiplicadores, direção, pose, velocidade e projéteis por update. Usa o pacote publicado com dados normais, sem gerar dano sintético ou mudar atributos. Inclui recuo, lateral, diagonal, Growl correndo, Tackle, Bubble/Tail Whip autônomos, pedra, knockback durante ação, hitstop com movimento, retorno da orientação, Mudkip autônomo e reset. Use pasta nova a cada execução. As auditorias de geometria assumem a resolução padrão de 480×270 desses fixtures.

Evidência definitiva em `docs/evidence/ple003-3/final/`; relatório em [PLE-003.3](PLE-003.3_REPORT.md). Nenhuma ferramenta, componente Windows ou dependência nova foi instalada. O Developer Lab é uma etapa futura, não uma opção desta versão.


## Clone limpo e arquivos gerados — Git Hygiene

Esta sequência aplica-se ao projeto com as mudanças revisadas de build/lockfiles da auditoria, cuja publicação foi autorizada após a revisão. A validação usou clone real do GitHub, checkout esparso sem docs/evidence e aplicação somente dos metadados locais propostos.

Pré-requisitos: Windows x64, Git, SDK .NET 10.0.302 ou patch compatível com global.json, acesso a nuget.org no primeiro restore e GPU compatível com DesktopGL para executar. O repositório privado requer autenticação Git.

```powershell
git clone https://github.com/PlayToSmilles/Battle-Creatures.git
Set-Location Battle-Creatures
dotnet restore LivingEmerald.sln --locked-mode
dotnet build LivingEmerald.sln -c Release --no-restore
dotnet test LivingEmerald.sln -c Release --no-build --no-restore
dotnet publish src/LivingEmerald.Game/LivingEmerald.Game.csproj -c Release -r win-x64 --self-contained true -p:RestoreLockedMode=true -o artifacts/windows
& .\artifacts\windows\LivingEmerald.Game.exe
```

RuntimeIdentifiers=win-x64 no Directory.Build.props mantém o mesmo grafo de dependências durante restore/build/test/publicação. O ajuste não muda versões de pacotes nem jogabilidade. Atualizações deliberadas de dependências e avisos de software devem ser revisadas separadamente.

Não há gráfico externo obrigatório para baixar à parte. Os sprites mínimos, XML, créditos e licenças estão em assets; URLs fixadas e SHA-256 ficam em assets/provenance/imported-assets.json. Se algum arquivo se perder, restaurar apenas sua URL individual e conferir o hash, sem importar coleções completas. A reprodução técnica não concede permissão de redistribuir os sprites oficiais: consultar CREDITS.

SDK, Git e pacotes NuGet são os pré-requisitos externos. O runtime .NET entra na publicação autocontida. A auditoria também validou restore em cache NuGet isolado, sem cache HTTP global. A pesquisa não usada pelo runtime está documentada em ASSET_RESEARCH.md e research/effects-manifest.json; suas imagens não precisam ser obtidas para compilar ou executar.

A política de .gitignore mantém evidências, logs, bin/obj, artifacts, TestResults, backups e dados pessoais locais. Os arquivos de docs/evidence foram retirados somente do índice mediante autorização após a auditoria, preservando as cópias locais. Os relatórios históricos permanecem versionados e suas evidências continuam no arquivo local e no commit inicial.

Para recuperar as evidências históricas quando o commit estiver disponível localmente, sem reescrever o histórico:

```powershell
New-Item -ItemType Directory -Force artifacts | Out-Null
git archive --format=zip -o artifacts/historical-evidence.zip 8997ee7 -- docs/evidence
```

Gerar novos diagnósticos com os comandos anteriores em pasta nova. Um clone superficial do commit de limpeza precisará buscar o commit histórico para acessar as evidências antigas. git clone --depth 1 permite obter o tip sem evidências; um clone completo mantém todo o histórico anterior.
