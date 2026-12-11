# Importação do trabalho de casa — 11/12/2026

## Origem e preservação

O responsável forneceu `Battle-Creatures.tar.zst`, localizado na Área de Trabalho, e autorizou conferir e incorporar o conteúdo ao projeto. O arquivo original foi preservado. SHA-256: `7607B2A69FBC84DBFBA61023AC8E566381A73FECEAA84774DE801E14E5A0CBA7`.

Base local antes da importação: `3a15d31bdc8570ebd2683d85ca0dc1cefbd22995`, com árvore limpa. O snapshot anterior foi salvo como ZIP fora do repositório; o caminho está no registro local `docs/evidence/home-import/import-summary.json`. O pacote Windows anterior foi preservado em `artifacts/windows-before-home-import-20261211-104655`.

O arquivo compactado contém 13.307 entradas, incluindo saídas Linux e 393 links simbólicos de build. Os caminhos foram inspecionados antes da extração; todos os links estavam nas saídas geradas. Nenhum link foi extraído. Foram selecionados 142 arquivos de fonte, testes, dados, documentação e configurações. Todos os 121 caminhos úteis anteriores estavam presentes; não houve remoção de arquivos do projeto.

Foram incorporados 21 arquivos novos e 32 arquivos com diferença de bytes. Um destes últimos difere somente na terminação de linha do identificador de revisão SpriteCollab. Os demais arquivos idênticos ou com diferenças somente CRLF/LF foram mantidos localmente. O conteúdo resultante dos 142 insumos foi comparado ao material de origem, aceitando diferenças CRLF/LF nos textos já equivalentes.

O `.git` recebido, executáveis, DLLs, bin/obj, artifacts, caches e diagnósticos recebidos não foram incorporados ao projeto. O histórico local e o remoto permanecem na base anterior. Esta importação não executou commit, staging ou push. As evidências antigas locais não foram removidas. O arquivo compactado original conserva os materiais excluídos da importação.

## Integração arquitetural

Investigados `Battle`, `Fighter`, `AutonomousController`, `MoveData`, `SpeciesData`, `BattleSimulation`, `PrototypeGame`, `SpriteSet`, os arquivos parciais do Developer Lab, persistência local, projetos, build compartilhado, lockfiles e testes. Os relatórios recebidos cobrem o plano e as etapas PLE-003.3B.2 até PLE-003.3B.6.

A versão recebida reutiliza o combate existente no Core tanto para a arena quanto para os lotes de simulação. O painel MonoGame edita rascunhos dos catálogos compartilhados e aplica dados mediante reinício explícito. O salvamento dos perfis é uma ação explícita e usa arquivos locais. Golpes continuam definidos em `assets/moves.json`; espécies passam a usar `assets/species.json`. A identidade do combatente é separada da espécie para permitir espelhos sem compartilhar cronômetros e efeitos.

Novos componentes recebidos: catálogo/validação de espécies, executor de lotes com instâncias independentes de Battle, painel e persistência do Developer Lab, visualização de debug e testes correspondentes. Suas responsabilidades são edição de dados, diagnóstico e orquestração do combate existente; não substituem a regra de dano, colisão ou execução de golpes. Os arquivos parciais organizam as abas do mesmo painel. Não foram criadas novas abstrações, dependências ou refatorações nesta importação.

Reutilizados os manifestos de procedência, os assets originais, o glob de empacotamento e a infraestrutura de testes. Foram incorporadas as diretrizes atualizadas de AGENTS e o suporte recebido a Windows/Linux na mesma base de código. Não foram importados os metadados Git nem construídas versões paralelas do projeto.

## Validação realizada aqui

Ambiente: Windows x64, SDK .NET **10.0.302**, runtime publicado **10.0.10**. Primeiro validou-se a extração isolada e depois o projeto integrado.

- `dotnet restore LivingEmerald.sln --locked-mode`: aprovado.
- `dotnet build LivingEmerald.sln -c Release --no-restore`: aprovado, zero erros e avisos.
- `dotnet test LivingEmerald.sln -c Release --no-build --no-restore`: **200 aprovados, zero falhas ou ignorados**, tanto na extração quanto no projeto integrado.
- Publicação autocontida com `RestoreLockedMode=true`: aprovada para **win-x64** e **linux-x64** no projeto integrado. Os lockfiles recebidos não precisaram ser corrigidos ou regenerados.
- Executável Windows recompilado na extração: inicialização e encerramento automático aprovados, código **0**, **241 frames / 4,0166593 segundos**, `cleanExit: true`, stderr vazio.
- Developer Lab: inicialização nativa Windows e inspeção da arena e da aba Golpes, com controles e valores original/ativo/rascunho visíveis. O painel foi observado em execução; isto não equivale a homologação manual exaustiva de todas as abas ou controles. Os testes automatizados também cobrem edição, espécies, debug, simulação e exportação.
- **48 hashes SHA-256** conferidos: 46 arquivos do manifesto de sprites/XML/créditos e dois avisos do runtime .NET.
- Busca por padrões de chave privada, token GitHub, chave AWS e credenciais em URL nos textos recebidos: nenhuma ocorrência. É uma verificação heurística, não garantia absoluta de ausência de segredos.
- `git diff --check` passou. Nenhum arquivo foi colocado no índice.

Logs e inventários ficam em `docs/evidence/home-import/`, ignorados pelo Git. Eles registram os resultados desta máquina; os relatos históricos de Linux recebidos permanecem atribuídos ao ambiente original.

## Limites e pendências

A revisão não encontrou bloqueio para incorporar os fontes e executar a versão no Windows. As pendências de SDK oficial, build e publicação registradas na entrega recebida foram verificadas aqui com sucesso. O pacote Linux foi gerado, mas sua execução nativa não foi repetida nesta máquina Windows. Não houve instalação de ferramentas globais ou alteração de componentes do sistema.

A inspeção visual desta importação não substitui a aprovação do responsável para as etapas recebidas. As condições de distribuição dos recursos permanecem as descritas em CREDITS e na auditoria Git Hygiene.

## Executar a versão integrada

Na raiz do projeto, PowerShell:

```powershell
& .\artifacts\windows\LivingEmerald.Game.exe --developer-lab
```

Abrir o painel pela engrenagem ou **F1**. Sem `--developer-lab`, o jogo inicia sem a ferramenta. A pasta publicada inteira é necessária. Os fontes importados permanecem como alterações locais para revisão e futuro commit autorizado.
