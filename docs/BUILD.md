# Build e execução em Windows e Linux

## Candidatos de balanceamento no Developer Lab — PLE-004.7B

```bash
./artifacts/linux-ple004-7b/LivingEmerald.Game --developer-lab
./artifacts/linux-ple004-7b/LivingEmerald.Game --developer-lab --balance-trial aggressive
```

O primeiro comando abre a política de referência. O segundo ativa o peso de efeitos 0,80 para o Agressivo. Para comparar a renovação saturada do Estratégico, use `--balance-trial renewal` isoladamente ou `--balance-trial combined` para os dois ajustes. A opção vale para a sessão e para a aba **SIM**. O JSON registra a opção em `settings.balanceTrial` quando ativa.

Para experimentar Scratch a 58 px, ajuste **F1 → Golpes → Scratch → Básicos → Alcance** e use **Aplicar e reiniciar**. A publicação Linux traz o perfil de 58 px em uma raiz isolada. [Comandos, cenários e resultados](PLE-004.7B_REPORT.md#10-instruções-de-avaliação-jogável)

## Combinações e perfis no Developer Lab — PLE-004.6C

```bash
./artifacts/linux-ple004-6c/LivingEmerald.Game --developer-lab
```

No painel **F1 → Espécies → Duelo**, selecione **Perfil do jogador** e **Perfil do rival** pelos mesmos controles usados para escolher as espécies. **Aplicar e reiniciar** ativa os perfis na sessão, e **R** conserva os perfis aplicados. O jogador continua dando as ordens ao alternar para o modo autônomo com **Tab**. Para ver a IA escolhendo golpes, observe o rival ou rode um lote na aba **SIM**.

Em **Debug → Estado e golpes da IA**, a leitura mostra o perfil, os pesos de aproximação e efeitos e a contribuição esperada `EF` por alternativa. A linha de posicionamento mostra o peso de risco `R`. A linha `APROVEITA` aparece quando o golpe escolhido prevê ganho sobre uma defesa reduzida no instante do contato. Na aba **SIM**, escolha **Perfil do primeiro** e **Perfil do segundo**. O JSON da versão 7 identifica os perfis em `settings` e conta `effectsApplied` por golpe. Os arquivos de espécies e golpes conservam seu formato e os perfis comportamentais do duelo ficam na sessão. [Relatório e reprodução](PLE-004.6C_REPORT.md)

## Posicionamento e defesa no Developer Lab — PLE-004.6B

```bash
./artifacts/linux-ple004-6b/LivingEmerald.Game --developer-lab
```

Em **F1 → Debug**, ligue **Estado e golpes da IA** e feche o painel. A leitura mostra o objetivo e o motivo do movimento. A seta indica a direção e a cruz marca a posição sondada. Diante de uma ameaça, a linha adicional mostra o golpe, o tempo estimado até contato e a resposta. A aba **SIM** exporta as contagens de esquivas e recuperações de navegação junto das métricas de combate. [Cenários para avaliação e resultados](PLE-004.6B_REPORT.md)

## Seleção de golpes no Developer Lab — PLE-004.6A

Use a publicação Linux x64 autocontida a partir da raiz do repositório.

```bash
./artifacts/linux-ple004-6a/LivingEmerald.Game --developer-lab
```

Abra o painel com **F1**, escolha **Debug** e ligue **Estado e golpes da IA**. Feche o painel para avançar a batalha. A leitura do rival mostra o instante da última decisão, a escolha destacada e os quatro slots com pontuação e motivo. `DISTANTE` e `OBSTACULO` identificam ações que podem exigir aproximação. `SEM PP`, `RECARGA`, `IMUNE` e `SEM BENEFICIO` identificam alternativas descartadas. O botão **Desligar tudo** limpa a captura.

Para trocar o rival, escolha **Espécies → Duelo → Rival** e use **Aplicar e reiniciar**. Para observar os dois lados selecionando golpes automaticamente, execute um lote na aba **SIM** e exporte o JSON. A reprodução em lote para o comparativo encontra-se no [relatório da etapa](PLE-004.6A_REPORT.md).

## Configurações do jogo — PLE-004.5C

```powershell
& .\artifacts\windows-ple004-5c\LivingEmerald.Game.exe
```

No menu, abrir Configurações. As abas Áudio/Vídeo/Controles aceitam mouse ou setas/Enter; Up/Down/Tab percorrem o foco, Left/Right ajustam valores. As setas visuais nas linhas de volume/escala diminuem e aumentam pelo mouse. Aplicar efetiva e salva, Restaurar padrão modifica somente o rascunho, Voltar/Esc descarta edições. A janela só oferece escalas que cabem no monitor; a tela cheia preserva escala inteira/letterbox. A arena mantém F2 para som e F3/F4 para volume; atalhos alteram preferências ativas, mas só Aplicar salva permanentemente.

Preferências em `%LOCALAPPDATA%\Battle-Creatures\settings.json` no Windows; no Linux, LocalApplicationData normalmente corresponde a `$XDG_DATA_HOME` ou `~/.local/share`, com a mesma subpasta. Não confundir com `DeveloperLab/`. Arquivo inválido permanece intacto no carregamento e ganha cópia `.invalid-<id>.bak` antes de um salvamento explícito. Avisos aparecem na tela de configurações. Escala explícita `--scale` prevalece sobre vídeo salvo e inicia em janela; flags históricas de diagnóstico/Lab usam padrões isolados.

Para reproduzir a validação de navegação/vídeo sem tocar nas preferências pessoais:

```powershell
& .\artifacts\windows-ple004-5c\LivingEmerald.Game.exe --menu-review --capture D:\dev\Pokemon\docs\evidence\settings-novo\first.png --report D:\dev\Pokemon\docs\evidence\settings-novo\first.json
& .\artifacts\windows-ple004-5c\LivingEmerald.Game.exe --menu-review --capture D:\dev\Pokemon\docs\evidence\settings-novo\restart.png --report D:\dev\Pokemon\docs\evidence\settings-novo\restart.json
```

Esse diagnóstico usa somente `Battle-Creatures/settings.json` dentro da pasta de capture; o segundo processo carrega o que o primeiro salvou. Não reutilizar nomes de capturas já existentes. [Relatório e limitações](PLE-004.5C_REPORT.md).

## Seleção de personagem — PLE-004.5B

Publicação Windows autocontida atual (pacotes anteriores preservados):

```powershell
& .\artifacts\windows-ple004-5b\LivingEmerald.Game.exe
```

Iniciar jogo abre a seleção. Setas escolhem a criatura, Enter ou o botão Jogar confirma; mouse seleciona as linhas. Esc/Voltar cancela sem encerrar o menu. A arena começa com o personagem escolhido contra o rival padrão (Squirtle); Esc retorna ao menu para outra sessão. Não é necessário .NET instalado para executar o pacote autocontido; manter toda a pasta da publicação.

`--developer-lab` continua entrando diretamente na arena, com escolha livre de jogador/rival pelo Lab. Os modos históricos de diagnóstico também preservam acesso direto.

O diagnóstico existente foi ampliado, sem outro sistema de captura:

```powershell
& .\artifacts\windows-ple004-5b\LivingEmerald.Game.exe --menu-review --capture D:\dev\Pokemon\docs\evidence\selecao-nova\menu.png --report D:\dev\Pokemon\docs\evidence\selecao-nova\runtime.json
```

Usar pasta nova. Percorre configurações, cancelamento e quatro sessões (Treecko, Squirtle, Torchic, Mudkip), incluindo confronto espelhado. Salva seis capturas e o relatório de execução. [Entrega e validação manual](PLE-004.5B_REPORT.md).

## Menu principal e pilha de navegação — PLE-004.5A

Publicação Windows autocontida em `artifacts/windows-ple004-5a-ready`, preservando pacotes anteriores:

```powershell
& .\artifacts\windows-ple004-5a-ready\LivingEmerald.Game.exe
```

Sem flags, abre o menu. Setas/Enter ou mouse escolhem Iniciar jogo, Configurações provisórias e Sair. Esc volta do placeholder ou da arena ao menu; no menu raiz não há tela anterior. Iniciar jogo sempre cria o duelo padrão novo. Configurações é um overlay sobre o menu preservado, com sua atualização/entrada bloqueadas. Não há seleção de personagem, pausa ou configurações funcionais nesta etapa.

`--developer-lab` continua abrindo diretamente a arena com F1/engrenagem e as quatro espécies. Revisões, `--capture`, `--report`, `--smoke-seconds` e `--auto-demo` mantêm acesso direto e Esc para encerrar. O diagnóstico adicional abaixo percorre o fluxo normal sem entrada física, inclui retorno/reinício e salva somente duas capturas:

```powershell
& .\artifacts\windows-ple004-5a-ready\LivingEmerald.Game.exe --menu-review --capture D:\dev\Pokemon\docs\evidence\menu-review-novo\menu.png --report D:\dev\Pokemon\docs\evidence\menu-review-novo\runtime.json
```

Usar pasta nova. Arte: [contrato PNG e substituição sem recompilar](../assets/ui/menu/README.md). [Arquitetura da pilha](ARCHITECTURE.md) · [relatório](PLE-004.5A_REPORT.md).

## Versão jogável atual — PLE-004.4

Publicação Windows autocontida em `artifacts/windows-ple004-4`, preservando os pacotes anteriores:

```powershell
& .\artifacts\windows-ple004-4\LivingEmerald.Game.exe --developer-lab
```

O duelo inicial permanece Mudkip × Squirtle. F1/engrenagem → Espécies → seção Duelo → Jogador/Rival → Aplicar e reiniciar permite jogar com qualquer uma das quatro espécies, inclusive espelhos. Use as setas do seletor de seção/campo/valor. R reinicia a configuração ativa; Restaurar tudo no Lab só passa a valer após aplicar novamente. A seleção de espécies para edição dos atributos é distinta da seleção do participante do duelo. [Relatório e controles](PLE-004.4_REPORT.md).

Perfis pessoais anteriores de duas espécies são preservados. O carregamento recusa o catálogo incompatível; salvar também impede sua sobrescrita. Exportar cria um perfil novo com as quatro espécies. Arquivar/renomear o arquivo antigo é uma ação explícita do responsável, sem migração automática. Nenhuma seleção de adversário fora do Lab foi criada.

## Avaliação dos novos golpes — PLE-004.3

Após build Release, executar em uma pasta de evidência nova:

```powershell
& .\src\LivingEmerald.Game\bin\Release\net10.0\LivingEmerald.Game.exe --new-moves-review --capture D:\dev\Pokemon\docs\evidence\ple004-3-review\combat.png --report D:\dev\Pokemon\docs\evidence\ple004-3-review\runtime.json
.\scripts\Build-VfxContactSheets.ps1 -Evidence .\docs\evidence\ple004-3-review -Overview
```

São sete cenários reais, ~17,5 s, com Treecko/Torchic experimentais e alvo padrão Squirtle. O modo não altera species.json, não carrega/salva perfis pessoais e não cria um menu permanente. O mesmo VisualReview captura eventos, quadros e fases; o script existente gera somente duas folhas de resumo. F2/F3/F4 controlam áudio normalmente. [Resultados e limitações](PLE-004.3_REPORT.md).

Perfis anteriores com seis golpes ou sem `presentation` são incompatíveis com o catálogo ampliado: carregar apresenta erro e salvar não sobrescreve o arquivo antigo. Exporte os treze golpes para um novo arquivo e arquive/renomeie o perfil anterior explicitamente antes de substituir seu caminho. Novos metadados audiovisuais são configurados em moves.json; o Lab continua sendo editor de balanceamento, sem criação de registros ou gerenciamento de estilos.

## Diagnóstico isolado de recursos — PLE-004.2

Após o build Release normal, execute na raiz (pasta de evidência nova; arquivos existentes são preservados):

```powershell
& .\src\LivingEmerald.Game\bin\Release\net10.0\LivingEmerald.Game.exe --sprite-review --capture D:\dev\Pokemon\docs\evidence\ple004-2-review\resources.png --report D:\dev\Pokemon\docs\evidence\ple004-2-review\resources.json
```

O modo opt-in usa GraphicsDevice, SpriteSet, PointClamp e as mesmas âncoras do jogo, gera duas folhas por recurso (direções e quadros) e encerra. Não cria Battle, não carrega perfis pessoais nem altera o catálogo. O JSON registra também a validação dos sprites antigos. Em Linux, usar o executável do build e caminhos correspondentes. Não combina com outros modos de revisão ou Developer Lab. [Resultados e limites](PLE-004.2_REPORT.md).

## PLE-003.6D — Teste e perfis

As publicações atuais ficam em `artifacts/windows` e `artifacts/linux`. Mudkip e Squirtle iniciam com 100 HP. Abra o jogo com `--developer-lab` e pressione **F1**. Em **Espécies**, restaure os valores e clique em **Aplicar e reiniciar** para voltar ao catálogo canônico. Os cinco perfis do experimento continuam disponíveis em raízes separadas. [Como abrir os perfis](PLE-003.6C.3_REPORT.md#perfis-para-avaliação-manual).

Perfis antigos com `debuffMultiplier` ou sem categoria explícita são incompatíveis e permanecem preservados. Exporte os dados atuais para um novo arquivo; arquive/renomeie explicitamente o perfil antigo antes de substituir seu caminho. Não há conversão automática. O salvamento verifica o arquivo existente para impedir sobrescrita incompatível. [Relatório e controles](PLE-003.6B_REPORT.md).

Para compilar, use o **SDK .NET 10.0.302** ou um patch compatível com `global.json`. A solução usa `net10.0` e **MonoGame.Framework.DesktopGL 3.8.6.1**. Os mesmos projetos compilam para Windows x64 (`win-x64`) e Linux x64 (`linux-x64`).

Pacotes de teste fixados: Microsoft.NET.Test.Sdk 17.14.1, xUnit 2.9.3 e runner Visual Studio 3.1.4. Dependências transitivas e hashes estão nos `packages.lock.json`. DesktopGL traz SDL 2.32.10.2, OpenAL 1.24.3.4 e NVorbis 0.10.4 pelos pacotes MonoGame; não é preciso instalar SDL globalmente. Não se usa MGCB: PNGs são carregados diretamente, e fonte/terreno/VFX são primitivas originais.

Na raiz do repositório, em PowerShell ou Bash:

```text
dotnet restore LivingEmerald.sln --locked-mode
dotnet build LivingEmerald.sln -c Release --no-restore
dotnet test LivingEmerald.sln -c Release --no-build --no-restore
dotnet run --project src/LivingEmerald.Game -c Release --no-build
```

## Publicação autocontida

Gere os dois pacotes na raiz do repositório nos marcos de entrega. O runtime .NET acompanha cada publicação. Mantenha a pasta publicada inteira, incluindo as bibliotecas nativas, `assets/` e `CREDITS.md`. O Git ignora `artifacts/`. [Publicação autocontida no .NET](https://learn.microsoft.com/dotnet/core/deploying/#publish-as-self-contained)

```text
dotnet publish src/LivingEmerald.Game/LivingEmerald.Game.csproj -c Release -r win-x64 --self-contained true -p:RestoreLockedMode=true -o artifacts/windows
dotnet publish src/LivingEmerald.Game/LivingEmerald.Game.csproj -c Release -r linux-x64 --self-contained true -p:RestoreLockedMode=true -o artifacts/linux
```

### Executar no Windows x64

```powershell
& .\artifacts\windows\LivingEmerald.Game.exe
```

Para validar a inicialização e o encerramento em Windows nativo a partir da raiz do repositório:

```powershell
$game = Start-Process -FilePath .\artifacts\windows\LivingEmerald.Game.exe -ArgumentList '--smoke-seconds', '4', '--report', 'artifacts/windows-smoke.json' -WorkingDirectory (Get-Location).Path -Wait -PassThru
$game.ExitCode
Get-Content .\artifacts\windows-smoke.json
```

O diagnóstico deve retornar código 0 e registrar `cleanExit: true`.

Para habilitar a engrenagem do Developer Lab:

```powershell
& .\artifacts\windows\LivingEmerald.Game.exe --developer-lab
```

### Executar no Linux x64 e no Arch Linux

Use uma sessão gráfica X11 ou Wayland com suporte a OpenGL. No Arch, mantenha o driver gráfico da máquina instalado e o ambiente de áudio disponível. O pacote leva SDL, OpenAL e .NET. A sessão gráfica, o driver e as bibliotecas do sistema, como glibc e ICU, são fornecidos pela distribuição.

```bash
./artifacts/linux/LivingEmerald.Game
```

Para habilitar a engrenagem no Linux:

```bash
./artifacts/linux/LivingEmerald.Game --developer-lab
```

Clique na engrenagem ou pressione **F1** para abrir o painel. Use as setas do painel ou **Tab** e as setas do teclado para navegar. Na aba **Espécies**, use **Atributos** para editar valores e tipo primário, **Golpes equipados** para os quatro espaços e **Duelo** para selecionar jogador e rival. As setas no campo alternam as opções de catálogos. Os campos numéricos aceitam ponto ou vírgula decimal.

Na aba **Debug**, escolha as camadas pelo mouse ou por **Tab** e **Enter**. O seletor **Slot** usa os golpes equipados pelo jogador na batalha atual. As camadas ficam visíveis ao fechar o painel, inclusive após **R**, e podem ser limpas por **Desligar tudo**. A seleção vale durante a sessão.

Nos editores de golpes e espécies, salvar, carregar, restaurar e exportar operam sobre o rascunho da aba aberta. **Aplicar e reiniciar** valida e ativa os dois catálogos juntos. Ao abrir o jogo novamente, carregue os perfis desejados e aplique. **Restaurar tudo** em Espécies também restaura o duelo inicial.

Os perfis `moves-experiment.json` e `species-experiment.json` ficam em `%LOCALAPPDATA%\Battle-Creatures\DeveloperLab` no Windows e em `$XDG_DATA_HOME/Battle-Creatures/DeveloperLab` no Linux, normalmente `~/.local/share/Battle-Creatures/DeveloperLab`. **Exportar JSON** cria um arquivo novo no subdiretório `exports`. A edição dos assets canônicos passa por revisão do arquivo exportado.

Na aba **SIM**, escolha os dois combatentes, a quantidade de batalhas, a semente inicial e o limite em segundos. Use **Iniciar simulação** para executar com os catálogos ativos. O painel mantém a arena pausada durante o lote. **Cancelar simulação** ou **Esc** conserva os resultados das batalhas concluídas. **Exportar JSON** grava os dados da execução em `exports`. [Política de IA, sementes e métricas](PLE-003.3B.6_REPORT.md)

O argumento do laboratório é incompatível com `--vfx-review`, `--impact-review` e `--movement-review`, que conduzem batalhas de diagnóstico próprias.

Se a cópia do pacote perder a permissão de execução, restaure-a com `chmod +x artifacts/linux/LivingEmerald.Game`. Para um diagnóstico automatizado com uma janela gráfica, use:

```bash
mkdir -p artifacts/linux-diagnostics
./artifacts/linux/LivingEmerald.Game --auto-demo --smoke-seconds 15 \
  --capture artifacts/linux-diagnostics/replay.png \
  --report artifacts/linux-diagnostics/replay.json
```

## Integração arquitetural

A configuração anterior declarava apenas `win-x64`. O `Directory.Build.props` agora declara os dois RIDs e os lockfiles de Core, Game e Tests registram os dois grafos com as mesmas versões de pacotes. Foi preservado o carregamento compartilhado a partir de `AppContext.BaseDirectory` e `Path.Combine`. A revisão conferiu a grafia dos caminhos e as bibliotecas nativas trazidas pelo MonoGame para cada RID.

## Validação da manutenção multiplataforma

| Destino | Publicação autocontida | Execução |
| --- | --- | --- |
| Windows x64 | Gerada em `artifacts/windows`. Executável PE32+ x64 GUI, runtime, SDL, OpenAL, recursos e avisos conferidos. | Validação presencial da publicação anterior ao Developer Lab concluída e aprovada pelo responsável. |
| Linux x64 | Gerada em `artifacts/linux`. Executável ELF x64, runtime, SDL, OpenAL, recursos e avisos conferidos. | Diagnóstico offscreen executado no Arch. Validação presencial da publicação anterior ao Developer Lab concluída e aprovada pelo responsável. |

O restore em modo bloqueado e o build Release passaram. Os 138 testes passaram com o runner de console xUnit, pois o VSTest depende de um socket local indisponível no ambiente de validação. Ambas as publicações incluem os seis arquivos de licença e avisos de `assets/licenses/` e `CREDITS.md`. Os textos .NET para Windows e Linux são equivalentes após normalização dos finais de linha. [Créditos e licenças](CREDITS.md)

Para repetir o diagnóstico offscreen no Arch, prefixe o comando de diagnóstico com `SDL_VIDEODRIVER=offscreen LIBGL_ALWAYS_SOFTWARE=1`. O diagnóstico executado a partir de fora do repositório registrou 901 atualizações, 16 impactos, quatro PNGs e encerramento normal.

Os resultados da publicação mais recente estão no [relatório da PLE-003.6D](PLE-003.6D_REPORT.md).

## Diagnósticos históricos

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

Use Git, o SDK fixado em `global.json` e acesso ao NuGet no primeiro restore. Use os comandos de build e publicação acima após clonar o repositório.

```text
git clone https://github.com/PlayToSmilles/Battle-Creatures.git
cd Battle-Creatures
```

`Directory.Build.props` declara os dois RIDs para manter o grafo de dependências em restore, build, testes e publicação. Os arquivos `packages.lock.json` registram o grafo resolvido de cada projeto.

Não há gráfico externo obrigatório para baixar à parte. Os sprites mínimos, XML, créditos e licenças estão em assets; URLs fixadas e SHA-256 ficam em assets/provenance/imported-assets.json. Se algum arquivo se perder, restaurar apenas sua URL individual e conferir o hash, sem importar coleções completas. A reprodução técnica não concede permissão de redistribuir os sprites oficiais: consultar CREDITS.

SDK, Git e pacotes NuGet são os pré-requisitos externos. O runtime .NET entra na publicação autocontida. A auditoria também validou restore em cache NuGet isolado, sem cache HTTP global. A pesquisa não usada pelo runtime está documentada em ASSET_RESEARCH.md e research/effects-manifest.json; suas imagens não precisam ser obtidas para compilar ou executar.

A política de ignore mantém evidências, logs, bin/obj, artifacts, TestResults, backups e dados pessoais fora do índice. Os relatórios técnicos históricos continuam versionados. O commit de limpeza retirou as evidências do índice, e os 9.005 arquivos do commit inicial foram recuperados e verificados nesta cópia local. [Auditoria Git Hygiene](GIT_HYGIENE_REPORT.md)

Para recuperar as evidências históricas quando o commit estiver disponível localmente, sem reescrever o histórico:

```powershell
New-Item -ItemType Directory -Force artifacts | Out-Null
git archive --format=zip -o artifacts/historical-evidence.zip 8997ee7 -- docs/evidence
```

Gerar novos diagnósticos com os comandos anteriores em pasta nova. Um clone superficial do commit de limpeza precisará buscar o commit histórico para acessar as evidências antigas. git clone --depth 1 permite obter o tip sem evidências; um clone completo mantém todo o histórico anterior.
