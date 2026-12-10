# PLE-001 — Relatório técnico do protótipo MonoGame

Registro histórico: PLE-001 aprovada pelo responsável. A evolução atual está no [relatório PLE-002](PLE-002_REPORT.md); a pendência de Esc descrita neste histórico recebeu confirmação física do responsável na PLE-002.

Data: 2026-12-10. O planejamento anterior foi substituído pelo novo pedido. A entrega é um protótipo de combate, sem ROM, emulador, WSL ou engine Emerald.

## Limpeza e ambiente

Confirmado `D:\dev\Pokemon`. Foram inspecionados os arquivos existentes e reparse points; nenhum arquivo pessoal não relacionado ou link/junction foi encontrado. A revisão automática bloqueou o comando de remoção antes da execução. Foi escolhida uma alternativa reversível: cópia dos documentos próprios e arquivamento da árvore antiga em **`D:\dev\Pokemon-backups\before-monogame-20261210-130122`**, fora da pasta ativa. O backup inclui documentos/scripts e os repositórios antigos; não houve exclusão fora da pasta autorizada. Registro: [reset.json](evidence/reset.json).

Nenhuma ferramenta foi desinstalada e nenhum componente Windows foi alterado nesta reinicialização. O SDK .NET 10.0.302 e Git 2.54.0.windows.1 já existiam. NuGet restaurou as dependências dos projetos em seu cache normal; não foram instalados templates ou ferramentas globais. `global.json`, referências fixas e `packages.lock.json` registram as versões. [Ambiente .NET](evidence/dotnet-info.txt) e [dependências](evidence/dependencies.json).

## Implementação entregue

- C# `net10.0`, MonoGame DesktopGL 3.8.6.1, publicação autocontida `win-x64`.
- Campo de grama procedural com referência de tiles 16×16, limites físicos e duas pedras. Resolução configurável, escala inteira, PointClamp e ordenação por pés/Y.
- Mudkip e Squirtle com sprites reais; oito direções próprias e sete animações por espécie. XML, HitFrame/RushFrame/ReturnFrame, durações e âncoras de cada quadro são lidos dos recursos originais.
- Movimento contínuo normalizado, colisão de corpos independente do sprite, evitação local, IA e estados de preparação/execução/recuperação/esquiva/derrota.
- Mudkip só ataca por ordem; Squirtle escolhe ataques automaticamente. Uma ordem pendente, aproximação por alcance e recusas visíveis para ação em curso, recarga e falta de PP.
- Quatro golpes de cada espécie, compartilhando categorias de investida, projétil e atributo. Dano em contato/impacto, tiros sem homing, colisões, erros e efeitos temporários.
- HUD com nomes, HP, quatro golpes, PP e recargas; vitória/derrota e reset da batalha.

Regras e simplificações em [COMBAT.md](COMBAT.md), separação dos componentes em [ARCHITECTURE.md](ARCHITECTURE.md). Não foram criados ECS, plugins, containers DI ou sistemas de exploração.

## Compilação e testes

Build Release: **sucesso, zero erros e zero avisos**. [Log](evidence/build-release.log).

Publicação autocontida Windows x64: **sucesso**. Executável em `artifacts/windows/LivingEmerald.Game.exe`; manter a pasta completa. [Log](evidence/publish-windows.log), [SHA-256 do executável](evidence/published-exe.json).

**24 testes aprovados**, nenhum ignorado/falhou, executados sem MonoGame/renderização. [Log](evidence/test-release.log) e [TRX](evidence/tests/prototype.trx). Cobrem normalização diagonal, cálculo de dano, PP, recarga, alcance, ordens, contato/erro, projéteis/obstáculos, efeitos temporários, derrota, reset, colisão, movimentação autônoma e proibição de ataques não ordenados de Mudkip. Os recursos importados são verificados contra XML, dimensões de PNG, oito direções e durações.

O teste da geometria real do protótipo confirmou vitória de Mudkip por quatro prioridades de ordens normais, sem modificar atributos/HP: resultados finais de HP Mudkip/Squirtle `32/0`, `42/0`, `28/0` e `42/0`. [Saída da verificação](evidence/victory-strategies.log). Essa é evidência da simulação; a execução gráfica final também confirmou vitória, conforme abaixo.

## Execução e inspeção visual

O jogo foi executado nativamente neste Windows. A primeira inicialização expôs o update inicial de tempo zero do MonoGame; o caso foi corrigido e a execução repetida. Os primeiros envios muito curtos de teclas pela automação não eram capturados pelo polling; foram adicionados eventos de entrada buffered, unificados com o polling para evitar duplicação.

Capturas realmente inspecionadas:

