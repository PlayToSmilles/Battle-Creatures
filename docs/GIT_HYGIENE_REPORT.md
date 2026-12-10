# Git Hygiene — auditoria do repositório

Auditoria de 10/12/2026, repositório PlayToSmilles/Battle-Creatures, main em 8997ee7d373a083ce36698c6e91d98d013f9ee32. A visibilidade permanece privada. A auditoria original foi entregue sem commit, push ou alteração do índice. Após a revisão, o responsável autorizou a publicação; o registro abaixo preserva as constatações originais. Não houve force push, reescrita de histórico ou alteração de jogabilidade.

## Execução autorizada após a auditoria

O responsável solicitou subir as mudanças para o GitHub. A entrega inclui a retirada dos 9.005 caminhos de docs/evidence exclusivamente do índice com git rm --cached, preservando as cópias locais, e os 121 arquivos úteis documentados ao final. O commit normal inclui ignore, documentação, metadados de build/lockfiles e avisos de licença revisados. O histórico anterior e a visibilidade privada são preservados. A validação descrita abaixo corresponde ao conteúdo de build entregue. As propostas e referências a alterações locais nas seções originais registram o estado anterior à autorização.

## Inventário e tamanho

Medição do snapshot inicial:

| Grupo | Arquivos rastreados | Bytes |
|---|---:|---:|
| docs/evidence | 9.005 | 150.430.457 |
| assets | 58 | 277.624 |
| src | 26 | 110.747 |
| tests | 9 | 65.993 |
| Documentação/relatórios em docs | 11 | 108.499 |
| scripts | 4 | 16.631 |
| Raiz: solução, configuração, AGENTS, README | 7 | 16.976 |
| **Total** | **9.120** | **151.026.927** |

Conteúdo rastreado: **144,03 MiB**. Evidências: **143,46 MiB**, cerca de 99,6% dos bytes. Sem evidências, a base original tem **115 arquivos / 596.470 bytes (0,57 MiB)**, antes dos pequenos documentos e avisos acrescentados nesta auditoria.

Git: **64,35 MiB em packs**; o diretório .git medido inicialmente ocupa **70.628.861 bytes (67,36 MiB)**, incluindo índice/logs/metadados locais. São medidas distintas do tamanho do checkout e não estimam o armazenamento interno do GitHub.

A proposta de retirada ainda não foi aplicada. Mesmo após um futuro commit normal de limpeza, os objetos antigos continuarão no histórico. Um clone completo ainda baixará esse histórico; não se promete reduzir imediatamente os packs. Um clone --depth 1 de um futuro tip limpo poderá ser menor, sem reescrever o remoto. Hoje o commit inicial ainda contém as evidências.

## Arquivos desnecessários rastreados

