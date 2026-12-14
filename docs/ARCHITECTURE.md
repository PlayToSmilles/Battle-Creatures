# Arquitetura

## Política canônica da v0.2.0 — Creature Expansion

`BehaviorPreferences.For` é a fonte dos pesos dos quatro perfis. O Agressivo usa peso de efeitos 0,80, custo de aproximação 0,65 e custo de exposição 0,30. `MoveUtility` considera integralmente o benefício marginal da renovação saturada (×1,00). Scratch tem alcance de 54 px em `assets/moves.json`. Game, Developer Lab e simulador chegam à mesma política ao instanciar `Battle`. A exportação de simulação mantém o formato 7, com os perfis em `settings`. Os ensaios da PLE-004.7B são reproduzidos com a árvore histórica. [Relatório do marco](MILESTONE-002_REPORT.md) · [Resultados dos ensaios](PLE-004.7B_REPORT.md)

## Dívidas técnicas para investigação na v0.3.0

- **Contato das investidas.** A subdivisão do deslocamento e o limiar de contato podem deixar o atacante fora da tolerância no tick de validação. O caso foi observado com alvo parado nos eixos, inclusive a 54 px, alcance canônico de Scratch.
- **Resolução simultânea.** Em um tick com dois contatos letais, a ordem de processamento pode determinar o vencedor. O teste controlado de projéteis confirmou a troca do vencedor ao inverter a lista.
- **Assimetria espacial.** Em confrontos espelhados, posições iniciais, ordem de atualização e atribuição dos sorteios do RNG compartilhado podem mudar os resultados. Os controles históricos mediram a sensibilidade a cada condição.
- **Limitação da arena.** `Battle` e o ciclo de comandos, contatos e encerramento operam sobre dois combatentes. A integração com o mundo deverá investigar como adaptar o executor para múltiplas entidades.

A consolidação mantém o comportamento observado nesses quatro pontos. [Diagnóstico da PLE-004.7B](PLE-004.7B_REPORT.md) · [Planejamento](ROADMAP.md)

## Combinações e perfis comportamentais — PLE-004.6C

`MoveUtility` usa a mesma estimativa marginal de benefício para status e efeitos secundários. O valor de um efeito secundário é ponderado pela chance configurada e pela estimativa de contato. A avaliação considera estágios, expiração, PP, recarga e a janela de aproveitamento. Ao voltar a escolher um golpe, `AutonomousController` lê o estado resultante do combate. Uma ordem automática que entrou em alcance é reavaliada antes de comprometer o golpe, com a margem de troca da PLE-004.6B. O executor continua responsável por sorteios, contato e aplicação do efeito.

`BehaviorProfile` identifica uma de quatro preferências validadas. Cada instância de `Fighter` recebe seu perfil ao ser criada em `Battle`. Os pesos orientam o custo de aproximação, a exposição e o valor estimado dos efeitos. `ThreatAssessment` mantém a mesma percepção e a esquiva segue as regras compartilhadas com o manual. A espécie, o catálogo de golpes e os arquivos de configuração existentes conservam seus formatos.

O Lab guarda os perfis de duelo em um rascunho da sessão e aplica os dois ao recriar a batalha. A aba SIM guarda a seleção de cada inscrito em `SimulationSettings`, com alternância por semente e perfis junto das espécies inscritas. A exportação versão 7 inclui a dupla de perfis e contagens de efeitos por golpe. [Critérios e validação](PLE-004.6C_REPORT.md)

## Posicionamento e defesa autônomos — PLE-004.6B

`AutonomousController` conserva a seleção de golpes, a ordem e a cadência. `TacticalPosition` compara ficar e deslocar-se em direções locais com o mesmo `MoveUtility`, usando posições sondadas por `WorldGeometry`. Em movimento livre, a intenção de posicionamento é reavaliada a cada 0,28 s. A ordem criada pela IA pode mudar na próxima decisão de golpe quando houver ganho claro. Uma ordem explícita continua pertencendo ao jogador. Durante a ação comprometida, a translação já escolhida pode continuar até expirar, com o multiplicador da fase e a mira preservada.

