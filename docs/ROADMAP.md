# Roadmap

## PLE-001 — Protótipo para revisão

- [x] Auditar ferramentas Windows e selecionar C#/MonoGame/.NET estáveis.
- [x] Copiar documentos próprios para backup e arquivar a base antiga fora da pasta ativa.
- [x] Importar sprites reais somente de Mudkip e Squirtle, com XML, offsets, oito direções e créditos.
- [x] Criar campo experimental, colisões, movimento contínuo e ordenação Y.
- [x] Implementar movimentação autônoma e estados de IA.
- [x] Implementar três categorias e os golpes iniciais, HP/PP/recarga e efeitos temporários.
- [x] HUD, ordens 1–4, resultado e reset R.
- [x] Testes automatizados do núcleo e compilação Release.
- [x] Executar o jogo Windows e inspecionar capturas reais.
- [x] Aprovação do responsável para a PLE-001, registrada no pedido PLE-002.
- [x] Conferência física de WASD/setas, Tab e Esc, confirmada pelo responsável na PLE-002.

## PLE-002 — Controle e navegação

- [x] Controle manual padrão; movimento contínuo, normalizado e com colisões existentes.
- [x] Mira pelo mouse solicitada durante a etapa, com direção capturada na ordem e sem homing.
- [x] Tab preservando o autônomo e aguardando ações/recuperação, sem restaurar recursos.
- [x] Memória de bloqueio e busca simples de espaço na navegação local.
- [x] Atualizar somente as indicações de modo/atalhos/ação e acrescentar mira discreta.
- [x] Preservar os 24 testes da etapa anterior e adicionar testes de controle, mira, troca e navegação.
- [x] Build Release e publicação autocontida Windows x64.
- [x] Revisão visual e funcional da PLE-002, movimentação e mira pelo mouse aprovada pelo responsável no pedido PLE-003.1.

## PLE-003.1 — Efeitos visuais

- [x] Pesquisa seletiva de efeitos Emerald e PMD; composição original sem novos assets de runtime.
- [x] Water Gun, Bubble, Mud-Slap, Tackle, Growl e Tail Whip usando eventos reais e âncoras originais.
- [x] Limites, expiração, limpeza no reset e testes de não interferência na simulação.
- [x] Build Release, testes e sequências reais para revisão visual.
- [x] PLE-003.1 aprovada pelo responsável após testes visuais no executável publicado, conforme pedido PLE-003.2.

## PLE-003.2 — Impacto e feedback

- [x] Knockback progressivo com colisões e hitstop no Core, configurados por golpe.
- [x] Flash da silhueta, tremor inteiro só da arena e números do HP realmente perdido.
- [x] Reutilizar os eventos, VFX, geometria, sprites e renderização existentes.
- [x] Testes de impacto, reset, pausa/retomada, entrada, mira e não interferência visual.
- [x] PLE-003.2 aprovada pelo responsável após testes no executável, conforme pedido PLE-003.3.

## PLE-003.3 — Movimento durante ataques

- [x] Multiplicadores de preparação, execução e recuperação nos dados dos golpes.
- [x] Movimento manual/autônomo compartilhando colisão e preservando mira comprometida, investida, knockback e hitstop.
- [x] 138 testes, validação visual de 13 cenários e publicação Windows x64 para revisão.
- [x] Aprovação visual da PLE-003.3 pelo responsável.

## Git Hygiene e suporte multiplataforma

- [x] Aprovação final da auditoria e conferência dos 9.005 caminhos de evidências fora do índice.
- [x] Restore bloqueado, build Release, 138 testes e publicações autocontidas Windows x64 e Linux x64 com MonoGame DesktopGL compartilhado.
- [x] Execução automatizada do binário Linux no Arch em modo offscreen.
- [x] Validação presencial da publicação multiplataforma no Arch Linux e no Windows concluída e aprovada pelo responsável.

## PLE-003.3B — Developer Lab

