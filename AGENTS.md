# Pokémon Living Emerald — regras de desenvolvimento

- O planejamento anterior de port Emerald está cancelado. Usar somente C#, MonoGame DesktopGL e .NET estável no Windows. Não usar WSL, Linux, ROMs, emuladores ou código da engine Emerald.
- Escopo atual: protótipo Mudkip versus Squirtle. Não implementar exploração, cidades, história, inventário, captura, Pokédex ou evolução antes da revisão.
- PLE-001 foi aprovada. PLE-002 acrescenta controle manual padrão, mira pelo mouse e Tab para alternar ao modo autônomo. Preservar ambos; travar a mira na ordem e adiar a troca de modo até acabar a ação/recuperação, sem restaurar PP/recarga.
- PLE-001, PLE-002, PLE-003.1 e PLE-003.2 foram aprovadas pelo responsável. A PLE-003.3 autoriza somente multiplicadores de movimento voluntário por fase dos seis golpes; preservar knockback, hitstop, VFX, sprites/XML, controles, HUD e demais parâmetros de combate.
- Não realizar commits automaticamente. Não instalar/desinstalar ferramentas globais nem alterar componentes Windows sem nova autorização.
- Manter combate e IA em `LivingEmerald.Core`, sem dependência de renderização, UI ou mapa experimental. MonoGame fica em `LivingEmerald.Game`.
- Preferir implementações pequenas e legíveis; compartilhar categorias de golpes e dados. Não criar ECS genérico, plugins, event bus global, DI ou classes por golpe sem necessidade.
- Preservar oito direções e metadados originais: dimensões, durações, âncoras, offsets e eventos. Espelhar somente direções inexistentes e sem violar assimetrias. Os sprites atuais têm oito direções reais: não espelhar.
- Manter corpo, VFX e dano separados. Dano somente em contato/impacto, nunca no recebimento da ordem. PP e cooldown devem ser testados.
- Importar somente recursos necessários e registrar revisão, hashes, créditos e termos. Licenças do repositório não concedem direitos sobre Pokémon ou sprites oficiais.
- Usar PointClamp, escala inteira, posição contínua e colisão independente do sprite. Não acoplar a simulação a uma resolução ou grade de tiles.
- Validar mudanças com build Release e testes pertinentes. Distinguir testes da lógica, execução nativa e inspeção visual; não inventar evidências.
- Preservar trabalho do usuário. Antes de limpeza, verificar caminho absoluto, documentos e reparse points; nunca seguir links ou apagar fora da pasta autorizada. O backup da etapa anterior está registrado em `docs/evidence/reset.json`.

## Diretriz permanente — Integração arquitetural e simplicidade

Estas regras são permanentes e se aplicam a todas as etapas futuras do Living Emerald. Preservar as diretrizes anteriores compatíveis. O planejamento deve ser proporcional à complexidade, sem burocratizar alterações simples.

### 1. Investigar antes de implementar

Antes de implementar qualquer funcionalidade, sistema ou alteração:

- Inspecionar o código-fonte existente e compreender a arquitetura atual.
- Identificar os componentes envolvidos e verificar se a funcionalidade já existe total ou parcialmente.
- Identificar possibilidades de reutilização e compreender os efeitos sobre os demais sistemas.
- Não utilizar somente a documentação como substituto da inspeção do código.

### 2. Planejar a integração

Antes de escrever código, determinar:

- Onde a funcionalidade deve ser implementada.
- Quais componentes existentes podem ser reutilizados e quais precisam ser adaptados.
- Se realmente é necessário criar novos arquivos ou sistemas.
- Quais responsabilidades devem permanecer separadas e quais testes serão necessários.

Priorizar a solução mais simples que satisfaça corretamente os requisitos atuais e preserve a capacidade de expansão.

### 3. Reutilização antes da criação

Ordem de preferência:

1. Reutilizar um sistema existente.
2. Estender um sistema existente, respeitando sua responsabilidade.
3. Extrair lógica compartilhada quando houver duplicação real.
4. Criar um novo componente quando nenhuma alternativa anterior for adequada.