`ThreatAssessment` estima contato a partir de projéteis vivos e da direção comprometida de investidas observáveis. A avaliação usa a varredura de projéteis do `Battle`, a janela de investida e as consultas de geometria existentes. Primeiro procura uma passada normal. Uma esquiva autorizada é executada pelo mesmo caminho de 22 px, 0,16 s e recarga de 0,8 s que atende a tecla Espaço. A reação usa apenas a geometria e os eventos já visíveis.

O Lab reaproveita a camada de IA para mostrar objetivo, direção, ameaça e decisão defensiva por combatente. `BattleSimulation` agrega esquivas pelo evento compartilhado e contabiliza contornos locais. [Critérios e validação](PLE-004.6B_REPORT.md)

## Seleção autônoma de golpes — PLE-004.6A

`AutonomousController` continua responsável pela cadência de decisão, pela ordem pendente e pela movimentação existente. Quando a seleção automática está habilitada e o combatente está livre, `MoveUtility` avalia os slots com o estado atual do duelo. Empates seguem a ordem dos slots. Aproximação e preparação continuam nos caminhos existentes de `AutonomousController` e `Battle.TryStart`.

`MoveUtility` usa `Damage.Calculate` para estimar dano e comparar estágios hipotéticos. `Battle` e a IA compartilham o cálculo da duração de execução e a consulta da linha necessária à preparação. O executor continua calculando dano e efeitos no contato real. Os relógios de `Fighter`, a geometria de `WorldGeometry` e o RNG da batalha continuam sendo as fontes do estado, colisões e sorteios da execução.

A camada **Estado e golpes da IA**, no Developer Lab, habilita uma fotografia da última decisão por combatente. `BattleDebugView` lê a fotografia; a seleção e o simulador continuam operando no Core. `BattleSimulation` usa o controlador em ambos os lados. Na arena, o rival escolhe os golpes e Tab preserva o modo em que o jogador dá ordens enquanto o movimento é autônomo. [Critérios e validação](PLE-004.6A_REPORT.md)

## Navegação da aplicação — PLE-004.5A/B/C

`Screens/GameScreen.cs` contém os identificadores das quatro telas, os nós imutáveis ScreenState e a pilha concreta ScreenNavigation. Não é um framework de cenas: não há interfaces de telas, factories, DI, bus ou dependência de navegação no Core. MainMenuScreen executa entrada/desenho do menu; CharacterSelectionScreen executa a seleção e SettingsScreen edita preferências. PrototypeGame coordena a pilha e o ciclo da arena, preservando Battle e Lab.

### Contrato da pilha

- **Push** mantém o estado inferior e chama entrada apenas do novo topo. Cobrir não é sair ou destruir. Configurações ou seleção de personagem são empilhadas sobre o menu.
- **Pop** chama saída do topo removido e retoma o mesmo nó inferior, sem nova entrada. A seleção do menu coberto é preservada; foco transitório de mouse é cancelado na retomada.
- **Replace** chama saída/remove somente o topo e entra no substituto. Esc da arena normal troca a arena por um menu novo.
- **Clear** encerra todos em ordem LIFO. Confirmar personagem usa Clear + Push(Arena), sem guardar menu ou batalha inferior para retomar.
- As quatro operações enfileiram solicitações. ApplyTransitions aplica uma fotografia da fila em pontos seguros do Update, antes de despachar ou ao consumir uma ação de navegação. Pedidos gerados por callbacks ficam para o próximo ponto; o frame de transição não executa combate. Draw e os componentes de tela não aplicam transições.
- As listas de desenho/atualização/entrada são snapshots somente de leitura. Comandos são entregues ao topo. Todos os quatro estados atuais bloqueiam entrada inferior, inclusive comandos não utilizados: não há fallthrough para combate.