- [x] **PLE-003.3B.1 — Investigação e planejamento**. Plano apresentado para aprovação. [Plano do Developer Lab](PLE-003.3B_PLAN.md)
- [x] Aprovação do responsável para implementar a PLE-003.3B.2.
- [x] **PLE-003.3B.2 — Painel e velocidade dos projéteis**. Piloto testado presencialmente e aprovado pelo responsável. [Relatório](PLE-003.3B.2_REPORT.md)
- [x] **PLE-003.3B.3 — Campos de golpes e persistência**. Testada presencialmente e aprovada pelo responsável. [Relatório](PLE-003.3B.3_REPORT.md)
- [x] **PLE-003.3B.4 — Dados de espécies**. Catálogo, atributos e golpes equipados no laboratório, seleção independente do duelo e perfil local. [Relatório para revisão](PLE-003.3B.4_REPORT.md)
- [x] **PLE-003.3B.5 — Diagnóstico visual**. Camadas independentes da arena e leitura do estado de combate. Testada visualmente e aprovada pelo responsável. [Relatório](PLE-003.3B.5_REPORT.md)
- [x] **PLE-003.3B.6 — Simulação em lote**. Executor sem renderização, métricas por combatente, espécie e golpe e exportação reproduzível em JSON. [Relatório para revisão](PLE-003.3B.6_REPORT.md)

## PLE-003.4 — Esquiva manual direcional

- [x] Space com direção capturada, 22 px / 0,16 s, recarga de 0,8 s e nenhuma invulnerabilidade.
- [x] Reutilizar geometria, estados, entrada e poeira existentes; bloquear ataques durante a esquiva e interromper por knockback.
- [x] Preservar hitstop, pausa/reinício do Developer Lab e comportamento autônomo; indicação de disponibilidade no HUD.
- [x] Build Release, 230 testes aprovados e publicação autocontida Windows x64. [Relatório](PLE-003.4_REPORT.md)
- [x] Aprovação técnica e visual do responsável, registrada no pedido PLE-003.5.

## PLE-003.5 — Áudio e efeitos sonoros provisórios

- [x] Treze WAVs originais sintetizados offline, com script reproduzível que preserva arquivos existentes por padrão.
- [x] Consumo de CombatEvent no Game, arquivos externos substituíveis, limite de vozes e tolerância a falhas de áudio.
- [x] Mute/volume por F2/F3/F4, disponíveis durante a pausa do Developer Lab, sem áudio nas simulações em lote.
- [x] Build Release, 258 testes aprovados e publicação autocontida Windows x64. [Relatório e substituição dos sons](PLE-003.5_REPORT.md)
- [x] Aprovação técnica, visual e auditiva do responsável, registrada no pedido PLE-003.6A.

## PLE-003.6 — Atributos e dano

- [x] **PLE-003.6A — Investigação e planejamento**, aprovada no pedido PLE-003.6B. [Diagnóstico](PLE-003.6A_REPORT.md) e [referência permanente](COMBAT_REFERENCE.md).
- [x] **PLE-003.6B — Categoria de dano e estágios**: categorias independentes, estágios limitados, HUD/Lab e proteção de perfis antigos; 286 testes e publicação Windows Release. [Relatório](PLE-003.6B_REPORT.md).
- [x] Validação manual e aprovação da PLE-003.6B pelo responsável, registradas no pedido da PLE-003.6C.1.
- [x] **PLE-003.6C.1 — Precisão e efeitos secundários**. Accuracy de projéteis, efeito de Mud-Slap, chance de lentidão de Bubble e edição no Lab. Aprovada técnica e visualmente pelo responsável. [Relatório](PLE-003.6C.1_REPORT.md).
- [x] **PLE-003.6C.2 — Efetividade elemental**. Tabela de 18 tipos, tipos duplos, STAB e imunidades de dano. Aprovada técnica e visualmente pelo responsável. [Relatório](PLE-003.6C.2_REPORT.md).
- [x] **PLE-003.6C.3 — Balanceamento experimental**. Cinco lotes de HP e perfis isolados. O responsável validou visualmente os resultados e autorizou a adoção de 100 HP. [Relatório](PLE-003.6C.3_REPORT.md).
- [x] **PLE-003.6D — Consolidação do balanceamento inicial**. Mudkip e Squirtle com 100 HP canônicos e publicações Windows/Linux. Aprovada visualmente pelo responsável. [Relatório](PLE-003.6D_REPORT.md).

## MILESTONE-001 — Combat Foundation v0.1.0

