# Changelog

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