| Estado | Atualização inferior | Desenho inferior | Entrada / saída |
|---|---|---|---|
| MainMenu | Bloqueada | Bloqueado | Menu novo reinicia sua seleção; sem Battle.Update, IA, projéteis, relógios, VFX ou reprodução de áudio. |
| Settings | Bloqueada | Continua: estado inferior, depois painel escurecido | Rascunho de preferências com áudio/vídeo/controles. Entrar não encerra o estado inferior; Voltar/Esc descarta edição e faz Pop. Aplicar permanece na tela. |
| CharacterSelection | Bloqueada | Bloqueado | Iniciar jogo faz Push. Entrada seleciona PlayerId canônico; Voltar/Esc faz Pop e preserva o menu. Confirmação valida ID e encerra os estados anteriores. |
| Arena | Bloqueada | Bloqueado | Entrada normal cria batalha com o personagem escolhido e EnemyId padrão por NewBattle/RestartBattle. Saída limpa efeitos/vozes, poses/entradas e usa Battle.Reset para encerrar o estado transitório. |

As políticas são fixas para estes quatro estados. Pausa/inventário/diálogos não foram implementados. Futuras políticas diferentes exigem uma etapa autorizada; não há propagação implícita de comandos ou simulação em estados cobertos.

### Recursos, entrada e descarte

PrototypeGame possui GraphicsDevice, SpriteBatch, RenderTarget, PixelCanvas, SpriteSets e CombatAudio. MainMenuScreen possui suas texturas, carregadas uma vez na execução normal. Cobrir/pop não as descarta. Shutdown ignora transições pendentes e encerra os estados; depois UnloadContent descarta menu, áudio e recursos compartilhados pelo proprietário.

O estado do menu não altera HP/PP/recargas. CharacterSelectionScreen lê diretamente SpeciesCatalog e as definições de golpes carregadas; não mantém tabelas de atributos ou recursos próprios. A lista usa quatro entradas por página, com setas circulares e controles de página pelo mouse quando necessário. SpriteSet.DrawPreview desenha um frame Idle estático sem alterar os relógios de combatentes. MainMenuScreen compartilha somente o desenho do fundo; seus recursos continuam sob sua propriedade.

A confirmação cria uma cópia imutável do catálogo com apenas PlayerId substituído, mantendo EnemyId e as definições canônicas. PrototypeGame guarda essa escolha somente para a sessão e usa o NewBattle existente. Voltar da arena descarta a escolha; nova seleção começa no PlayerId canônico. Não há escolha de rival, persistência ou edição de dados na tela. O Battle alocado no coordenador fica resetado e inativo fora da arena. Registros opt-in de diagnóstico não são salvamento de sessão.

O mouse usa CombatViewport.ScreenToLogical, sem outra fórmula de escala/letterbox. Setas/Enter e mouse operam o menu. Click exige pressionar e soltar no mesmo botão; foco perdido cancela o clique. Teclas mantidas na transição, inclusive movimento, Space, dígitos e comandos textuais, ficam bloqueadas até a soltura; filas são consumidas e o frame da troca retorna antes do combate. A navegação não usa os estados de Fighter/Battle.

Execução sem flags começa no menu. Lab, revisão de recursos/golpes/impacto/movimento, capture/report, smoke e auto-demo mantêm arena direta e Esc para sair. --developer-lab não é reconstruído como estado: continua ferramenta exclusiva da arena de desenvolvimento. --menu-review envia teclas normais ao mesmo fluxo, incluindo cancelamento, quatro escolhas e confronto espelhado, e captura menu/configurações/quatro seleções, sem mutação especial da simulação; é exceção explícita ao bypass de capture/report.

Limitações: PrototypeGame ainda coordena combate/diagnóstico anteriores. O título antigo no HUD da arena permanece legado. Arte externa: [contrato PNG](../assets/ui/menu/README.md). Relatórios [menu](PLE-004.5A_REPORT.md), [seleção](PLE-004.5B_REPORT.md) e [configurações](PLE-004.5C_REPORT.md).

