# Combate do protótipo

Cada criatura tem quatro espaços de golpe. Mudkip equipa Tackle, Water Gun, Mud-Slap e Growl. Squirtle equipa Tackle, Water Gun, Bubble e Tail Whip. Treecko equipa Pound, Leafage, Quick Attack e Leer. Torchic equipa Scratch, Ember, Peck e Growl. A tabela abaixo registra os seis golpes da dupla inicial. [Catálogo canônico dos treze golpes](../assets/moves.json) · [Atributos das quatro espécies](../assets/species.json)

| Golpe | Execução | Tipo / potência | Alcance | Preparação / execução mínima / recuperação | Recarga | PP |
|---|---|---|---:|---|---:|---:|
| Tackle | Investida | Normal / 40 | 54 | 0,36 / 0,46 / 0,40 s | 2,2 s | 35 |
| Water Gun | Projétil | Água / 40 | 148 | 0,44 / 0,56 / 0,32 s | 2,6 s | 25 |
| Mud-Slap | Projétil | Terra / 20 | 116 | 0,40 / 0,56 / 0,32 s | 3,4 s | 10 |
| Growl | Atributo | Normal / Attack -1 por 7 s | 94 | 0,30 / 0,55 / 0,30 s | 5 s | 40 |
| Bubble | Projétil | Água / 40 | 156 | 0,52 / 0,56 / 0,36 s | 3,2 s | 30 |
| Tail Whip | Atributo | Normal / Defense -1 por 7 s | 90 | 0,34 / 0,55 / 0,32 s | 5 s | 30 |

Unidades de alcance/velocidade são pixels lógicos do mundo, não tiles. Execução real = maior valor entre execução mínima e duração XML da animação da espécie. Os corpos usam Attack/Shoot/Charge e o HitFrame original; não há duração de sprites idêntica assumida entre espécies.

## Controle manual e autônomo — PLE-002

O padrão é manual: WASD/setas movem continuamente, com velocidade diagonal normalizada, e o mouse define a mira. O corpo acompanha a direção do movimento nas oito direções originais. Mover o mouse não gira o Pokémon durante a corrida ou em repouso: ele vira para a mira somente ao iniciar um ataque. Ao terminar a ação, volta a olhar na direção do movimento quando retoma a corrida. Parar de andar conserva a última orientação. O cursor sobre HUD/letterbox ou exatamente nos pés não substitui a última mira válida. A mira desenhada é verde quando livre e dourada durante uma ação.

1–4 guardam a direção apontada **ao receber a ordem**, antes do próximo tick de simulação. Não há aproximação automática no manual, nem validação de distância do inimigo para começar: é possível gastar PP atirando no vazio ou numa parede. Preparação consome 1 PP e inicia a mesma recarga da PLE-001. Tackle investe nessa direção; tiros não seguem o adversário nem mudanças posteriores do cursor. Growl mantém seu pulso de atributo com alcance e linha livre no HitFrame, podendo errar se o rival estiver longe.

No autônomo, o personagem se aproxima até alcançar distância e linha livre para executar a ordem pendente e mira no rival ao começar a preparação. Em ambos os modos, novas ordens durante preparação, execução e recuperação são recusadas. A movimentação voluntária segue os multiplicadores por fase descritos ao final deste documento. Movimentos impostos pelo golpe, como a investida, continuam normalmente.

Tab troca o modo imediatamente quando livre e agenda a troca quando existe uma ação ativa, aguardando inclusive a recuperação. Outro Tab cancela apenas a troca agendada. A mudança não altera HP, PP, cooldown, fase ou direção de um golpe comprometido. Ao trocar enquanto ainda se aproximava por uma ordem autônoma não iniciada, essa ordem é descartada (sem PP gasto); evita um disparo surpresa ao entrar no manual. R restaura a batalha e o modo manual. Só existe uma ordem pendente, sem fila ilimitada.

Tackle avança a 230 unidades/s, colide fisicamente e causa dano uma única vez após o HitFrame, somente se os círculos estiverem em contato (tolerância de 1,5 unidades). Pode errar se o adversário sair da trajetória. Water Gun, Mud-Slap e Bubble usam projéteis de velocidade 150/115/88 e raios 3/4/6. Impactos usam segmento varrido; limites e obstáculos bloqueiam. Os três podem errar por movimento do alvo ou expirar por distância. Growl/Tail Whip verificam alcance e linha livre novamente no HitFrame e não causam dano direto.

Simplificações deliberadas:

- Mudkip e Squirtle são Água puro e têm 100 HP, ataque 65, defesa 58, ataque especial 62, defesa especial 60 e velocidade 44 px/s. Os atributos são provisórios e os 100 HP são o padrão inicial deste duelo. [Consolidação](PLE-003.6D_REPORT.md).
- Fórmula determinística baseada em nível de referência 12: `floor((((2*12/5 + 2) * potência * ataque/defesa / 50) + 2) * STAB * tipo)`, mínimo 1 para golpes ofensivos não imunes. Physical usa Attack/Defense efetivos e Special usa SpecialAttack/SpecialDefense efetivos. Golpes Status aplicam seus efeitos no contato válido. O STAB é ×1,5 e a tabela de 18 tipos aplica ×0,5 a Água contra Água.
- Mud-Slap reduz Accuracy em um estágio por 5 s em impactos elegíveis. Bubble tem 30% de chance de reduzir Speed em um estágio por 5 s em impactos elegíveis.
- Growl afeta apenas ataque físico; Tail Whip, defesa física. Estágios somam entre -2 e +2, com fatores 0,5; 2/3; 1; 1,5; 2. Reaplicação usa a maior duração, inclusive no limite; opostos cancelam, zero remove o efeito e expiração retorna a zero. HP fica fora do sistema.
- Charge pode ser interrompida pela transição de preparação para execução; os quadros exibidos mantêm suas durações. Hurt pode interromper repouso/movimento; uma ação comprometida continua até a recuperação, salvo derrota.
- Atingir zero HP encerra o combate; projéteis restantes são descartados. Não há cura, captura ou save. R recria as entidades e zera todas as condições da batalha.

Os estados explícitos da IA incluem espera, movimento, aproximação, reposicionamento, preparação, execução, recuperação, esquiva e derrota. Na arena, o rival avalia a utilidade dos golpes em intervalos de 1,05–1,70 s quando está livre. Em modo autônomo, o jogador continua dando as ordens, e o combatente se move sozinho. A defesa avalia projéteis visíveis e investidas comprometidas a cada 0,32 s. Quando uma passada comum é insuficiente e há uma direção viável, a IA tem 38% de chance de usar a mesma esquiva de Espaço, com 22 px, duração de 0,16 s e recarga de 0,8 s. O simulador usa as mesmas políticas dos dois lados. [Critérios de posicionamento e defesa](PLE-004.6B_REPORT.md)

O problema das bordas vinha da ausência de memória de bloqueio. A direção seguinte voltava ao mesmo objetivo mesmo após deslizar lateralmente. A navegação sonda 18 unidades, acumula bloqueio por 0,18 s e avalia oito saídas com deslocamento e espaço livre a 32 unidades, considerando paredes, obstáculos e o outro corpo. A direção de saída persiste por 0,65 s de movimentação antes de voltar à intenção normal. A navegação local usa os mesmos círculos, limites e colisões do combate.