- `demo.hit.png`: sprites reais, projétil, impacto/dano e HUD.
- Janela 1440×810: animações e movimentação autônoma, ataques de Squirtle e tela de derrota.
- `controls-tackle.png`, `controls-water.png`, `controls-mud.png`, `controls-growl.png`: teclas 1–4 recebidas, PP reduzido e recarga correspondente.
- `controls-result.png` e `controls-reset.png`: derrota seguida de R restaurando HP, PP e recargas. O diagnóstico `keyboard.json` registra os quatro slots e dois resets.
- Janela configurada em 640×360 lógico, escala 2: geometria e HUD adaptados, sprites, movimentação e projétil renderizados.

A sessão mista de demonstração executou 4.500 frames/75 s e terminou em derrota, com Mudkip 0 HP e Squirtle 24 HP, 65 acertos, 6 erros e uso dos quatro golpes. A instrumentação de desenho registrou as oito direções de ambas as espécies e todos os sete estados de animação de Mudkip. [Diagnóstico](evidence/demo.json). Não representa inspeção visual individual de cada quadro em todas as direções.

Uma sessão do pacote autocontido executou 6.000 frames/100 s e encerrou corretamente, com batalha concluída, 51 acertos e 2 erros; `published.json` guarda esse resultado. A sessão por teclado também foi fechada pelo X da janela e registrou `cleanExit=true`. A resolução alternativa foi executada durante 30 s (`resize.json`).

**Validação gráfica do pacote final:** execução autocontida de 4.800 frames/80 s, com ordens assim que disponíveis, terminou em **vitória de Mudkip, 42 HP contra 0 de Squirtle**, 48 acertos e 1 erro. O diagnóstico [final.json](evidence/final.json) registra a execução e o encerramento correto; `final-stderr.log` está vazio. A captura [final.finish.png](evidence/final.finish.png) foi aberta e inspecionada: mostra a tela de vitória e os valores de HP. O modo diagnóstico usa a API normal de ordens, sem alterar HP/atributos.

**Limite da verificação de Esc:** a tecla está implementada por eventos de teclado/texto e polling, mas o envio sintético de Escape nesta sessão não encerrou a janela; o teste acabou pelo temporizador (`escape.json`, `exitReason=smoke`). Não foi declarado sucesso visual dessa tecla. O fechamento pelo X e pelo temporizador foi confirmado. Convém conferir Esc com teclado físico na revisão.

## Recursos e licenças

Importados apenas os PNGs necessários a 0007/0258, seus XML e créditos, no commit `d7cc48410e8df57b904372170c11e2156671b4eb`. São 42 PNGs, sem variantes ou outras espécies; nenhum gráfico foi recortado ou espelhado. Manifesto com URLs e hashes em `assets/provenance/imported-assets.json`.

Os créditos originais identificam CHUNSOFT. A licença CC BY-NC publicada pela coleção não concede direitos sobre a propriedade intelectual Pokémon nem demonstra relicenciamento dos recursos oficiais. [CREDITS.md](CREDITS.md) preserva essa distinção e os termos das bibliotecas. Efeitos de Emerald foram investigados, mas não copiados; terreno/fonte/VFX são primitivas originais.

## Arquivos e limitações

Criados: solução `LivingEmerald.sln`; projetos Core, Game e Tests; arquivos C# modulares; `assets/moves.json`; recursos de duas espécies e proveniência/licenças; `global.json`, propriedades de build, lockfiles, `.gitignore` e `.gitattributes`; README, AGENTS e documentação em `docs/`. Artefatos compilados em `artifacts/` são ignorados no Git. Foi inicializado um novo repositório, **sem commits**.

Limitações reais: regras e estatísticas simplificadas, equilíbrio experimental, evitação local sem pathfinding global (pode haver pressão contra bordas), ausência de pausa/salvamento/áudio, sprites PMD em vez de sprites Emerald e apenas duas entidades. A batalha continua com a janela sem foco. A fonte bitmap limita-se ao conjunto ASCII usado pelo protótipo. Se os dois esgotarem todos os PP, não há Struggle: reiniciar com R. Nenhuma validação de desempenho em outras GPUs ou distribuição pública foi feita. A saída por Escape precisa da verificação física descrita acima.

## Executar e revisar

```powershell
Set-Location D:\dev\Pokemon
& .\artifacts\windows\LivingEmerald.Game.exe
```

Alternativa para desenvolvimento: `dotnet run --project src/LivingEmerald.Game -c Release`. Controles 1–4, R e Esc descritos no README. Não há dependência de WSL durante build ou execução. Aguardar revisão do responsável antes de qualquer exploração/expansão de mundo.
