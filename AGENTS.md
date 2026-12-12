# Battle-Creatures — regras de desenvolvimento

Fase vigente: v0.2.0 — Creature Expansion e navegação inicial. O produto é um RPG de mundo aberto com combate em tempo real; a arena é provisória. Nomes LivingEmerald nos projetos/assemblies são legados e não justificam renomeação ampla nesta etapa. Regras permanentes ficam neste arquivo, arquitetura vigente em docs/ARCHITECTURE.md e histórico nos relatórios das etapas.

- O planejamento anterior de port Emerald está cancelado. Usar C#, MonoGame DesktopGL e .NET estável em Windows x64 e Linux x64, com atenção ao Arch Linux. Não usar ROMs, emuladores ou código da engine Emerald.
- Escopo atual: arena provisória com Mudkip, Squirtle, Treecko e Torchic cadastrados; manter Mudkip versus Squirtle como duelo inicial. As próximas interfaces dependem de autorização conforme o roadmap. Não implementar exploração, cidades, história, inventário, captura, Pokédex ou evolução antes da revisão.
- PLE-001 foi aprovada. PLE-002 acrescenta controle manual padrão, mira pelo mouse e Tab para alternar ao modo autônomo. Preservar ambos; travar a mira na ordem e adiar a troca de modo até acabar a ação/recuperação, sem restaurar PP/recarga.
- PLE-001, PLE-002, PLE-003.1 e PLE-003.2 foram aprovadas pelo responsável. A PLE-003.3 recebeu aprovação visual do responsável e abrangeu os multiplicadores de movimento voluntário por fase dos seis golpes. Preservar knockback, hitstop, VFX, sprites/XML, controles, HUD e demais parâmetros de combate.
- Não realizar commits automaticamente. Não instalar/desinstalar ferramentas globais nem alterar componentes Windows sem nova autorização.
- Manter combate e IA em `LivingEmerald.Core`, sem dependência de renderização, UI ou mapa experimental. MonoGame fica em `LivingEmerald.Game`.
- A navegação da aplicação usa uma pilha pequena exclusivamente no Game, independente dos estados de Fighter/Battle. Menu, seleção de personagem pelo catálogo, configurações de áudio/vídeo/consulta de controles e arena são o escopo atual. Preferências pertencem à aplicação; edição usa rascunho e salvamento explícito por Aplicar, fora dos assets e perfis do Lab. Seleção comum altera apenas o jogador da sessão; escolha livre do rival permanece no Lab. Preservar acesso direto e isolamento de preferências dos diagnósticos; não antecipar pausa ou inventário sem autorização.
- Preferir implementações pequenas e legíveis; compartilhar categorias de golpes e dados. Não criar ECS genérico, plugins, event bus global, DI ou classes por golpe sem necessidade.
- Preservar oito direções e metadados originais: dimensões, durações, âncoras, offsets e eventos. Espelhar somente direções inexistentes e sem violar assimetrias. Os sprites atuais têm oito direções reais: não espelhar.
- Manter corpo, VFX e dano separados. Dano somente em contato/impacto, nunca no recebimento da ordem. PP e cooldown devem ser testados.
- Importar somente recursos necessários e registrar revisão, hashes, créditos e termos. Licenças do repositório não concedem direitos sobre Pokémon ou sprites oficiais.
- Usar PointClamp, escala inteira, posição contínua e colisão independente do sprite. Não acoplar a simulação a uma resolução ou grade de tiles.
- Validar mudanças com build Release e testes pertinentes. Distinguir testes da lógica, execução nativa e inspeção visual; não inventar evidências.
- Preservar trabalho do usuário. Antes de limpeza, verificar caminho absoluto, documentos e reparse points; nunca seguir links ou apagar fora da pasta autorizada. O backup da etapa anterior está registrado em `docs/evidence/reset.json`.

## Política permanente de versionamento

