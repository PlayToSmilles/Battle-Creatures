# Arquitetura

## Categoria de dano e atributos — PLE-003.6B

DamageCategory é independente de Element e MoveCategory. Damage consulta Fighter.Effective no impacto; StatEffect mantém estágio e um temporizador por atributo na coleção existente. Core centraliza limites, fatores e validação. HUD, Lab e diagnósticos leem essa fonte; CombatEvent transporta mudanças e expiração. Não há novo executor, sistema de movimento ou bus de eventos. O contrato rejeita multiplicadores legados e exportações do simulador usam FormatVersion 2. [Contrato e validação](PLE-003.6B_REPORT.md).

## Componentes

| Projeto/componente | Responsabilidade |
|---|---|
| `LivingEmerald.Core/Battle.cs` | Ordens, fases, contato, projéteis, eventos visuais e resultado |
| `AutonomousController.cs` | Espera, movimentação, aproximação, reposicionamento e esquiva |
| `Fighter.cs`, `CombatData.cs` | Atributos, HP, quatro espaços, PP, recargas, efeitos e definições |
| `PlayerControlMode.cs`, controle em `Battle` | Modo manual/autônomo, direção de entrada, mira e troca adiada |
| `WorldGeometry.cs` | Limites/obstáculos fornecidos pelo mundo, colisão e movimento contínuo |
| `AnimationClip.cs` | XML PMD, aliases CopyOf, duração e Hit/Rush/ReturnFrame |
| `LivingEmerald.Game/PrototypeGame.cs` | Composição da cena, entrada, loop MonoGame e diagnóstico opcional |
| `SpriteSet.cs` | Texturas originais, oito linhas de direção, âncoras de pés e offsets de cabeça/corpo |
| `BattlefieldView`, `CombatEffects`, `BattleHud`, `PixelCanvas` | Terreno, ordenação Y, VFX, HUD e primitivas/fonte bitmap |
| `LivingEmerald.Tests` | Testes sem janela/GPU; Core e timeline de apresentação referenciada pelo Game |

O núcleo usa `System.Numerics.Vector2` e bibliotecas padrão .NET. Game referencia MonoGame; testes também referenciam Game para testar sua timeline pura, sem criar GraphicsDevice. `assets/moves.json` separa definições dos três comportamentos reutilizáveis; não há classe por golpe.

O loop inicia em 60 updates/s. A simulação não aceita dt zero; a chamada inicial zero do MonoGame é ignorada na apresentação. Movimentos são normalizados, colisão de corpos usa círculos de raio 8 e obstáculos retangulares; deslocamentos grandes são subdivididos. Projéteis fazem varredura do segmento e param em obstáculos. A IA recebe apenas o estado público do combate atual; esquiva observa projéteis lançados.

Uma lista local de `CombatEvent` é drenada pela apresentação. São notificações de VFX, não um event bus global; partículas nunca alteram HP. As posições físicas e colisões não dependem das dimensões do spritesheet.

As imagens originais têm quadros horizontais e direções verticais S, SE, E, NE, N, NW, W, SW. Cada dimensão vem do XML e é validada contra a imagem. `Duration` vale 1/60s; o índice HitFrame determina o instante de liberação. A duração de execução é pelo menos a duração original do clip. RushFrame/ReturnFrame delimitam a janela da investida. Animações de repouso/movimento repetem; Faint termina no último quadro.

O pixel branco de cada `Shadow.png` ancora os pés por quadro; cabeça (preto) e centro (verde) vêm de `Offsets.png`. Todos os PNGs de offset são preservados, incluindo marcadores de mãos, ainda sem consumidor. A indicação de Mudkip e de efeitos usa a posição da cabeça. Não há espelhamento. A sombra desenhada é uma elipse simples na posição física, em vez das máscaras coloridas PMD.

Renderização em RenderTarget configurável, começando em 480×270; janela inicial em escala 3. Na composição final, escala inteira com PointClamp e letterbox. Os atores e obstáculos são ordenados pela posição dos pés em Y. O campo usa referência de 16×16, mas nenhum movimento é por tiles. `--width` e `--height` alteram a resolução lógica; a configuração experimental aceita no mínimo 480×270. Não há câmera de mundo ou estrutura de exploração antecipada.

Entrada: eventos buffered KeyDown/KeyUp e TextInput, com fallback de KeyboardState, unificados por update para evitar duplicar um comando. KeyDown de ação é filtrado enquanto a tecla permanece pressionada, evitando Tab repetido; o texto Tab normal não duplica seu KeyDown. WASD/setas fornecem um vetor, normalizado no Core. Toques de texto WASD também fornecem um passo, sem substituir o polling contínuo.

