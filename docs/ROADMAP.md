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
- [ ] Envio do marco a um remoto privado. O remoto consultado no GitHub está público.

## Após revisão

- Avaliar a seleção de golpes contra imunidades e o planejamento de combinações de efeitos e ataques pela IA.
- Definir progressão por níveis, revisar os atributos provisórios de Mudkip e Squirtle e balancear duelos entre espécies futuras.
- Manter a possibilidade de substituir os recursos visuais e sonoros do protótipo.

Avaliar melhorias de navegação local e equilíbrio. Só depois planejar integração com mapas de exploração e encontros no campo. Nenhuma cidade, inventário, captura, Pokédex, evolução ou expansão de mundo está incluída nesta entrega.
