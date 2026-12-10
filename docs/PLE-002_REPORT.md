# PLE-002 — Controle manual, mira e navegação local

Data: 2026-12-10. PLE-001 aprovada pelo responsável. Implementação entregue para revisão, com a limitação de inspeção interativa descrita abaixo. Nenhum commit foi criado.

## Alterações

- Mudkip inicia em controle manual: WASD/setas para movimento contínuo e normalizado; 1–4 preservam os golpes anteriores.
- A pedido adicional do responsável, mouse guia a mira. A ordem copia a direção apontada antes do próximo tick; mudar o cursor não redireciona um ataque comprometido. Há uma mira discreta no campo, verde quando livre e dourada durante uma ação.
- Ajuste solicitado após a entrega: o corpo acompanha o movimento nas oito direções originais e só vira para a mira ao iniciar o ataque. Parado, mover o mouse não gira o corpo. A mira capturada e o bloqueio da ação permanecem; colisão continua independente do sprite.
- No manual não existe aproximação automática nem acerto garantido. Tackle investe na direção guardada; Water Gun/Mud-Slap lançam projéteis nessa direção. Growl mantém alcance e linha livre no HitFrame. Atirar fora de alcance ou contra obstáculos pode gastar PP e errar.
- Tab alterna para o comportamento autônomo existente. Durante uma ação, a troca aguarda inclusive a recuperação. Outro Tab cancela somente a troca agendada. Não altera PP, recargas, HP ou a investida em curso.
- Uma ordem autônoma ainda não iniciada é descartada ao entrar no manual, sem consumo de PP; evita disparo surpresa ao trocar o modo. R reinicia em manual.
- A IA ganhou memória de bloqueio e busca local de espaço, sem pathfinding global. Squirtle continua inteiramente autônomo.
- Interface preservada; apenas revisão do subtítulo, indicação de modo/atalhos/ação e retículo foram acrescentados.

HP, atributos, PP, recargas, tempos, categorias, dados dos golpes, arena, sprites, XML e VFX existentes foram preservados. Não foram adicionados Pokémon, golpes, áudio ou sistemas de exploração.

## Decisões técnicas

`Battle` mantém o modo atual, a troca pendente, entrada de movimento e mira. `Order` captura a direção no manual; `TryStart` e o executor de ataques continuam compartilhados pelos modos. Toda a lógica permanece no Core, sem MonoGame. O Game converte mouse da área cliente para coordenadas lógicas, respeitando escala inteira e letterbox, e envia apenas o vetor da mira.

`WorldGeometry.MoveFighter` centraliza a aplicação de colisão, velocidade e direção. A movimentação orienta o corpo; a mira só altera a orientação ao iniciar uma ação. O novo enum PlayerControlMode descreve somente os dois modos; não foi criada uma hierarquia de controladores, ECS ou dependência nova.

O problema da navegação anterior era a falta de memória: após uma tentativa de desvio, o frame seguinte voltava à intenção bloqueada. Agora há sondagem de 18 unidades, detecção persistente por 0,18 s, avaliação de oito direções a 32 unidades e manutenção da saída por 0,65 s. A avaliação considera limites, obstáculos e o outro corpo. Escolhas de golpes e tempos do rival permanecem intactos.

## Testes e compilação

**53 casos aprovados, zero falhas/ignorados.** Os 24 anteriores foram preservados; suas fixtures escolhem explicitamente o modo autônomo original, sem enfraquecer as asserções. Foram acrescentados 29 casos para movimento manual, diagonais, direção ao parar, frequências de update, colisão, ataques sem aproximação, bloqueio de fases, troca adiada, PP/recarga, reset, cantos/obstáculos e mira independente do movimento e do próximo tick. [Log](evidence/ple002/test-release.log), [TRX](evidence/ple002/tests/ple002.trx).

**Release: sucesso, zero erros e zero avisos.** [Build](evidence/ple002/build-release.log). **Publicação autocontida Windows x64: sucesso**, em `artifacts/windows`. [Publicação](evidence/ple002/publish-windows.log). Mesmas versões .NET 10.0.302 e MonoGame DesktopGL 3.8.6.1; nenhuma dependência nova ou alteração de componentes Windows.

## Validação no jogo e seus limites