A evitação local tem alcance limitado diante de obstáculos côncavos. O rival ainda pode ser pressionado por posicionamento tático. Os eventos de dano e as partículas são independentes. [Dívidas técnicas da v0.2.0](ARCHITECTURE.md#dívidas-técnicas-para-investigação-na-v030)


## VFX — PLE-003.1

Water Gun tem núcleo curto em três tons, gotas e respingo; Bubble tem esfera com brilho e duas bolhas satélites exclusivamente decorativas; Mud-Slap tem núcleo terroso, fragmentos e marcas de 1,8 s sem propriedades físicas. Tackle tem poeira nos pés e traços de velocidade somente durante movimento real da execução; seu contato só é desenhado após `hit`. Growl emite ondas violetas da cabeça, e Tail Whip um arco curto atrás do corpo. ATQ/DEF e setas para baixo aparecem apenas em `hit/attribute`, nunca só por preparar ou emitir uma onda.

Projéteis são lançados visualmente no mesmo update de sua criação, usando a direção lógica. Obstáculos recebem respingo; expiração recebe dissipação. Nenhum elemento decorativo tem colisão, dano ou efeito de terreno. Timings, alcance, velocidade, área de colisão e todos os números acima permanecem os da PLE-002. Consulte o relatório PLE-003.1 para evidências e limites da projeção visual.

## Impacto físico e feedback — PLE-003.2

| Golpe | Knockback | Hitstop nominal → updates 60 Hz | Flash | Shake nominal |
|---|---:|---|---:|---:|
| Tackle | 12 px | 50 ms → 3 | 100 ms | 1,5 px |
| Water Gun | 5 px | 17 ms → 1 | 80 ms | 0,5 px |
| Mud-Slap | 7 px | 33 ms → 2 | 90 ms | 1 px |
| Bubble | 3 px | 17 ms → 1 | 70 ms | 0 |
| Growl / Tail Whip | 0 | 0 | 0 | 0 |

Os quatro valores ficam em `impact` nas definições existentes. Os demais parâmetros permanecem idênticos. Configurações aceitam knockback 0–24 px, hitstop 0–100 ms, flash 0–200 ms e shake 0–3 px, finitos. O hitstop arredonda para o update de 60 Hz mais próximo; não há Sleep nem bloqueio de thread.

Após perda real de HP, o alvo recebe um impulso na direção real do projétil ou da investida. O percurso livre nominal dura 140 ms de simulação, com velocidade decrescente por uma curva quadrática de distância; obstáculos/corpos podem reduzir a distância percorrida. A mesma `WorldGeometry.Move` subdivide o deslocamento e impede atravessar pedras, limites e corpos. Um novo impacto substitui o impulso anterior; não soma velocidade ou duração em uma fila.

Durante o impulso, a componente da movimentação voluntária que se opõe à direção imposta é removida. Movimento perpendicular e a favor continuam possíveis pelas regras anteriores. Isso impede cancelar o impulso segurando a direção oposta, sem stun, troca de estado de ação ou interrupção de ataques. O executor da investida usa a mesma restrição local; ações comprometidas seguem preparação/execução/recuperação normalmente. A liberdade de movimento durante ataques não foi ampliada.

O impacto termina o update atômico que o confirmou e pausa os próximos N updates. Durante a pausa, o Core não avança tempo, movimento, projéteis, efeitos de atributos, ações, recargas ou IA; a apresentação usa `AdvancedTime=0` para congelar também os quadros corporais e os relógios dos tiros. VFX de impacto/flash continuam pelo tempo de apresentação. Múltiplos acertos no mesmo update aplicam cada dano uma única vez e usam o maior hitstop, sem somar pausas.

A entrada continua sendo capturada: uma ordem pendente preserva sua mira e só começa após a retomada; não há fila nova. Trocas de modo livres solicitadas durante hitstop também aguardam a retomada. Reset elimina a pausa e ambos os impulsos.

Flash, tremor e números exigem `HpLost > 0`. O número corresponde ao HP anterior menos o posterior, inclusive no golpe final, nunca à potência ou a dano acima do HP restante. Growl/Tail Whip não produzem efeitos físicos/flash/números. Derrota limpa impulsos e projéteis; nenhuma translação ou novo dano ocorre depois do fim. O painel de resultado existente aguarda 220 ms de apresentação para não encobrir o último impacto; o estado de batalha encerrada e sua mensagem não são adiados.

## Movimentação por fase — PLE-003.3

Esta seção substitui o bloqueio voluntário integral das etapas anteriores. A velocidade voluntária é `MoveSpeed × MovementMultiplier`: MoveSpeed já contém a lentidão temporária; o multiplicador de fase é aplicado uma única vez, em WorldGeometry.MoveFighter.

| Golpe | Preparação | Execução voluntária | Recuperação |
|---|---:|---:|---:|
| Tackle | 0 | 0; investida própria preservada | 0,5 |
| Water Gun | 0,5 | 0,35 | 1 |
| Mud-Slap | 0,6 | 0,5 | 1 |
| Growl | 1 | 1 | 1 |
| Bubble | 0,5 | 0,35 | 1 |
| Tail Whip | 0,75 | 0,5 | 1 |

Dados em `movement.preparation/execution/recovery` no mesmo moves.json; valores finitos entre 0 e 1. Uma investida não aceita execution voluntária diferente de zero. Definições antigas sem movement conservam o bloqueio durante a ação; fora de Active, o multiplicador é 1. Não existe seletor de movimento legado na produção.

Durante uma ação, estado e Aim permanecem comprometidos e Facing não é atualizado pelo deslocamento voluntário. O mouse pode apontar a próxima ordem sem redirecionar a atual. Não há Walk substituindo preparação/execução/recuperação: Charge e o clip do golpe continuam, e a recuperação conserva a pose Idle anterior (ou Hurt já existente). Após Active terminar, o próximo deslocamento livre volta a orientar o corpo e a usar velocidade normal. O primeiro update que recebe a ordem continua dedicado a iniciá-la; o movimento comprometido começa no update seguinte, como permite a quantização a 60 Hz.

A PLE-003.3 aplicava o movimento por fase às intenções de aproximação e órbita daquele período. Na PLE-004.6B, a intenção de posicionamento escolhida antes da ação pode continuar até expirar. Ambos os modos usam a velocidade efetiva e o multiplicador da fase. A escolha de golpe e a defesa aguardam o fim do compromisso.

Investida e impulso recebido usam a integração física anterior, sem multiplicador voluntário. A componente de entrada oposta ao knockback continua limitada. Hitstop retorna antes de qualquer movimento e congela fases/animações; a retomada usa o perfil da fase preservada. Dano, impacto, PP, recarga, alcance, velocidade e área de tiros não foram alterados. Mover-se pode mudar naturalmente se ataques posteriores acertam, sem alterar sua fórmula.

O tiro nasce da posição física atual no instante de HitFrame, com o mesmo offset lógico. Seu VFX usa a posição registrada no evento para a âncora visual, inclusive se um impulso mover o emissor depois naquele update. Após nascer, direção e trajetória do tiro são independentes do emissor. Growl/Tail Whip continuam verificando alcance e linha livre na aplicação, podendo acertar ou errar por causa do reposicionamento real.