### Preferências da aplicação — PLE-004.5C

PlayerSettings é o registro imutável validado das preferências ativas: áudio ligado, volume 70%, janela em escala 3 por padrão. PrototypeGame possui a única instância ativa e projeta seus valores em CombatAudio; F2/F3/F4 alteram esse mesmo registro na arena, em passos inteiros de 10%, sem salvamento automático. Reiniciar/trocar combate não redefine preferências. GameOptions mantém apenas argumentos de inicialização/diagnóstico, sem armazenar preferências ou parâmetros do Lab.

SettingsScreen é um componente concreto de entrada/apresentação, sem dependência do menu, Core, disco ou GraphicsDeviceManager. Open copia as preferências ativas para Draft. Aplicar chama o coordenador, que valida, aplica vídeo no Update antes do retorno do frame, atualiza o registro ativo/áudio e salva. Voltar/Esc não chama aplicação; restaurar padrões muda somente Draft. O mesmo componente poderá ser empilhado sobre outro estado mediante autorização futura; não há menu de pausa nesta etapa. Não possui recursos gráficos próprios para descarte.

A janela oferece escalas 1–4 apenas quando cabem nas dimensões atuais do monitor, reservando 32 pixels horizontais/64 verticais para decoração e área utilizável. A inicialização ajusta uma escala salva indisponível para a maior compatível abaixo da solicitada. Tela cheia usa HardwareModeSwitch=false e as dimensões atuais do display. RenderTarget lógico, PointClamp e CombatViewport permanecem os mesmos; não há alteração da resolução da simulação. Falha na aplicação tenta restaurar o modo anterior, com janela 1× como último recurso, e informa erro. Perda irrecuperável do dispositivo não pode garantir recuperação da renderização.

SettingsFile segue a convenção LocalApplicationData já usada pelo DeveloperLabFiles, em `Battle-Creatures/settings.json`, fora de `DeveloperLab/`. Leitura inválida/inacessível usa padrões e fornece aviso; não grava durante carregamento. Aplicar preserva um arquivo inválido em `settings.json.invalid-<id>.bak` antes de substituí-lo, usando arquivo temporário validado e troca no mesmo diretório. Falha de gravação informa que a mudança vale apenas na execução atual. JSON usa soundEnabled, volumePercent, fullscreen e windowScale; rejeita campos desconhecidos, incompletos e valores fora dos limites.

Argumentos explícitos de escala prevalecem sobre vídeo salvo, iniciando em janela e limitando a escala às opções utilizáveis; width/height continuam definindo a resolução lógica explicitamente solicitada. Lab/diagnósticos históricos ignoram preferências pessoais e não escrevem nelas. --menu-review usa exclusivamente uma pasta de preferências de teste ao lado de seu capture, permitindo validar persistência entre processos. Usar pasta nova para uma execução independente e outro nome de captura na mesma pasta para testar reinicialização.

## Origem gráfica de aliases — PLE-004.2

AnimationClip conserva Name lógico e ResourceName físico durante a resolução CopyOf existente. Os metadados de duração/Hit/Rush/Return são os da origem resolvida; o fallback histórico de HitTime não mudou. ResourceName é metadado de apresentação excluído dos JSONs históricos do simulador. SpriteSet resolve os três caminhos com ResourceName e mantém os clips por nome lógico, sem condições por espécie.

Validação de dimensões e leitura de âncoras foram extraídas localmente do construtor de SpriteSet para métodos usados pelo carregador e testes. DrawFrame é compartilhado com o diagnóstico opt-in SpriteResourceReview, sob Diagnostics; esse arquivo existe para gerar folhas sem cadastrar espécies nem instanciar combate. Não há editor permanente, formato novo, dependência gráfica no Core ou cache sob demanda. [Relatório](PLE-004.2_REPORT.md).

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
