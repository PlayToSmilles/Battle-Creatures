# Referência de combate — Pokémon e Battle-Creatures

## Espécies canônicas do protótipo — PLE-004.4

Os quatro registros usam valores diretos experimentais de combate, aprovados para a etapa; não são atributos oficiais calculados por nível. O catálogo único species.json mantém playerId 0258 e enemyId 0007. Os parâmetros dos treze golpes e os dois registros anteriores não mudaram.

| Espécie | Tipo | HP / ATK / DEF / SPA / SDF / Speed / raio | Golpes na ordem dos slots |
|---|---|---|---|
| Treecko 0252 | Grass | 100 / 55 / 48 / 72 / 58 / 56 / 8 | Pound, Leafage, Quick Attack, Leer |
| Torchic 0255 | Fire | 100 / 65 / 50 / 76 / 55 / 46 / 8 | Scratch, Ember, Peck, Growl |

Speed continua em pixels lógicos/s; raio é físico e independente do tamanho gráfico. Leafage continua Physical, apesar de Treecko ter SpecialAttack maior; Ember continua Special. A escolha de Grass/Fire não acrescenta características das evoluções ou habilidades passivas. Seleção livre de ambos os participantes é uma ferramenta do Developer Lab. A futura seleção do jogador comum escolherá apenas seu personagem, com adversário padrão nesta fase. [Validação da integração](PLE-004.4_REPORT.md).

## Expansão PLE-004.3 — referência moderna e adaptações aprovadas

Desde a PLE-004.3 o catálogo possui treze golpes, mantendo os seis da v0.1.0. A tabela abaixo adota os valores modernos descritos nas fontes, compatíveis com a categoria por golpe escolhida pelo projeto; não representa aprendizado por nível. Leafage foi introduzido na geração VII e é parte da seleção moderna de Treecko, não de Emerald.

