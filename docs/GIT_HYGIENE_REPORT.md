# Git Hygiene — auditoria do repositório

Auditoria de 10/12/2026, repositório PlayToSmilles/Battle-Creatures, com base em `8997ee7d373a083ce36698c6e91d98d013f9ee32`. O responsável aprovou a auditoria e a revisão visual da PLE-003.3. Esta manutenção foi preparada na branch local `Linux` para revisão.

## Aprovação final e conferência do índice

O commit existente `3a15d31` já retirou os 9.005 caminhos de `docs/evidence/` do índice e inclui as melhorias de ignore, documentação, licenças e procedência. Nesta cópia, `git rm -r --cached --dry-run -- docs/evidence/` retornou que o caminho não correspondia a arquivos no índice. A lista de retiradas de `3a15d31` corresponde exatamente à árvore de `docs/evidence/` no commit original, incluindo a contagem por extensão do inventário aprovado. Portanto, a autorização de retirada já está atendida neste índice.

Esta cópia local foi criada a partir do commit posterior à retirada e não continha as evidências. Os **9.005 arquivos** foram recuperados para `docs/evidence/` a partir de `8997ee7`. Cada arquivo foi conferido pelo identificador do blob do Git. São **149.456.755 bytes** na forma armazenada no Git. A medição de 150.430.457 bytes abaixo é a do checkout da auditoria original. A pasta está ignorada e o índice segue com **121 caminhos rastreados**, zero evidências e zero alterações preparadas.

O índice, a branch remota e o histórico ficaram intactos nesta manutenção. As próximas seções preservam as medições e os resultados históricos da auditoria.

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

Os objetos antigos continuam no histórico após o commit normal de limpeza. Um clone completo ainda baixa esse histórico. Um clone com `--depth 1` pode evitar esse download quando o tip já está limpo.

## Arquivos desnecessários rastreados

O inventário aprovado de `docs/evidence/` contém **9.005 caminhos**. São 8.845 PNGs, 73 JSONs de diagnóstico/API, 61 logs, 14 TRX, 10 TXT, um README de pesquisa e uma paleta de referência.

Foram encontrados 956 grupos de arquivos idênticos dentro das evidências: **1.631 cópias excedentes / 20.765.491 bytes (19,80 MiB)**. Essa contagem cobre duplicatas exatas, não frames apenas parecidos. Os maiores arquivos são sete review.json de aproximadamente 3,0–3,45 MB; não há arquivo individual acima de 10 MB.

Não foram encontrados executáveis, DLLs, PDBs, bin/obj/artifacts/TestResults rastreados. Os 257 arquivos de artifacts existentes localmente, somando 85.658.463 bytes, já estavam ignorados e foram preservados. Backups externos ao projeto não integram o índice.

A documentação técnica manual que estava no README de pesquisa dentro das evidências foi preservada em [ASSET_RESEARCH.md](ASSET_RESEARCH.md). Os dados essenciais de procedência das nove imagens e uma paleta foram consolidados em [effects-manifest.json](research/effects-manifest.json). As imagens de referência não integram o jogo. Nenhum arquivo local do projeto foi apagado ou movido.

A auditoria gravou a lista em `docs/evidence/git-hygiene/proposed-untrack.txt` no checkout original. Esse relatório gerado ficou fora do Git. Nesta cópia, o inventário exato pode ser reproduzido com `git ls-tree -r --name-only 8997ee7 -- docs/evidence/`.

### Comandos da limpeza aprovada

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

**PNG, JSON e XML continuam permitidos no Git.** A regra de `docs/evidence/` atua pelo caminho e mantém os recursos do jogo, projetos, lockfiles e documentação disponíveis para versionamento.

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

Os logs/resultados dessa validação histórica foram produzidos na cópia original e ficaram fora do Git. O resultado Windows acima corresponde ao candidato de auditoria anterior à manutenção multiplataforma.

Nenhum gráfico externo é obrigatório para baixar separadamente: os recursos mínimos e seus termos estão vendorizados. SDK .NET, Git e pacotes NuGet são os pré-requisitos externos. [BUILD](BUILD.md) documenta versões, comandos portáveis e restauração pontual por manifesto. Imagens de pesquisa e evidências não são necessárias para compilar, testar ou executar.

## Integração arquitetural

Investigados .gitignore/.gitattributes, índice/objetos Git, inventário, procedência/termos, csproj, Directory.Build.props, lockfiles e caminhos de conteúdo do jogo/testes. Planejamento: separar saídas locais de insumos, preservar documentação útil, validar o clone sem evidências e deixar a retirada do índice como proposta revisável.

Reutilizados o build compartilhado, o carregamento de assets, o glob de publicação, os manifestos e testes existentes. Nenhum sistema de configuração, downloader ou empacotador paralelo foi criado. Novos arquivos são documentação, metadados de pesquisa e avisos originais necessários à preservação/distribuição. A revisão confirmou ausência de mudanças de gameplay e de assets necessários capturados pelo ignore. Não houve refatoração geral ou início do Developer Lab.

Limites: o histórico continua pesado, regex não prova ausência absoluta de segredos, o SDK já estava instalado e a execução foi Windows x64. Permissões sobre gráficos oficiais seguem sem liberação geral para distribuição externa.

Na manutenção final, foram conferidos o grafo compartilhado em `Directory.Build.props`, os lockfiles de Core, Game e Tests, o apphost, os binários nativos de SDL e OpenAL, o glob de publicação e a resolução de caminhos por `AppContext.BaseDirectory`. Cada plataforma usa o mesmo projeto e os mesmos recursos. As versões de pacotes, o código de produção e os dados de combate foram preservados. A velocidade dos projéteis e o Developer Lab ficaram fora desta manutenção.

### Validação da manutenção final

- Restore em modo bloqueado e build Release aprovados. O runner de console xUnit executou os **138 testes** com zero falhas e zero ignorados. O VSTest está limitado pelo acesso a sockets locais neste ambiente.
- As duas publicações autocontidas foram geradas e verificadas. Cada uma contém os 61 arquivos de `assets/`, incluindo seis arquivos de licença ou avisos, além de `CREDITS.md`. Os caminhos e bytes conferem com os respectivos arquivos do repositório.
- Os hashes dos avisos .NET foram conferidos nos pacotes de runtime e host dos dois RIDs. A diferença é apenas LF/CRLF. As duas publicações usam os originais já versionados e o manifesto registra a procedência equivalente no pacote Linux. [Manifesto dos avisos .NET](../assets/provenance/dotnet-notices.json)
- O executável Windows foi inspecionado como PE32+ x64 para Windows GUI. As DLLs nativas e o runtime incluído também são x64. O responsável concluiu e aprovou a validação presencial da publicação Windows desta manutenção.
- O executável Linux ELF x64 rodou no Arch Linux com SDL offscreen e OpenGL Mesa por software. O diagnóstico registrou 901 atualizações, 16 impactos e encerramento normal. O responsável também concluiu e aprovou a validação presencial dessa publicação no Arch. [Comandos de execução e publicação](BUILD.md)

## Lista completa a conservar

Os 115 arquivos úteis originais e os seis acréscimos da auditoria formam os **121 caminhos** do índice atual. Eles incluem os relatórios, regras, projetos, lockfiles, dados e recursos necessários. As alterações da manutenção estão na árvore de trabalho para revisão, sem staging ou commit.

O índice contém **705.237 bytes**. Os mesmos 121 caminhos somam **714.047 bytes** na árvore de trabalho com as alterações desta manutenção. Esses totais excluem o histórico, as evidências e as publicações locais.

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