- O repositório deverá armazenar somente os insumos necessários ao desenvolvimento, compilação, execução, reprodução e compreensão do projeto.
- Evidências geradas, capturas, vídeos, logs, executáveis, backups, caches e outros artefatos reproduzíveis deverão permanecer fora do versionamento por padrão.
- Relatórios técnicos, testes, scripts de reprodução, manifestos, configurações, créditos e licenças deverão permanecer versionados.
- Antes de adicionar novos arquivos ao Git, avaliar sua necessidade, procedência, tamanho e possibilidade de reprodução.
- Não ignorar extensões indiscriminadamente quando utilizadas por recursos necessários ao jogo.

## Compatibilidade entre Windows e Linux

- Manter uma única base de código e uma única implementação da lógica do jogo. Preservar o MonoGame DesktopGL e evitar APIs exclusivas do Windows em código de produção. Justificar dependências específicas de plataforma.
- Montar caminhos com `Path.Combine` e componentes portáveis. Usar a grafia exata dos nomes de arquivos e diretórios, incluindo maiúsculas e minúsculas.
- Em marcos de entrega relevantes ou quando solicitado, gerar as publicações autocontidas `win-x64` em `artifacts/windows` e `linux-x64` em `artifacts/linux`. Manter os dois diretórios ignorados pelo Git.
- Registrar o resultado de cada publicação e o da execução nativa em cada sistema. Se não houver um ambiente Linux disponível para executar, registrar a validação de execução como pendente para o responsável.

## Diretriz permanente — Integração arquitetural e simplicidade

Estas regras são permanentes e se aplicam a todas as etapas futuras do Living Emerald. Preservar as diretrizes anteriores compatíveis. O planejamento deve ser proporcional à complexidade, sem burocratizar alterações simples.

Concentrar a investigação nos componentes relevantes e reaproveitar diagnósticos e validações recentes quando a arquitetura permanecer a mesma. Priorizar testes pertinentes durante a implementação e regressões completas nos marcos de entrega. Registrar o resultado com as evidências mínimas necessárias, mantendo relatórios proporcionais e evitando duplicação entre documentos.

### Responsabilidades e ciclos de vida

- Encapsular estados e evitar mutações indevidas entre sistemas. Estados cobertos pela pilha não são destruídos por perderem o foco.
- Manter direção clara das dependências e evitar ciclos desnecessários; o Core não depende das telas nem das ferramentas de desenvolvimento.
- Separar coordenação de execução. A aplicação coordena transições; componentes concretos executam suas responsabilidades, sem concentrar implementações inteiras no coordenador.
- Definir entrada, saída, atualização, propagação de comandos, desenho e descarte de cada componente. Recursos compartilhados têm proprietário explícito e não são descartados por simples cobertura de tela.
- Aplicar alterações da pilha em pontos seguros do loop, fora da travessia de entrada/atualização/desenho.
- Documentar limitações arquiteturais sem antecipar refatorações. Esta atualização não autoriza refatorações fora do escopo.
- Dimensionar testes ao risco: verificações focadas e regressão dos sistemas afetados durante desenvolvimento; regressão completa nos marcos ou quando o escopo exigir. Não repetir campanhas de balanceamento por alterações de interface/navegação.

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
- PLE-003.3B — Developer Lab é um painel interno opcional. A PLE-003.3B.3 foi aprovada presencialmente e a PLE-003.3B.5 foi aprovada visualmente pelo responsável. Usar `assets/moves.json` para os golpes e `assets/species.json` para as definições compartilhadas das espécies. Aplicar rascunhos por reinício explícito da batalha e manter perfis experimentais locais.
- Distinguir a identidade de cada combatente da espécie compartilhada. Associar cronômetros, efeitos e controles ao combatente, e recursos gráficos à espécie.
- Alterações experimentais devem ser validadas antes da aplicação e manter ações iniciadas/projéteis existentes consistentes. Salvamento permanente exige ação explícita.
- Antes de ampliar o painel, investigar o código e a arquitetura, planejar a integração, obter aprovação e validar o escopo aprovado. A PLE-003.3B.2 usa a interface MonoGame existente.