Propor a retirada de **docs/evidence/** exclusivamente do índice: **9.005 caminhos**, preservando integralmente os arquivos locais. Composição: 8.845 PNGs, 73 JSONs de diagnóstico/API, 61 logs, 14 TRX, 10 TXT, um README de pesquisa e uma paleta de referência.

Foram encontrados 956 grupos de arquivos idênticos dentro das evidências: **1.631 cópias excedentes / 20.765.491 bytes (19,80 MiB)**. Essa contagem cobre duplicatas exatas, não frames apenas parecidos. Os maiores arquivos são sete review.json de aproximadamente 3,0–3,45 MB; não há arquivo individual acima de 10 MB.

Não foram encontrados executáveis, DLLs, PDBs, bin/obj/artifacts/TestResults rastreados. Os 257 arquivos de artifacts existentes localmente, somando 85.658.463 bytes, já estavam ignorados e foram preservados. Backups externos ao projeto não integram o índice.

A documentação técnica manual que estava no README de pesquisa dentro das evidências foi preservada em [ASSET_RESEARCH.md](ASSET_RESEARCH.md). Os dados essenciais de procedência das nove imagens e uma paleta foram consolidados em [effects-manifest.json](research/effects-manifest.json). As imagens de referência não integram o jogo. Nenhum arquivo local do projeto foi apagado ou movido.

A lista exata dos 9.005 caminhos está no arquivo local docs/evidence/git-hygiene/proposed-untrack.txt. Ela é saída da auditoria e também deve permanecer ignorada, evitando versionar outro inventário gerado enorme.

### Comandos propostos, não executados

```powershell
# Revisar os caminhos antes de qualquer alteração do índice:
git rm -r --cached --dry-run -- docs/evidence/

# Somente após revisão/autorização da proposta:
git rm -r --cached -- docs/evidence/
```

--cached mantém os arquivos no disco. Não usar git rm sem essa opção, force ou limpeza de pastas locais. Não há commit/push automático nesta proposta. Os relatórios das etapas permanecem versionados; suas evidências continuam no arquivo local e no commit inicial, recuperáveis conforme BUILD.

## .gitignore atualizado localmente

Preservadas as seis regras anteriores: bin, obj, .vs, artifacts, TestResults e *.user. Acrescentados:

- docs/evidence; logs, TRX, binlog, dumps e pastas locais de logs/capturas/screenshots.
- Estado pessoal de IDE/OS: .suo, .rsuser, .userosscache, .sln.docstates, workspace/shelf do Rider, arquivos .local.json do VS Code e arquivos de OS.
- Pastas backup/backups, .bak, temporários, sobras de merge e arquivos terminados em ~.
- Dados locais de execução e caches: .local, local-data, saves e packages.
- Arquivos de ambiente e credenciais conhecidos, secrets/credentials e chaves privadas/certificados pessoais. Exemplos .env.example/.env.template são permitidos.

**PNG, JSON e XML não são ignorados globalmente.** Assets, projetos, lockfiles e documentação continuam permitidos. A política identifica exatamente os 9.005 arquivos antigos de evidências como rastreados que agora correspondem ao ignore. Ignorar não os remove automaticamente: o índice e o remoto continuam contendo esses arquivos até uma futura limpeza autorizada.

## Credenciais e informações locais

Varredura heurística dos **233 arquivos de texto rastreados**: padrões de tokens GitHub/serviços, chaves privadas, credenciais em URLs e atribuições típicas de segredos. **Nenhum padrão de credencial encontrado.** Nenhum nome de arquivo de chave/certificado pessoal, .env ou configuração pessoal da IDE foi encontrado no índice. Valores não foram reproduzidos no relatório ou nos resultados da varredura.

Foram encontrados caminhos absolutos locais em 53 arquivos: 47 nas evidências propostas para retirada e seis documentos históricos/build com exemplos de workspace. Esses exemplos não são credenciais ou dependências reais de compilação; foram preservados como contexto histórico. Os procedimentos novos em BUILD usam o diretório do clone e caminhos relativos. A identificação normal do autor continua no histórico Git, sem alteração.

A busca não é prova de ausência de todo segredo possível: não realiza análise forense de imagens nem detecção garantida de valores arbitrários/ofuscados. Os resultados detalhados ficam localmente em docs/evidence/git-hygiene, com categorias/caminhos e sem valores de segredos.

Git fsck --full encerrou sem erro de integridade. Há objetos dangling e quatro temporários de objetos (85,40 KiB) fora do versionamento. Nenhuma poda, limpeza manual de .git ou mudança do histórico foi realizada.

## Procedência e distribuição dos assets

**Runtime:** 42 PNGs, dois XMLs e dois créditos de Mudkip/Squirtle, fixados em SpriteCollab d7cc48410e8df57b904372170c11e2156671b4eb. Os 46 hashes SHA-256 conferem no clone limpo; .gitattributes preserva seus bytes. Os [créditos de Squirtle](https://raw.githubusercontent.com/PMDCollab/SpriteCollab/d7cc48410e8df57b904372170c11e2156671b4eb/sprite/0007/credits.txt) e [Mudkip](https://raw.githubusercontent.com/PMDCollab/SpriteCollab/d7cc48410e8df57b904372170c11e2156671b4eb/sprite/0258/credits.txt) identificam CHUNSOFT.

A coleção publica [CC BY-NC 4.0](https://raw.githubusercontent.com/PMDCollab/SpriteCollab/d7cc48410e8df57b904372170c11e2156671b4eb/LICENSE.md), com atribuição, preservação dos avisos e restrição não comercial para o material coberto. A [licença limita sua concessão aos direitos que o licenciante pode autorizar](https://creativecommons.org/licenses/by-nc/4.0/legalcode.en). Isso não comprova autorização dos titulares sobre sprites oficiais/Pokémon. Esta auditoria não libera sua distribuição pública/comercial; a visibilidade privada e os termos originais foram preservados.

**Pesquisa:** referências Emerald/RawAsset não integram o runtime. A documentação factual e o manifesto foram preservados sem carregar suas imagens no tip proposto. Não foi comprovada licença global de redistribuição para RawAsset. As dez URLs fixadas das referências foram consultadas e os hashes coincidiram. Retirá-las do tip não as elimina do histórico.

**Recursos próprios:** cenário, fonte bitmap e VFX são primitivas em código, mantidas com o fonte. Nenhuma textura própria necessária está escondida em docs/evidence. Não há licença global escolhida para o código próprio; nenhuma licença foi criada automaticamente nem estendida aos assets de terceiros.

**Software:** avisos originais de MonoGame (Ms-PL), SDL, OpenAL e NVorbis foram mantidos. OpenAL contém termos compostos, incluindo LGPL/BSD; não os substituir por uma licença genérica. Foi detectado que os avisos do runtime .NET existiam no pacote NuGet, mas não acompanhavam a publicação. Os LICENSE e THIRD-PARTY-NOTICES originais do runtime Windows x64 10.0.10 foram preservados em assets/licenses, com origem/hash em [dotnet-notices.json](../assets/provenance/dotnet-notices.json). O glob de conteúdo existente os inclui na publicação, confirmado por SHA-256. Esses termos abrangem o runtime, não o jogo ou os sprites. Atualizar os avisos quando a versão do componente mudar.

Consultar [CREDITS](CREDITS.md) e os termos integrais antes de redistribuir. Reproduzir tecnicamente o clone não equivale a permissão de distribuir todo o conteúdo.

## Reprodução em clone limpo

Foi criado um clone real do GitHub em diretório separado, sem copiar fontes/binários da árvore original. Checkout esparso deixou docs/evidence ausente, simulando a proposta sem alterar o índice principal. Aplicaram-se no clone somente os metadados locais de build/ignore e os avisos de software descritos aqui. Nenhum commit foi criado nele.

A primeira restauração estrita revelou **NU1004**: Core/Game tinham win-x64 no lockfile, mas os projetos não declaravam esse grafo de forma estável; testes tinham apenas net10.0. Um restore comum podia ajustar os lockfiles, porém restore --locked-mode não reproduzia o snapshot original.

**Correção local:** RuntimeIdentifiers=win-x64 no Directory.Build.props existente. O lockfile de testes recebeu o escopo Windows de SDL/OpenAL que já existia no Game. Nenhuma versão de pacote ou PackageReference foi alterada; Core/Game conservaram seus lockfiles. A entrega continua Windows x64, sem alteração de C# ou dados de jogo.

Validação do candidato sem evidências:

- Restore --locked-mode passou, inclusive com cache NuGet isolado, nuget.org e sem cache HTTP global.
- Build Release: zero erros/avisos.
- **138 testes aprovados**, zero falhas/ignorados.
- Publicação autocontida win-x64 passou com RestoreLockedMode=true.
- Executável gerado iniciou e encerrou em 241 frames/~4 s, código 0 e stderr vazio.
- Os 46 hashes de assets originais conferiram.
- Os dois avisos adicionais do runtime conferiram dentro da publicação por SHA-256.

Logs/resultados ficam em docs/evidence/git-hygiene e não devem ser versionados. O clone de validação permanece local. O remoto ainda não recebeu essas correções: esta é validação do candidato, não uma afirmação de que o commit publicado foi alterado.

Nenhum gráfico externo é obrigatório para baixar separadamente: os recursos mínimos e seus termos estão vendorizados. SDK .NET, Git e pacotes NuGet são os pré-requisitos externos. [BUILD](BUILD.md) documenta versões, comandos portáveis e restauração pontual por manifesto. Imagens de pesquisa e evidências não são necessárias para compilar, testar ou executar.

## Integração arquitetural

Investigados .gitignore/.gitattributes, índice/objetos Git, inventário, procedência/termos, csproj, Directory.Build.props, lockfiles e caminhos de conteúdo do jogo/testes. Planejamento: separar saídas locais de insumos, preservar documentação útil, validar o clone sem evidências e deixar a retirada do índice como proposta revisável.

Reutilizados o build compartilhado, o carregamento de assets, o glob de publicação, os manifestos e testes existentes. Nenhum sistema de configuração, downloader ou empacotador paralelo foi criado. Novos arquivos são documentação, metadados de pesquisa e avisos originais necessários à preservação/distribuição. A revisão confirmou ausência de mudanças de gameplay e de assets necessários capturados pelo ignore. Não houve refatoração geral ou início do Developer Lab.

Limites: o histórico continua pesado, regex não prova ausência absoluta de segredos, o SDK já estava instalado e a execução foi Windows x64. Permissões sobre gráficos oficiais seguem sem liberação geral para distribuição externa.

## Lista completa a conservar

Os 115 arquivos úteis originais permanecem. Somam-se seis arquivos pequenos: esta auditoria, a pesquisa técnica, seu manifesto e três arquivos de avisos/procedência do runtime. O candidato terá **121 caminhos**, cerca de **0,67 MiB** de arquivos de trabalho, depois da retirada proposta (incluindo os novos avisos/documentos). Todos os relatórios anteriores, AGENTS, projetos, lockfiles, dados e recursos necessários estão incluídos. Mudanças novas/modificadas continuam sem staging ou commit.

```text
.gitattributes
.gitignore
AGENTS.md
assets/licenses/dotnet-10.0.10-LICENSE.txt
assets/licenses/dotnet-10.0.10-THIRD-PARTY-NOTICES.txt
assets/licenses/MonoGame-LICENSE.txt
assets/licenses/NVorbis-LICENSE.txt
assets/licenses/OpenAL-LICENSE.txt
assets/licenses/SDL-LICENSE.txt
assets/moves.json
assets/provenance/0007-inventory.json
assets/provenance/0258-inventory.json
assets/provenance/credit_names.txt
assets/provenance/dotnet-notices.json
assets/provenance/emerald-effects-research.json
assets/provenance/imported-assets.json
assets/provenance/spritecollab-commit.txt
assets/provenance/SpriteCollab-LICENSE.md
assets/sprites/0007/AnimData.xml
assets/sprites/0007/Attack-Anim.png
assets/sprites/0007/Attack-Offsets.png
assets/sprites/0007/Attack-Shadow.png
assets/sprites/0007/Charge-Anim.png
assets/sprites/0007/Charge-Offsets.png
assets/sprites/0007/Charge-Shadow.png
assets/sprites/0007/credits.txt
assets/sprites/0007/Faint-Anim.png
assets/sprites/0007/Faint-Offsets.png
assets/sprites/0007/Faint-Shadow.png
assets/sprites/0007/Hurt-Anim.png
assets/sprites/0007/Hurt-Offsets.png
assets/sprites/0007/Hurt-Shadow.png
assets/sprites/0007/Idle-Anim.png
assets/sprites/0007/Idle-Offsets.png
assets/sprites/0007/Idle-Shadow.png
assets/sprites/0007/Shoot-Anim.png
assets/sprites/0007/Shoot-Offsets.png
assets/sprites/0007/Shoot-Shadow.png
assets/sprites/0007/Walk-Anim.png
assets/sprites/0007/Walk-Offsets.png
assets/sprites/0007/Walk-Shadow.png
assets/sprites/0258/AnimData.xml
assets/sprites/0258/Attack-Anim.png
assets/sprites/0258/Attack-Offsets.png
assets/sprites/0258/Attack-Shadow.png
assets/sprites/0258/Charge-Anim.png
assets/sprites/0258/Charge-Offsets.png
assets/sprites/0258/Charge-Shadow.png
assets/sprites/0258/credits.txt
assets/sprites/0258/Faint-Anim.png
assets/sprites/0258/Faint-Offsets.png
assets/sprites/0258/Faint-Shadow.png
assets/sprites/0258/Hurt-Anim.png
assets/sprites/0258/Hurt-Offsets.png
assets/sprites/0258/Hurt-Shadow.png
assets/sprites/0258/Idle-Anim.png
assets/sprites/0258/Idle-Offsets.png
assets/sprites/0258/Idle-Shadow.png
assets/sprites/0258/Shoot-Anim.png
assets/sprites/0258/Shoot-Offsets.png
assets/sprites/0258/Shoot-Shadow.png
assets/sprites/0258/Walk-Anim.png
assets/sprites/0258/Walk-Offsets.png
assets/sprites/0258/Walk-Shadow.png
Directory.Build.props
docs/ARCHITECTURE.md
docs/ASSET_RESEARCH.md
docs/BUILD.md
docs/COMBAT.md
docs/CREDITS.md
docs/GIT_HYGIENE_REPORT.md
docs/PLE-002_REPORT.md
docs/PLE-003.1_REPORT.md
docs/PLE-003.2_REPORT.md
docs/PLE-003.3_REPORT.md
docs/PROJECT_VISION.md
docs/REPORT.md
docs/research/effects-manifest.json
docs/ROADMAP.md
global.json
LivingEmerald.sln
README.md
scripts/Audit-ImpactImages.ps1
scripts/Audit-ImpactReview.ps1
scripts/Build-ImpactContactSheets.ps1
scripts/Build-VfxContactSheets.ps1
src/LivingEmerald.Core/AnimationClip.cs
src/LivingEmerald.Core/AssemblyInfo.cs
src/LivingEmerald.Core/AutonomousController.cs
src/LivingEmerald.Core/Battle.cs
src/LivingEmerald.Core/CombatData.cs
src/LivingEmerald.Core/Fighter.cs
src/LivingEmerald.Core/LivingEmerald.Core.csproj
src/LivingEmerald.Core/packages.lock.json
src/LivingEmerald.Core/PlayerControlMode.cs
src/LivingEmerald.Core/Projectile.cs
src/LivingEmerald.Core/WorldGeometry.cs
src/LivingEmerald.Game/app.manifest
src/LivingEmerald.Game/AssemblyInfo.cs
src/LivingEmerald.Game/BattlefieldView.cs
src/LivingEmerald.Game/BattleHud.cs
src/LivingEmerald.Game/CombatEffects.cs
src/LivingEmerald.Game/Diagnostics/VisualReview.cs
src/LivingEmerald.Game/LivingEmerald.Game.csproj
src/LivingEmerald.Game/packages.lock.json
src/LivingEmerald.Game/PixelCanvas.cs
src/LivingEmerald.Game/Program.cs
src/LivingEmerald.Game/PrototypeGame.cs
src/LivingEmerald.Game/SpriteSet.cs
src/LivingEmerald.Game/VisualEffects/EffectPainter.cs
src/LivingEmerald.Game/VisualEffects/EffectTimeline.cs
src/LivingEmerald.Game/VisualEffects/ImpactFeedback.cs
tests/LivingEmerald.Tests/AnimationTests.cs
tests/LivingEmerald.Tests/CombatTests.cs
tests/LivingEmerald.Tests/EffectsTests.cs
tests/LivingEmerald.Tests/ImpactTests.cs
tests/LivingEmerald.Tests/LivingEmerald.Tests.csproj
tests/LivingEmerald.Tests/ManualControlTests.cs
tests/LivingEmerald.Tests/MovementDuringAttackTests.cs
tests/LivingEmerald.Tests/packages.lock.json
tests/LivingEmerald.Tests/VisualRegressionTests.cs
```