- [x] Fase inicial de combate encerrada pelo responsável após a aprovação visual da PLE-003.6D.
- [x] Consolidação e tag interna `v0.1.0` autorizadas pelo responsável e registradas no Git local. [Changelog](../CHANGELOG.md)
- [x] Marco enviado ao GitHub e integrado à main com os dois históricos preservados. Visibilidade privada confirmada na PLE-004.2.

## v0.2.0 — Creature Expansion

- [x] Integração de v0.1.0 à main e criação de develop/v0.2.0 a partir de `dec25eeec9486c4ecb82bda6124c9ec227eed82d`, com 350 testes aprovados. Tag e milestone preservadas.
- [x] **PLE-004.1 — Investigação arquitetural** concluída; [plano para aprovação](PLE-004.1_PLAN.md). Nenhuma criatura, golpe ou recurso novo implementado/importado.
- [x] Aprovação da investigação PLE-004.1 e autorização do pipeline gráfico no pedido PLE-004.2. Conjuntos de golpes e demais adaptações continuam sujeitos à etapa própria.
- [x] **PLE-004.2 — Pipeline gráfico e aliases:** nomes lógicos/origem física, validação e importação mínima de 43 arquivos; 375 testes aprovados e quatro folhas de contato. [Relatório](PLE-004.2_REPORT.md).
- [x] Aprovação da PLE-004.2 confirmada pelo responsável no MILESTONE-002.
- [x] Aprovação técnica da PLE-004.2, registrada no pedido PLE-004.3.
- [x] **PLE-004.3 — Novos golpes e generalização audiovisual:** treze definições, estilos/conjuntos sonoros reutilizáveis, sete WAVs novos e diagnóstico isolado com clips reais; 401 testes aprovados. [Relatório](PLE-004.3_REPORT.md).
- [x] Aprovação da PLE-004.3 confirmada pelo responsável no MILESTONE-002.
- [x] Aprovação técnica da PLE-004.3, registrada no pedido PLE-004.4.
- [x] **PLE-004.4 — Cadastro de Treecko e Torchic:** quatro espécies no catálogo único, seleção pelo Lab, proteção de perfis antigos e publicação Windows jogável; 442 testes e 32 duelos curtos cobrindo os 16 pares. [Relatório](PLE-004.4_REPORT.md).
- [x] Aprovação da PLE-004.4 confirmada pelo responsável no MILESTONE-002.
- [x] Aprovação técnica da PLE-004.4 registrada no pedido PLE-004.5A.

### Direção do projeto e etapas posteriores

Battle-Creatures é planejado como **RPG de mundo aberto com combate em tempo real**. A arena atual é provisória, destinada ao desenvolvimento e à validação do combate. Ela não define um produto de luta baseado em seleção de adversários. Esta atualização altera somente o planejamento: menus não fazem parte da PLE-004.3.

Após concluir os novos golpes e cadastrar Treecko/Torchic:

**PLE-004.5A — Menu principal e navegação (aprovada visualmente)**

- [x] Tela inicial, Iniciar jogo, Configurações provisórias com Voltar e Sair.
- [x] Pilha pequena com Push/Pop/Replace/Clear e ciclos explícitos; Core e Lab preservados.
- [x] Navegação por teclado/mouse, arte original externa substituível e publicação Windows para revisão. [Relatório](PLE-004.5A_REPORT.md).
- [x] Aprovação visual do responsável registrada no pedido PLE-004.5B.

**PLE-004.5B — Seleção de personagem (aprovada visualmente)**

- [x] Lista, atributos, tipos, golpes e prévias das criaturas pelo catálogo existente; escolher somente o personagem controlado pelo jogador.
- [x] Push da seleção, Pop ao cancelar e Clear + Push da arena com a espécie escolhida e o EnemyId canônico; sessões independentes, incluindo espécies iguais.
- [x] Manter a seleção livre de adversários exclusivamente no Developer Lab, sem seleção de oponente para o jogador comum.
- [x] Componente concreto de seleção no Game, sem novo catálogo/carregador/construtor ou criação de personagem.
- [x] 469 testes aprovados, diagnóstico nativo com quatro sessões e publicação Windows. [Relatório](PLE-004.5B_REPORT.md).
- [x] Aprovação visual da seleção registrada no pedido PLE-004.5C.