Não forçar reutilização que comprometa a arquitetura ou misture responsabilidades incompatíveis. Todo novo sistema deve possuir uma justificativa técnica concreta.

### 4. Proibições arquiteturais

Não é permitido:

- Criar sistemas paralelos para funcionalidades já existentes ou duplicar regras de negócio.
- Criar soluções temporárias que se tornem remendos permanentes.
- Introduzir abstrações sem necessidade demonstrada.
- Criar interfaces, factories, managers ou serviços apenas por convenção.
- Antecipar soluções complexas para funcionalidades ainda inexistentes.
- Adicionar dependências quando os recursos existentes forem suficientes.
- Contornar problemas estruturais acumulando novas camadas de código.
- Concentrar responsabilidades incompatíveis no mesmo componente.
- Realizar grandes refatorações fora do escopo autorizado.

### 5. Fonte única de verdade

Cada regra de negócio deve possuir uma fonte de verdade claramente identificável:

- O cálculo de dano pertence ao sistema de combate.
- A colisão pertence ao sistema de geometria e movimentação.
- Os atributos pertencem aos dados e estados dos Pokémon.
- A renderização representa a simulação, sem duplicar suas regras.
- Os efeitos visuais respondem aos acontecimentos reais do combate.

Não reproduzir a mesma regra em diferentes componentes.

### 6. Expansão responsável

Manter o projeto expansível sem arquitetura excessiva para necessidades hipotéticas. Implementar o necessário para a etapa atual, preservando fronteiras claras para evolução futura. Código simples e organizado tem prioridade sobre soluções sofisticadas sem benefício concreto.

### 7. Revisão obrigatória

Após cada implementação:

- Revisar os arquivos alterados e verificar possíveis duplicações.
- Verificar as responsabilidades dos componentes.
- Identificar código desnecessário ou que perdeu sua utilidade.
- Executar os testes existentes e os novos testes pertinentes.
- Confirmar que os sistemas anteriores continuam funcionando.

Não remover código funcional nem realizar refatorações amplas sem justificativa e autorização.

### 8. Relatório de cada etapa

Incluir nos relatórios técnicos uma seção denominada **Integração arquitetural**, contendo:

- Sistemas existentes investigados.
- Componentes reutilizados.
- Componentes modificados.
- Novos componentes criados e suas justificativas.
- Possíveis duplicações evitadas.
- Limitações e decisões arquiteturais relevantes.

### Princípio fundamental

Primeiro compreender. Depois planejar. Somente então implementar.

O objetivo é preservar uma arquitetura coerente, simples, sustentável e preparada para evolução contínua, além de produzir código funcional. A inclusão desta diretriz não autoriza uma refatoração geral do projeto.

## Diretriz complementar — Configuração de dados e Developer Lab

- Investigar as definições atuais de Pokémon, atributos e golpes antes de modificá-las. Priorizar dados configuráveis, reutilizando `assets/moves.json` e os componentes existentes quando adequado.
- Manter uma única fonte de verdade por parâmetro; não criar sistemas paralelos de configuração nem classes por espécie quando o comportamento compartilhado for suficiente.
- Validar os valores carregados. Preservar parâmetros e comportamentos existentes, salvo autorização da etapa. Não refatorar o projeto para antecipar um editor.
- PLE-003.3B — Developer Lab está planejada no roadmap: painel interno opcional de desenvolvimento para visualizar, editar, testar, salvar e restaurar parâmetros sem recompilar, usando diretamente as definições da simulação.
- Alterações experimentais devem ser validadas antes da aplicação e manter ações iniciadas/projéteis existentes consistentes. Salvamento permanente exige ação explícita.
- Antes do painel: investigar, planejar, implementar e validar conforme esta diretriz arquitetural. A PLE-003.3 não autoriza construir o painel, adicionar dependências de interface ou introduzir abstrações para necessidades futuras.