| Golpe / fonte | Tipo / categoria moderna | Potência / PP de referência | Adaptação aprovada |
|---|---|---|---|
| [Pound](https://pokemondb.net/move/pound) | Normal / Physical | 40 / 35 | Investida compartilhada; parâmetros espaciais de Tackle. |
| [Leafage](https://pokemondb.net/move/leafage) | Grass / Physical | 40 / 40 | Um projétil físico, sem colisões/dano das partículas decorativas. |
| [Quick Attack](https://pokemondb.net/move/quick-attack) | Normal / Physical | 40 / 30 | Potência experimental **30**, preparo/recuperação menores; não há prioridade de turno. |
| [Leer](https://pokemondb.net/move/leer) | Normal / Status | — / 30 | Defense -1/7 s, alcance e linha livre no HitFrame; só um adversário nesta simulação. |
| [Scratch](https://pokemondb.net/move/scratch) | Normal / Physical | 40 / 35 | Investida compartilhada, apresentação de garras. |
| [Ember](https://pokemondb.net/move/ember) | Fire / Special | 40 / 25 | Projétil especial; a queimadura original de 10% está explicitamente omitida nesta versão provisória. |
| [Peck](https://pokemondb.net/move/peck) | Flying / Physical | 35 / 35 | Investida compartilhada e contato frontal. |

Fontes consultadas em 12/12/2026; PP são básicos. São usados os conceitos modernos, com referência de catálogo da geração IX, sem transportar regras de outros formatos como Z-Moves ou batalhas triplas. As páginas registram precisão 100 para esses golpes; no tempo real continuam valendo mira, trajetória, alcance, obstáculos e os mecanismos existentes de Accuracy, sem um sorteio adicional após contato. Os demais parâmetros experimentais e suas justificativas estão no [relatório PLE-004.3](PLE-004.3_REPORT.md).

Growl é reutilizado pela definição existente. Novos golpes não cadastram Treecko/Torchic no species.json nem alteram seus futuros atributos. Os testes/diagnósticos usam cópias experimentais isoladas dos valores neutros existentes. Leafage consulta Attack/Defense no impacto, mesmo usando Shoot; Ember consulta SpecialAttack/SpecialDefense. Não inferir categoria de dano pelo estilo visual ou pelo conjunto sonoro.

MoveDefinition acrescenta `presentation.visualStyle` e `presentation.soundSet`, transportados em CombatEvent sem interpretação pelo Core. O Game valida as referências e exige renderer de projétil existente, evitando tiros invisíveis. O estilo pode ser reutilizado por outro ID sem novo código. Exportação do simulador passa ao contrato 5 pela inclusão destes metadados; fórmula, ações, RNG e hashes históricos do combate permanecem preservados.

Referência de pesquisa da PLE-003.6A, consultada em **11/12/2026**. Separa fatos dos jogos originais, comportamento atual do protótipo e recomendações ainda sujeitas à aprovação. Não autoriza importar código, copiar a engine Emerald ou implementar regras futuras. Os resultados medidos no Core estão no [diagnóstico](PLE-003.6A_REPORT.md).

## 1. Três conceitos independentes

| Conceito | Responde a | Exemplos |
|---|---|---|
| Tipo elemental | Como STAB e efetividade se relacionam com os tipos das criaturas? | 18 tipos convencionais. Ex.: Normal, Water e Ground |
| Categoria de dano | Quais atributos entram na conta, ou não há dano direto? | Physical, Special, Status |
| Forma de execução | Como a ação acontece no espaço e no tempo? | Investida, projétil, efeito de atributo |

Em Emerald, a categoria ofensiva era determinada pelo tipo: Normal e Ground físicos; Water especial. A separação por golpe se consolidou na geração IV; golpes do mesmo tipo podem ter categorias diferentes. Logo, **ser projétil não implica ser especial**. [Categorias de dano — Bulbapedia](https://bulbapedia.bulbagarden.net/wiki/Damage_category).

Desde a PLE-003.6B, `MoveDefinition.Element` define tipo, `DamageCategory` define Physical/Special/Status e `MoveCategory` conserva PhysicalDash/Projectile/Attribute. `Damage.Calculate` escolhe os atributos efetivos pela categoria de dano no impacto. Projéteis físicos e especiais compartilham a mesma execução; Status não causa dano direto.

**Implementado na PLE-003.6B:** categoria de dano explícita e validada, independente da execução. Status não causa dano direto. A fonte dos atributos e dos multiplicadores permanece no Core. Não inferir categoria por aparência, animação ou trajetória; documentar a geração escolhida para cada definição.

## 2. Os seis golpes da v0.1.0: Emerald e diferenças posteriores

Valores de PP abaixo são os básicos, sem aumentos. Precisão se refere ao teste probabilístico original, não a uma garantia de colisão no tempo real. A tabela usa os registros de [battle_moves.h, revisão fixa 6794a61d](https://github.com/pret/pokeemerald/blob/6794a61d4d2d1efdc5a8002bd0fd05ac2a06f516/src/data/battle_moves.h), confrontados com as páginas individuais.

| Golpe | Emerald: tipo / categoria | Potência / PP / precisão | Efeito original relevante |
|---|---|---|---|
| Tackle | Normal / Physical | 35 / 35 / 95% | Dano, sem efeito secundário |
| Water Gun | Water / Special | 40 / 25 / 100% | Dano, sem efeito secundário |
| Mud-Slap | Ground / Physical | 20 / 10 / 100% | Ao acertar, redução de Accuracy em um estágio; efeito secundário 100% |
| Bubble | Water / Special | 20 / 30 / 100% | 10% de reduzir Speed em um estágio ao acertar |
| Growl | Normal / Status | — / 40 / 100% | Reduz Attack em um estágio |
| Tail Whip | Normal / Status | — / 30 / 100% | Reduz Defense em um estágio |

Growl e Tail Whip têm redução como efeito **primário**: o campo de chance secundária igual a zero no registro não significa chance zero de aplicar seu efeito. Na situação ordinária sem proteções especiais, aplicam a redução quando o golpe de status acerta. Os registros também diferenciam alvo selecionado e ambos os oponentes; isso não cria automaticamente área de efeito no nosso protótipo 1×1.

Mudanças e fontes por golpe:

- **Tackle:** potência 35 nas gerações I–IV, 50 em V–VI, 40 a partir de VII; precisão 95% em I–IV e 100% depois. O protótipo usa potência 40. [Pokémon Database: Tackle](https://pokemondb.net/move/tackle).
- **Water Gun:** potência 40, PP 25, categoria especial e ausência de efeito secundário são as referências relevantes. [Water Gun](https://pokemondb.net/move/water-gun).
- **Mud-Slap:** físico em II–III e especial desde IV; mantém potência 20 e redução de precisão. Seu efeito original não é lentidão. Na PLE-003.6C.1, substitui a lentidão por Accuracy -1 por 5 s em todo acerto elegível. [Mud-Slap](https://pokemondb.net/move/mud-slap).
- **Bubble:** potência 20 até V e 40 desde VI nos jogos em que utilizável; redução de Speed tem chance de 10%. A referência também registra indisponibilidade em Sword/Shield e Scarlet/Violet. O protótipo mantém potência 40 e aplica Speed -1 por 5 s em 30% dos acertos elegíveis. [Bubble](https://pokemondb.net/move/bubble).
- **Growl:** reduz o ataque físico, não Special Attack; PP 40. Não deve ser convertido em redução de todo dano apenas para tornar seu efeito mais visível. [Growl](https://pokemondb.net/move/growl).
- **Tail Whip:** reduz a defesa física, não Special Defense; PP 30. [Tail Whip](https://pokemondb.net/move/tail-whip).

**Conclusão:** o catálogo atual é uma adaptação híbrida: potências modernas de Tackle/Bubble, entrega espacial própria e efeitos de Mud-Slap e Bubble adaptados ao tempo real. Isso deve ser explícito, sem apresentar seus números como reprodução estrita de Emerald. A PLE-003.6B adotou a classificação moderna por golpe: Tackle Physical; Water Gun, Mud-Slap e Bubble Special; Growl e Tail Whip Status. Uma futura opção de fidelidade Emerald exigiria declarar Mud-Slap físico, mesmo como projétil.

## 3. Dano, STAB, tipos e arredondamento

Na série principal, Power, nível e a razão entre atributos efetivos formam o núcleo do dano. Physical consulta Attack/Defense; Special consulta Special Attack/Special Defense. Há fatores adicionais, incluindo STAB, efetividade, variação aleatória, críticos e condições de batalha. Em III, a variação usa um inteiro entre 85 e 100 dividido por 100; crítico ordinário é ×2. Gerações posteriores mudaram detalhes e, desde VI, o crítico ordinário é ×1,5. Não tratar uma fórmula resumida como uma reprodução de todas as regras e arredondamentos de uma geração. [Damage — Bulbapedia](https://bulbapedia.bulbagarden.net/wiki/Damage).

O trecho original de [cálculo base em pokemon.c](https://github.com/pret/pokeemerald/blob/6794a61d4d2d1efdc5a8002bd0fd05ac2a06f516/src/pokemon.c) usa operações inteiras e modificadores dos atributos antes do dano. Por exemplo, em nível 12, o termo inteiro de nível é 6; no nosso Core é 6,8 porque a divisão é float. O original também considera regras como Torrent em HP baixo; elas não existem no protótipo. Não houve cópia dessa implementação.

STAB ordinário é ×1,5 quando o tipo do golpe coincide com o atacante. Efetividade é independente: água contra água é ×0,5; água contra Ground é ×2. Em tipos duplos, as relações se combinam. [Tabela de tipos de II–V, incluindo Emerald](https://pokemondb.net/type/old) e [explicação de STAB/tipos](https://pokemondb.net/type).

Desde a PLE-003.6C.2, `ElementEffectiveness` usa a tabela convencional de 18 tipos da geração VI em diante. Cada relação é ×0, ×0,5, ×1 ou ×2. Os dois tipos defensivos são multiplicados. O STAB aplica ×1,5 uma vez quando qualquer tipo do atacante corresponde ao tipo do golpe. Mudkip e Squirtle continuam Water puro, com ×0,75 de STAB e efetividade combinados para golpes Water. [Tabela de tipos — Pokémon Database](https://pokemondb.net/type) · [Tabela da geração VI em diante — Bulbapedia](https://bulbapedia.bulbagarden.net/wiki/Type/Type_chart#Generation_VI_onward).

A fórmula do protótipo usa nível 12 e arredonda para baixo após os multiplicadores. Dano ofensivo não imune mantém mínimo 1. Imunidade retorna zero e registra contato com `Outcome = "immune"`. O choque não aplica perda de HP, knockback, hitstop ou efeito secundário. Golpes Status como Growl e Tail Whip continuam condicionados ao contato válido de sua execução. [Regras e validação](PLE-003.6C.2_REPORT.md).

## 4. Estágios, precisão e duração

No original, Attack, Defense, Special Attack, Special Defense e Speed acumulam estágios entre −6 e +6; HP não participa. Estágios são restaurados, por exemplo, na retirada do combatente: não são temporizadores individuais em segundos. Para atributos ordinários em III+, o fator é `(2+s)/2` para s≥0, ou `2/(2−s)` para s<0. O recorte −2…+2 corresponde a 0,5; 2/3; 1; 1,5; 2. [Stat modifier — Bulbapedia](https://bulbapedia.bulbagarden.net/wiki/Stat_modifier).

Precisão/evasão têm outra curva. Emerald combina estágio de precisão menos evasão, limita a diferença a −6…+6 e usa sua tabela: −2→60%, −1→75%, 0→100%, +1→133%, +2→166%. Desde V, a tabela é expressa pelas frações correspondentes de base 3, como 4/3 e 5/3; não usar a curva de Attack. [Tabela e diferenças entre gerações](https://bulbapedia.bulbagarden.net/wiki/Stat_modifier).

A PLE-003.6B usa `StatEffect` para estágios e duração dos cinco atributos ordinários. A PLE-003.6C.1 reutiliza esse estado para Accuracy. O contato continua dependendo de mira, movimento, raio, alcance e obstáculos. Evasion fica para uma etapa posterior.

**Adaptação implementada:** limite experimental −2…+2, uma entrada e um temporizador por atributo, soma algébrica com saturação e sem dívida oculta. Reaplicação usa max(duração restante, nova duração), inclusive no limite. Efeitos opostos cancelam; estágio zero remove a entrada; expiração volta a zero. Hitstop e pausa do Lab congelam a duração; reinício limpa os efeitos. Isto é uma escolha para tempo real, não uma regra fiel de Emerald. Ver o [contrato implementado e validação](PLE-003.6B_REPORT.md).

## 5. Espécies: não confundir bases originais com estados do protótipo

| Espécie | HP | Attack | Defense | Sp. Attack | Sp. Defense | Speed | Fonte |
|---|---:|---:|---:|---:|---:|---:|---|
| Mudkip, bases originais | 50 | 70 | 50 | 50 | 50 | 40 | [Mudkip](https://pokemondb.net/pokedex/mudkip) |
| Squirtle, bases originais | 44 | 48 | 65 | 50 | 64 | 43 | [Squirtle](https://pokemondb.net/pokedex/squirtle) |
| Ambos no catálogo atual | 100 | 65 | 58 | 62 | 60 | 44 | assets/species.json |

Os valores originais são bases de espécie, não HP e atributos finais de qualquer nível. Os jogos também usam nível, IVs, EVs e natureza no cálculo dos estados. O catálogo atual contém valores diretos de combate e Speed em pixels por segundo, sem esse sistema de crescimento. Portanto, copiar a tabela original diretamente para o JSON não produziria por si só fidelidade. Os 100 HP foram escolhidos como padrão inicial deste duelo após o [experimento de cinco escalas](PLE-003.6C.3_REPORT.md) e a validação visual do responsável. O valor se aplica a estas duas espécies. A consolidação preserva o nível de referência 12 da fórmula. Uma futura progressão por níveis e o balanceamento de outras espécies continuam pendentes. [Consolidação](PLE-003.6D_REPORT.md).

## 6. Transposição para tempo real

| Regra | Tratamento no protótipo ou proposta futura | Motivo |
|---|---|---|
| Tipos e categoria de dano | Preservar conceitos; separar de execução | Permitir projétil físico e status sem dano |
| Atributo base imutável | Preservar | Catálogo define base, estado define efeitos |
| Estágios | Adaptar para −2…+2 e duração em tempo de simulação | Limitar extremos e permitir expiração legível |
| Speed como ordem de turno | Descartar neste combate; usar velocidade voluntária | Não há escolha de ordem por turnos |
| Esquiva, knockback, investida | Preservar distâncias/forças próprias | Lentidão não deve alterar silenciosamente movimentos forçados |
| Precisão por sorteio após colisão | Não acrescentar por padrão | Um impacto visível que deixa de causar dano sem explicação prejudica a leitura espacial |
| Mud-Slap reduz Accuracy | Accuracy -1 por 5 s, chance de 100% | O cone da mira mostra o desvio possível dos projéteis |
| Bubble reduz Speed | Speed -1 por 5 s, chance de 30% | A lentidão segue o cálculo de movimento existente |
| PP e recarga | Preservar mecanismos; calibrar juntos | Recursos por turno não equivalem a recursos por segundo |
| Variância, crítico, habilidades e outros multiplicadores | Adiar nesta etapa | São decisões adicionais de produto, não correções necessárias destes relatos |

A precisão de projéteis é sorteada uniformemente quando a ação é comprometida. O ângulo adicional é zero nos estágios 0, +1 e +2, até ±10° no estágio -1 e até ±20° no -2. Estágios positivos compensam reduções conforme a soma existente. A configuração em **Golpes → Precisão global** vale para todos os projéteis, manuais e autônomos. Investidas, esquivas e ondas de status conservam a direção normal. O ângulo fica fixo até o disparo. A taxa de contato observada depende da geometria da arena e dos combatentes. [Política de sorteio e perfis](PLE-003.6C.1_REPORT.md).

Bubble usa 30% por impacto elegível nesta adaptação. Alterar chance e duração pode mudar o tempo efetivo de lentidão. O impacto mantém o dano normal e a interface mostra a mudança de Speed somente quando ela é aplicada. Os sorteios usam o RNG da batalha, de modo que novas amostras podem afetar a sequência posterior de decisões da IA.

## 7. Critérios para ampliar o catálogo

Para cada novo golpe, registrar geração de referência, tipo, categoria de dano, execução, potência, PP, precisão original, efeito e chance, além das adaptações de alcance/tempo/movimento. Distinguir efeito primário de secundário. Categoria deve selecionar os atributos; execução deve selecionar a trajetória. Não criar uma classe por golpe.

Para cada criatura, distinguir bases de espécie, valores de combate adotados e estado temporário de cada combatente. HUD, laboratório e simulador devem consultar o mesmo cálculo efetivo do Core. Perfis experimentais e dados canônicos devem passar pela mesma validação. Esses critérios orientam propostas futuras e não substituem a autorização de implementação.