**PLE-004.5C — Configurações (aprovada)**

- [x] Áudio ativado/desativado, volume em passos de 10% e consulta dos controles; rascunho, Aplicar, Restaurar padrão e Voltar.
- [x] Janela/tela cheia e escalas inteiras compatíveis com o monitor, sem alterar resolução lógica.
- [x] Persistência local autorizada: settings.json separado do Lab, validação, preservação de arquivos inválidos e isolamento dos diagnósticos.
- [x] 486 testes aprovados, execução nativa Windows e publicação jogável. [Relatório](PLE-004.5C_REPORT.md).
- [x] Aprovação da PLE-004.5C confirmada pelo responsável no MILESTONE-002.

**PLE-004.6 — Inteligência artificial**

- [x] **PLE-004.6A — Seleção estratégica de golpes** implementada. Avaliação por utilidade, diagnóstico no Lab e comparação reproduzível. [Relatório para revisão](PLE-004.6A_REPORT.md).
- [x] Aprovação técnica e visual da PLE-004.6A pelo responsável, registrada no pedido PLE-004.6B.
- [x] **PLE-004.6B — Posicionamento estratégico e defesa** implementada. Movimento por utilidade, defesa com a esquiva compartilhada e ensaio comparativo. [Relatório para revisão](PLE-004.6B_REPORT.md).
- [x] Aprovação técnica e visual da PLE-004.6B pelo responsável, registrada no pedido PLE-004.6C.
- [x] **PLE-004.6C — Combinações e perfis comportamentais** implementada. Efeitos secundários na utilidade, quatro perfis por sessão do Lab e exportação versão 7. [Relatório para revisão](PLE-004.6C_REPORT.md).
- [x] Aprovação técnica e visual da PLE-004.6C pelo responsável, registrada no pedido PLE-004.7A.

**PLE-004.7 — Balanceamento**

- [x] **PLE-004.7A — Investigação de balanceamento**. Referência canônica, 1.000 duelos entre espécies e 960 espelhos entre perfis, diagnóstico e propostas isoláveis. [Relatório para revisão](PLE-004.7A_REPORT.md).
- [x] Aprovação da investigação PLE-004.7A e autorização dos ensaios A, B e C.
- [x] **PLE-004.7B — Ajustes controlados de balanceamento**. Assimetria investigada, ensaios reproduzidos e versão Linux para avaliar os candidatos no Lab. [Relatório para revisão](PLE-004.7B_REPORT.md).
- [x] Avaliação jogável aprovada. A versão definitiva adota A, com peso de efeitos 0,80 para o Agressivo. B e C permanecem no histórico.

## MILESTONE-002 — v0.2.0 Creature Expansion (concluído)

- [x] Consolidar a política A, preservar a reprodução histórica e executar a regressão final.
- [x] Gerar as publicações autocontidas Linux e Windows x64.
- [x] Registrar a aprovação jogável do responsável em Windows e Linux e o fechamento da v0.2.0. [Relatório de fechamento](MILESTONE-002_REPORT.md)

## Dívidas técnicas para investigação na v0.3.0

- **Contato das investidas.** Investigar as falhas de contato em determinadas distâncias e direções, inclusive no alcance canônico de 54 px de Scratch, antes de alterar a execução.
- **Resolução simultânea.** Investigar a dependência do vencedor em relação à ordem de processamento de contatos letais no mesmo tick e definir a regra antes de alterar o executor.
- **Assimetria espacial.** Investigar o efeito das posições iniciais, da ordem de atualização e da atribuição de sorteios nos confrontos espelhados.
- **Limitação da arena.** Antes de integrar combate ao mundo, investigar como adaptar o executor de duelos a múltiplas entidades.

Essas investigações ficam para antes ou durante as etapas correspondentes da v0.3.0, mediante aprovação. [Arquitetura e casos observados](ARCHITECTURE.md#dívidas-técnicas-para-investigação-na-v030)

## Após revisão

A direção do produto continua sendo um RPG de mundo aberto com combate em tempo real. A definição de progressão, a revisão de atributos, o balanceamento de espécies futuras, a substituição de recursos provisórios e o planejamento de mapas e encontros ficam sujeitos à aprovação de etapas próprias. [Visão do projeto](PROJECT_VISION.md)
