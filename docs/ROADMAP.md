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
- [ ] Revisão do responsável da PLE-003.3.

## PLE-003.3B — Developer Lab

Etapa futura; não implementada na PLE-003.3. Investigar e implementar um painel interno opcional, acessível somente como ferramenta de desenvolvimento, para visualizar, editar, testar, salvar e restaurar parâmetros de espécies e golpes sem recompilar. Usar diretamente as definições utilizadas pela simulação, mantendo uma única fonte de verdade e sem configuração paralela.

Prioridade inicial:

- Potência, alcance, PP e recarga dos golpes.
- Tempos das fases e velocidade dos projéteis.
- Parâmetros de impacto.
- Multiplicadores de movimentação por fase.

Validar alterações experimentais antes de aplicar. Preservar a consistência dos golpes já iniciados e projéteis existentes. Salvamento permanente somente por ação explícita; permitir restaurar os parâmetros. Investigar também os atributos de espécies hoje fixos em Fighter, sem criar classes por espécie desnecessárias.

Antes do painel, cumprir AGENTS: investigar o código e a arquitetura, planejar a integração proporcionalmente, implementar e validar. Nenhuma dependência de UI, interface do painel ou abstração antecipada está autorizada na PLE-003.3.

## Após revisão

Avaliar melhorias de navegação local e equilíbrio. Só depois planejar integração com mapas de exploração e encontros no campo. Nenhuma cidade, inventário, captura, Pokédex, evolução ou expansão de mundo está incluída nesta entrega.