A janela publicada foi aberta e inspecionada: cenário, sprites, HUD preservado, indicador manual/atalhos e ação atual. A captura `controls.opening.png` foi produzida pela execução; a inspeção da janela mostrou movimento manual e golpes recebidos. O diagnóstico [controls.json](evidence/ple002/controls.json) registra 3.193 frames, 843 frames com entrada manual, deslocamento de Mudkip de 535,35 unidades, WASD e golpes 1–3 recebidos. Essa sessão encerrou sem erro; o motivo gravado foi `window`, sem atribuir a saída a Escape pelo diagnóstico.

O responsável confirmou explicitamente no chat que WASD/setas, Tab e Esc funcionam no teclado físico. Essa é confirmação do responsável, distinta de um teste sintético. Registro em [physical-confirmation.json](evidence/ple002/physical-confirmation.json).

O modo autônomo foi executado no pacote publicado, sem entrada do jogador, por 2.101 frames/35 s: deslocamento de Mudkip 270,91 e Squirtle 152,29, 47 acertos e 1 erro, sem erros em stderr, encerramento normal. [auto.json](evidence/ple002/auto.json). Essa amostra não encontrou bloqueios persistentes (`enemyNavigationRecoveries=0`); a recuperação foi demonstrada pelos testes específicos de quatro cantos e obstáculo, não inferida desse replay.

Após a solicitação de mira pelo mouse, a nova versão foi compilada/publicada e aberta. A captura [mouse.opening.png](evidence/ple002/mouse.opening.png) foi inspecionada, confirmando renderização e o novo indicador de mouse. Nessa captura inicial, a mira não estava ativa no campo. Ao retomar a inspeção interativa, a ferramenta informou que **o responsável interrompeu Computer Use com Esc físico**. Nenhuma nova ação de UI foi realizada depois disso. Assim, a direção capturada, a ausência de homing e a separação entre mira e orientação estão validadas por testes de Core; **a inspeção visual interativa final do retículo e da trajetória guiada pelo mouse não foi concluída**. Não se declara essa verificação como aprovada.

## Arquivos modificados

- Core: `Battle.cs`, `Fighter.cs`, `WorldGeometry.cs`, `AutonomousController.cs`; novo `PlayerControlMode.cs`.
- Game: `PrototypeGame.cs`, `BattleHud.cs`, `BattlefieldView.cs`.
- Testes: fixtures de `CombatTests.cs`; novo `ManualControlTests.cs`. `AnimationTests.cs` preservado.
- Documentação: AGENTS, README, ARCHITECTURE, COMBAT, BUILD, ROADMAP; nota histórica no REPORT da PLE-001 e este relatório.
- Evidências da etapa em `docs/evidence/ple002/`; binários atualizados em `artifacts/windows`.

Snapshot dos fontes/documentos anteriores preservado fora do projeto; caminho exato em [baseline.json](evidence/ple002/baseline.json). Não foram alterados os arquivos de sprites, XML, créditos, definições JSON dos golpes ou efeitos existentes.

## Limitações e execução

Navegação local não garante uma rota global em labirintos ou obstáculos côncavos. O adversário ainda pode ser pressionado taticamente. Preparação, execução e recuperação bloqueiam o movimento livre; isso preserva a regra anterior e impede vantagens ao alternar. Mira sobre HUD/fora do campo conserva a última direção válida. O balanceamento e as demais simplificações da PLE-001 permanecem. Não há pausa, áudio ou salvamento.

```powershell
Set-Location D:\dev\Pokemon
& .\artifacts\windows\LivingEmerald.Game.exe
```

Mantenha a pasta inteira publicada. WASD/setas movem, mouse mira, 1–4 atacam, Tab alterna, R reinicia e Esc sai. Próximo passo é a revisão do responsável, incluindo a inspeção visual da mira pelo mouse; não avançar para exploração ou expansão de mundo.


## Ajuste de orientação após a revisão

Atendido o pedido de correr olhando para o movimento e virar para o mouse somente ao atacar. Os 53 testes passaram novamente, incluindo regressão de orientação durante corrida, repouso, início do ataque e retomada do movimento. Build Release sem erros/avisos e pacote Windows republicado. Evidências em `evidence/ple002/orientation-tests.log` e `tests/orientation.trx`. Não foi realizada nova inspeção visual neste ajuste.


## Validação do responsável — registrada na PLE-003.1

O pedido PLE-003.1 declara explicitamente: “A PLE-001 e a PLE-002 foram aprovadas pelo responsável, incluindo a validação visual e funcional da movimentação e da mira pelo mouse.” Essa confirmação posterior encerra a pendência de revisão da mira e da orientação descrita historicamente acima. A aprovação é do responsável; não é uma nova inspeção interativa atribuída ao agente. PLE-002 aprovada.