O mouse é convertido da área cliente para o RenderTarget lógico com a mesma escala inteira e offset de letterbox da apresentação. O Game envia somente a direção da mira a `Battle.SetManualAim`, sem referência a MonoGame no núcleo. `Order` copia essa direção; `TryStart` compartilha o mesmo executor com o autônomo, mas usa a direção capturada e dispensa aproximação no manual. A mira é independente da orientação de corrida: o movimento orienta o corpo e TryStart o vira para a mira capturada somente ao iniciar o golpe. `WorldGeometry.MoveFighter` aplica a mesma colisão a ambos os controladores.

`ToggleControl` aplica a troca livre ou guarda `PendingControlMode` até `Active` terminar, incluindo recuperação. Nenhuma nova entidade é criada na troca. A memória curta de bloqueio/saída fica no Fighter e é usada somente por AutonomousController. A sondagem de espaço usa WorldGeometry, sem grid ou grafo global.

Os modos de demonstração/diagnóstico apenas emitem ordens pela API normal e coletam resultados; não alteram atributos, dano ou HP. `--auto-demo` escolhe explicitamente o controle autônomo; a execução normal e R iniciam no manual.


## Apresentação dos ataques — PLE-003.1

`CombatEffects` continua sendo o consumidor local de `CombatEvent`. Os eventos agora trazem identidade do golpe/emissor, direção real, resultado (`pokemon`, `attribute`, `obstacle`, `expired`, `miss`, `range`) e, para tiros, a referência do projétil existente. São metadados; a ordem das operações de simulação permanece igual. `FinishFrame` remove as associações de tiros depois de consumir impactos/expirações.

`VisualEffects/EffectTimeline` guarda somente snapshots de valores e duração: até 96 efeitos transitórios e 20 marcas. Evicta o mais antigo ao atingir o limite. `EffectPainter` desenha essas composições originais; não escreve em Battle, Fighter ou Projectile. Projéteis decorativos adicionais não existem no Core. `Clear` esvazia timeline, associações e relógios de poeira.

`SpriteSet.CurrentAnchors` e `HitAnchors` expõem pé/cabeça/corpo do XML/PNG original. Lançamentos usam a cabeça do HitFrame mais 3 pixels na direção real como aproximação da boca; não existe marcador de boca nos recursos utilizados. Uma translação visual fixa acompanha cada projétil desde esse ponto: seu deslocamento continua exatamente o lógico, sem homing. Impactos em Pokémon usam corpo/cabeça do alvo; obstáculos/expirações usam a posição projetada do tiro. Tail Whip usa a região posterior do corpo, sem um marcador específico de cauda.

Marcas e poeira ficam sob os atores; projéteis e traços de investida participam da ordenação por Y dos atores/pedras; respingos, ondas e indicadores curtos são overlays. PointClamp, resolução e HUD foram preservados. A poeira exige investida em execução com velocidade real, portanto acompanha a janela RushFrame/ReturnFrame já controlada pelo Core. Não se estende a duração do golpe para sustentar VFX.

`Diagnostics/VisualReview` só é criado por `--vfx-review`: seleciona posições iniciais/seeds e emite entradas comuns para 20 cenários. Salva frames do RenderTarget real e eventos, sem substituir combate por animações pré-calculadas. A execução normal continua manual.

## Integração do feedback — PLE-003.2

`MoveDefinition.Impact` é a única fonte dos parâmetros. `Battle.ApplyHit` mede `HpLost` usando HP anterior/posterior e emite os dados no mesmo CombatEvent. Nenhuma apresentação recalcula dano. `Fighter` contém somente o estado físico de impulso; o avanço usa `WorldGeometry.Move` já existente. A restrição da componente voluntária oposta também é usada por `MoveFighter` e pelo executor de Tackle, sem duplicar colisões.

`Battle` controla `HitstopRemaining`, `PausedThisUpdate` e `AdvancedTime`. O update suspenso retorna antes de Tick/IA/ações/projéteis. O loop continua lendo entradas e desenhando. A apresentação congela os relógios corporais/projéteis com AdvancedTime, sem congelar bursts de impacto.

`CombatEffects` permanece a porta de entrada e responsável pelo reset de todos os VFX. Seu pequeno auxiliar puro `VisualEffects/ImpactFeedback` mantém flashes por alvo e um único tremor global, necessários porque não são partículas localizadas. Não acessa Battle/Fighter mutáveis, não tem event bus e não executa dano. A timeline existente continua gerindo números, partículas e marcas. `CombatViewport` apenas centraliza a transformação inversa da escala/letterbox/offset para a mira, testável sem GPU.

`SpriteSet` gera uma máscara branca uma vez por textura, copiando exclusivamente seu alfa. Sobrepõe a região atual ao sprite original com alfa parcial, preservando oito linhas, âncoras e animação. `Playback` é a fonte compartilhada do tempo/quadro para desenho, âncoras e diagnóstico; a regra não foi copiada para o teste visual.

