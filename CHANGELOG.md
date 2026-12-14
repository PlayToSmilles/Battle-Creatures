# Changelog

## v0.2.0 — Creature Expansion

Marco interno concluído após a aprovação dos testes jogáveis em Windows e Linux pelo responsável.

- Quatro espécies jogáveis, Mudkip, Squirtle, Treecko e Torchic, com treze golpes e a tabela de dezoito tipos. Mudkip × Squirtle é o duelo inicial.
- Menu principal, seleção de personagem pelo catálogo e configurações de áudio e vídeo com salvamento explícito. A pilha de navegação pertence à aplicação.
- IA com seleção por utilidade, posicionamento, defesa e combinações emergentes de efeitos. Quatro perfis comportamentais no Lab e no simulador determinístico.
- Política canônica do Agressivo com peso de efeitos 0,80, custo de aproximação 0,65 e custo de exposição 0,30. Renovação saturada com valor integral e Scratch a 54 px. Os ensaios da PLE-004.7B ficam no histórico.
- 557 testes aprovados e publicações autocontidas para Linux e Windows x64. A verificação automatizada de execução ocorreu no Arch Linux. [Relatório do marco](docs/MILESTONE-002_REPORT.md)

## v0.1.0 — Combat Foundation

Marco interno consolidado após a aprovação visual da PLE-003.6D e a autorização de versionamento do responsável.

### Combate

- Duelo Mudkip × Squirtle em uma arena com obstáculos, controle manual ou autônomo, mira por mouse e esquiva direcional.
- Seis golpes com PP, recarga, fases de ação, colisão física e de projéteis, feedback de impacto e efeitos sonoros provisórios.
- Categorias de dano físico, especial e Status, estágios de atributos e precisão temporária de projéteis. Mud-Slap reduz Accuracy e Bubble pode reduzir Speed.
- Efetividade dos 18 tipos, suporte a espécies com tipo secundário, STAB e imunidades ofensivas.
- **100 HP canônicos** para Mudkip e Squirtle. Os cinco perfis de HP do experimento permanecem disponíveis em diretórios isolados. [Consolidação do balanceamento](docs/PLE-003.6D_REPORT.md)

### Ferramentas de desenvolvimento

- Developer Lab com edição de golpes e espécies, aplicação após reinício, perfis locais e exportação JSON.
- Camadas de debug e simulador de batalhas em lote com sementes reproduzíveis e métricas por espécie, combatente e golpe.
- Publicações autocontidas Windows x64 e Linux x64 a partir da mesma base. O pacote Linux desta consolidação teve execução offscreen confirmada no Arch. [Build e validação](docs/BUILD.md)

### Limites conhecidos

A IA ainda seleciona golpes sem avaliar imunidades ou planejar combinações de efeitos. A progressão por níveis e o balanceamento de outras espécies continuam em aberto. Os atributos do duelo e os recursos visuais e sonoros ainda são provisórios. Os sprites são destinados à revisão interna, conforme a documentação de créditos e procedência. [Créditos](docs/CREDITS.md) · [Roadmap](docs/ROADMAP.md)
