# Referência de combate — Pokémon e Battle-Creatures

Referência de pesquisa da PLE-003.6A, consultada em **11/12/2026**. Separa fatos dos jogos originais, comportamento atual do protótipo e recomendações ainda sujeitas à aprovação. Não autoriza importar código, copiar a engine Emerald ou implementar regras futuras. Os resultados medidos no Core estão no [diagnóstico](PLE-003.6A_REPORT.md).

## 1. Três conceitos independentes

| Conceito | Responde a | Exemplos |
|---|---|---|
| Tipo elemental | Como STAB e efetividade se relacionam com os tipos das criaturas? | Normal, Water, Ground |
| Categoria de dano | Quais atributos entram na conta, ou não há dano direto? | Physical, Special, Status |
| Forma de execução | Como a ação acontece no espaço e no tempo? | Investida, projétil, efeito de atributo |

Em Emerald, a categoria ofensiva era determinada pelo tipo: Normal e Ground físicos; Water especial. A separação por golpe se consolidou na geração IV; golpes do mesmo tipo podem ter categorias diferentes. Logo, **ser projétil não implica ser especial**. [Categorias de dano — Bulbapedia](https://bulbapedia.bulbagarden.net/wiki/Damage_category).

Desde a PLE-003.6B, `MoveDefinition.Element` define tipo, `DamageCategory` define Physical/Special/Status e `MoveCategory` conserva PhysicalDash/Projectile/Attribute. `Damage.Calculate` escolhe os atributos efetivos pela categoria de dano no impacto. Projéteis físicos e especiais compartilham a mesma execução; Status não causa dano direto.

**Implementado na PLE-003.6B:** categoria de dano explícita e validada, independente da execução. Status não causa dano direto. A fonte dos atributos e dos multiplicadores permanece no Core. Não inferir categoria por aparência, animação ou trajetória; documentar a geração escolhida para cada definição.

## 2. Os seis golpes: Emerald e diferenças posteriores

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
- **Mud-Slap:** físico em II–III e especial desde IV; mantém potência 20 e redução de precisão. Seu efeito original não é lentidão. O protótipo conserva a adaptação de lentidão: Speed -1 (fator 2/3) por 3 s desde a PLE-003.6B. [Mud-Slap](https://pokemondb.net/move/mud-slap).
- **Bubble:** potência 20 até V e 40 desde VI nos jogos em que utilizável; redução de Speed tem chance de 10%. A referência também registra indisponibilidade em Sword/Shield e Scarlet/Violet. O protótipo mantém o golpe com potência 40, mas sem efeito secundário de Speed. [Bubble](https://pokemondb.net/move/bubble).
- **Growl:** reduz o ataque físico, não Special Attack; PP 40. Não deve ser convertido em redução de todo dano apenas para tornar seu efeito mais visível. [Growl](https://pokemondb.net/move/growl).
- **Tail Whip:** reduz a defesa física, não Special Defense; PP 30. [Tail Whip](https://pokemondb.net/move/tail-whip).

**Conclusão:** o catálogo atual é uma adaptação híbrida: potências modernas de Tackle/Bubble, entrega espacial própria e efeito diferente em Mud-Slap. Isso deve ser explícito, sem apresentar seus números como reprodução estrita de Emerald. A PLE-003.6B adotou a classificação moderna por golpe: Tackle Physical; Water Gun, Mud-Slap e Bubble Special; Growl e Tail Whip Status. Uma futura opção de fidelidade Emerald exigiria declarar Mud-Slap físico, mesmo como projétil.

## 3. Dano, STAB, tipos e arredondamento

Na série principal, Power, nível e a razão entre atributos efetivos formam o núcleo do dano. Physical consulta Attack/Defense; Special consulta Special Attack/Special Defense. Há fatores adicionais, incluindo STAB, efetividade, variação aleatória, críticos e condições de batalha. Em III, a variação usa um inteiro entre 85 e 100 dividido por 100; crítico ordinário é ×2. Gerações posteriores mudaram detalhes e, desde VI, o crítico ordinário é ×1,5. Não tratar uma fórmula resumida como uma reprodução de todas as regras e arredondamentos de uma geração. [Damage — Bulbapedia](https://bulbapedia.bulbagarden.net/wiki/Damage).

O trecho original de [cálculo base em pokemon.c](https://github.com/pret/pokeemerald/blob/6794a61d4d2d1efdc5a8002bd0fd05ac2a06f516/src/pokemon.c) usa operações inteiras e modificadores dos atributos antes do dano. Por exemplo, em nível 12, o termo inteiro de nível é 6; no nosso Core é 6,8 porque a divisão é float. O original também considera regras como Torrent em HP baixo; elas não existem no protótipo. Não houve cópia dessa implementação.

STAB ordinário é ×1,5 quando o tipo do golpe coincide com o atacante. Efetividade é independente: água contra água é ×0,5; água contra Ground é ×2. Em tipos duplos, as relações se combinam. [Tabela de tipos de II–V, incluindo Emerald](https://pokemondb.net/type/old) e [explicação de STAB/tipos](https://pokemondb.net/type).

O Core atual tem apenas uma resistência especial: Water contra Water, ×0,5; todas as outras relações são ×1. Só há um tipo por criatura. Assim, o caso atual Water×Water está correto, mas escolher Ground no Lab não cria a fraqueza original a Water. STAB e resistência juntos dão ×0,75 no duelo canônico de dois tipos Water.

**Recomendação pendente:** preservar a distinção STAB/efetividade e documentar a política de arredondamento. Antes de ampliar criaturas, completar ao menos as relações dos tipos suportados e representar imunidade sem aplicar mínimo de 1 a um ataque imune. Não adicionar variância, críticos, habilidades, clima ou itens nesta correção apenas por existirem no original. A fórmula determinística atual pode continuar como adaptação deliberada, desde que nível fixo e escala de HP sejam identificados.

## 4. Estágios, precisão e duração

No original, Attack, Defense, Special Attack, Special Defense e Speed acumulam estágios entre −6 e +6; HP não participa. Estágios são restaurados, por exemplo, na retirada do combatente: não são temporizadores individuais em segundos. Para atributos ordinários em III+, o fator é `(2+s)/2` para s≥0, ou `2/(2−s)` para s<0. O recorte −2…+2 corresponde a 0,5; 2/3; 1; 1,5; 2. [Stat modifier — Bulbapedia](https://bulbapedia.bulbagarden.net/wiki/Stat_modifier).

Precisão/evasão têm outra curva. Emerald combina estágio de precisão menos evasão, limita a diferença a −6…+6 e usa sua tabela: −2→60%, −1→75%, 0→100%, +1→133%, +2→166%. Desde V, a tabela é expressa pelas frações correspondentes de base 3, como 4/3 e 5/3; não usar a curva de Attack. [Tabela e diferenças entre gerações](https://bulbapedia.bulbagarden.net/wiki/Stat_modifier).

Desde a PLE-003.6B, `StatEffect` armazena estágio e segundos restantes nos cinco atributos ordinários. Accuracy, Evasion e chance secundária configurável continuam ausentes. Chance de contato decorre de mira, movimento, raio, alcance e obstáculos.

**Adaptação implementada:** limite experimental −2…+2, uma entrada e um temporizador por atributo, soma algébrica com saturação e sem dívida oculta. Reaplicação usa max(duração restante, nova duração), inclusive no limite. Efeitos opostos cancelam; estágio zero remove a entrada; expiração volta a zero. Hitstop e pausa do Lab congelam a duração; reinício limpa os efeitos. Isto é uma escolha para tempo real, não uma regra fiel de Emerald. Ver o [contrato implementado e validação](PLE-003.6B_REPORT.md).

## 5. Espécies: não confundir bases originais com estados do protótipo

| Espécie | HP | Attack | Defense | Sp. Attack | Sp. Defense | Speed | Fonte |
|---|---:|---:|---:|---:|---:|---:|---|
| Mudkip, bases originais | 50 | 70 | 50 | 50 | 50 | 40 | [Mudkip](https://pokemondb.net/pokedex/mudkip) |
| Squirtle, bases originais | 44 | 48 | 65 | 50 | 64 | 43 | [Squirtle](https://pokemondb.net/pokedex/squirtle) |
| Ambos no catálogo atual | 160 | 65 | 58 | 62 | 60 | 44 | assets/species.json |

Os valores originais são bases de espécie, não HP e atributos finais de qualquer nível. Os jogos também usam nível, IVs, EVs e natureza no cálculo dos estados. O catálogo atual contém valores diretos de combate e Speed em pixels por segundo, sem esse sistema de crescimento. Portanto, copiar a tabela original diretamente para o JSON não produziria por si só fidelidade. A escala de HP e o nível constante da fórmula precisam ser decididos antes de balancear espécies por números originais.

## 6. Transposição para tempo real

| Regra | Tratamento recomendado, sujeito à aprovação | Motivo |
|---|---|---|
| Tipos e categoria de dano | Preservar conceitos; separar de execução | Permitir projétil físico e status sem dano |
| Atributo base imutável | Preservar | Catálogo define base, estado define efeitos |
| Estágios | Adaptar para −2…+2 e duração em tempo de simulação | Limitar extremos e permitir expiração legível |
| Speed como ordem de turno | Descartar neste combate; usar velocidade voluntária | Não há escolha de ordem por turnos |
| Esquiva, knockback, investida | Preservar distâncias/forças próprias | Lentidão não deve alterar silenciosamente movimentos forçados |
| Precisão por sorteio após colisão | Não acrescentar por padrão | Um impacto visível que deixa de causar dano sem explicação prejudica a leitura espacial |
| Mud-Slap reduz Accuracy | Avaliar dispersão angular de projéteis | Tornar a perda de precisão visível no trajeto |
| Bubble reduz Speed | Avaliar estágio de movimento, chance/duração explícitas | Diferenciar função de Bubble e Water Gun |
| PP e recarga | Preservar mecanismos; calibrar juntos | Recursos por turno não equivalem a recursos por segundo |
| Variância, crítico, habilidades e outros multiplicadores | Adiar nesta etapa | São decisões adicionais de produto, não correções necessárias destes relatos |

Dispersão de Mud-Slap precisa ser amostrada uma única vez na ação, respeitando direção comprometida e colisão existente, sem homing. Mostrar um cone de imprecisão e registrar direção pretendida/real. O fator 75% de Accuracy original **não determina diretamente** um ângulo ou 75% de acertos: distância, raio e movimento alteram o resultado. Definir distribuição e largura por ensaios controlados, sem números arbitrários. Delimitar quais execuções participam; ondas de status não têm trajetória de projétil no modelo atual. Accuracy/Evasion, se acrescentadas, devem integrar o mesmo estado de atributos, com curva apropriada.

Para Bubble, comparar a referência de 10% ao acertar com uma alternativa deliberada mais previsível para tempo real, medindo tempo de controle e acerto real. Não transportar a chance isoladamente sem duração e frequência: muitos impactos por segundo alteram a utilidade. Usar o RNG determinístico do Core sob uma política documentada; sorteios adicionais podem mudar sequências históricas de IA e exigem novos baselines aprovados. Nenhuma dessas propostas foi implementada.

## 7. Critérios para ampliar o catálogo

Para cada novo golpe, registrar geração de referência, tipo, categoria de dano, execução, potência, PP, precisão original, efeito e chance, além das adaptações de alcance/tempo/movimento. Distinguir efeito primário de secundário. Categoria deve selecionar os atributos; execução deve selecionar a trajetória. Não criar uma classe por golpe.

Para cada criatura, distinguir bases de espécie, valores de combate adotados e estado temporário de cada combatente. HUD, laboratório e simulador devem consultar o mesmo cálculo efetivo do Core. Perfis experimentais e dados canônicos devem passar pela mesma validação. Esses critérios orientam propostas futuras e não substituem a autorização de implementação.