A arena é desenhada com uma matriz de translação inteira e scissor; o HUD permanece em batch sem transformação. O retículo recebe a mesma transformação do mundo, após subtrair o offset na leitura do mouse, ficando estável sob o cursor. O offset é atualizado antes da leitura de entrada e permanece estável até o Draw daquele update; impactos novos começam seu tremor no próximo update. A grama base cobre pequenas faixas reveladas pelo deslocamento. O resultado mantém seu desenho e só aguarda os 220 ms iniciais do impacto final.

O mesmo `Diagnostics/VisualReview` foi estendido para `--impact-review`, reutilizando captura, cenários e logs. Nenhum sistema paralelo de simulação/captura foi criado. O cenário letal usa HP inicial 3, declarado no fixture; os demais usam os atributos normais. O cenário de mira usa uma posição sintética de cursor pela mesma transformação de entrada da execução normal, sem alegar teste físico do mouse.

## Integração do movimento por fase — PLE-003.3

Investigados os bloqueios em Battle.UpdateManual e AutonomousController.Think, o executor UpdateAction, Fighter/MoveDefinition e o resolvedor WorldGeometry. A alteração reutiliza esses pontos:

- MovementSettings é um pequeno record de valores no arquivo CombatData existente; MoveDefinition continua sendo a definição imutável do golpe e MoveData valida os três valores carregados.
- Fighter.MovementMultiplier resolve a fase atual. WorldGeometry.MoveFighter aplica esse fator uma única vez à velocidade voluntária e preserva Facing quando Active existe. NormalizeMovement, ConstrainMovement e Move continuam os mesmos resolvedores.
- UpdateManual traduz entrada durante Active sem trocar estado/fase. O bloco de reposicionamento livre da IA foi extraído localmente para Reposition e é chamado também durante Active quando permitido, sem duplicar decisões ou navegar por outro sistema.
- UpdateAction e MovePush conservam o deslocamento próprio e o impulso. Hitstop continua no começo de Battle.Update, antes de qualquer avanço.
- SpriteSet conserva os clips/metadados e evita Walk durante recuperação em movimento; CombatEffects ancora liberação na posição do evento. Demais VFX, flash, tremor, HUD e controles permanecem.
- VisualReview e os scripts de auditoria/folhas anteriores foram estendidos com --movement-review e -Movement; nenhum capturador paralelo foi criado.

Na PLE-003.3, os atributos de espécie e os quatro espaços iniciais ainda eram definidos em `Fighter` e `Battle`. Essa migração foi retomada na PLE-003.3B.4.

MoveDefinition/MovementSettings são records imutáveis; MoveSlot.Definition e Projectile.Move já retêm a definição usada pela ação/tiro. Não se adicionou hot reload ou mutação de definições. O Developer Lab futuro deverá decidir como aplicar edições validadas a próximas ações, preservando as referências das ações em curso, e exigir ação explícita para persistência. Não há editor, UI adicional, dependência ou sistema paralelo de configuração nesta etapa.

## Integração do Developer Lab — PLE-003.3B.2

O argumento `--developer-lab` instancia `DeveloperLabPanel` no Game. O painel desenha pelo `PixelCanvas`, usa a mesma escala inteira de `CombatViewport` e recebe os eventos de entrada antes do combate. A engrenagem e o painel usam coordenadas lógicas sem deslocamento de impacto. O retículo continua no mundo, compensado pelo shake.

O painel consome os frames de abertura, edição e fechamento antes dos relógios de simulação e apresentação. A entrada do jogo acompanha a soltura das teclas mantidas durante a transição. O catálogo original e os records reutilizados ficam em memória, assim como os textos do rascunho. `MoveData.ValidateCatalog` valida a leitura e a aplicação. A troca da batalha ocorre após construir a nova instância com a arena e os clips existentes e usa a limpeza de efeitos do reset. `R` reinicia a instância atual com o catálogo ativo. [Relatório da implementação](PLE-003.3B.2_REPORT.md)

Na PLE-003.3B.4, `SpeciesDefinition` reúne os dados compartilhados e `Fighter` conserva o estado de um combatente. Eventos mantêm os IDs de espécie dos diagnósticos e acrescentam IDs de combatante para roteamento de efeitos. O Game carrega um `SpriteSet` por espécie e mantém relógios de pose por combatente. [Relatório da migração](PLE-003.3B.4_REPORT.md)

Na PLE-003.3B.5, `BattleDebugView` observa posições, ações, velocidade e slots da batalha em curso. Os traços usam o mesmo passe e shake da arena. Os textos usam a resolução lógica da interface. `Battle` compartilha a consulta de colisão de projéteis entre as atualizações normais e a previsão com os combatentes nas posições atuais. [Relatório do diagnóstico](PLE-003.3B.5_REPORT.md)

Na PLE-003.3B.6, `BattleSimulation` roda novas instâncias de `Battle` sobre cópias dos dados ativos e agrega `CombatEvent`. O painel acompanha e cancela o lote em segundo plano. A seleção de golpes é ativada para os dois lados somente nessas instâncias, usando o mesmo `AutonomousController`. [Política, métricas e resultados](PLE-003.3B.6_REPORT.md)
