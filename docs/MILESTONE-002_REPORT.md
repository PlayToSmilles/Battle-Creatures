# MILESTONE-002 — v0.2.0 Creature Expansion

A **v0.2.0 — Creature Expansion** está concluída. O responsável aprovou integralmente a versão consolidada, incluindo os testes jogáveis em Linux e Windows. A arena provisória reúne Mudkip, Squirtle, Treecko e Torchic, treze golpes e a tabela de dezoito tipos. O menu inicia a seleção em Mudkip e usa Squirtle como rival. As configurações de áudio e vídeo são salvas por **Aplicar**. A IA escolhe golpes, posiciona-se, reage a ameaças e explora combinações de efeitos com quatro perfis. A escolha livre do rival, a edição de dados, as camadas de diagnóstico e a simulação em lote ficam disponíveis no Developer Lab. [Visão geral](../README.md) · [Histórico](../CHANGELOG.md)

## Balanceamento definitivo

| Parâmetro | Valor |
| --- | ---: |
| Agressivo, peso de efeitos | 0,80 |
| Agressivo, custo de aproximação | 0,65 |
| Agressivo, custo de exposição | 0,30 |
| Benefício marginal da renovação saturada | ×1,00 |
| Alcance de Scratch | 54 px |

A adoção se limita ao experimento A. Os demais perfis, a tabela elemental, as mecânicas de combate e os catálogos canônicos foram preservados. Os hashes dos catálogos de espécies e golpes coincidem com os da PLE-004.7B. A arena comum usa Equilibrado por padrão. Toda instância configurada como Agressivo já recebe os pesos acima, incluindo partidas e lotes no Lab. B e C permanecem nos comparativos históricos. O editor do Lab continua aceitando rascunhos de alcance. [Resultados dos experimentos](PLE-004.7B_REPORT.md)

## Integração arquitetural

| Área investigada | Resultado da revisão |
| --- | --- |
| Dependências | Game referencia Core e MonoGame DesktopGL. Core usa bibliotecas .NET e dados de combate, sem referências ao Game ou às ferramentas. Os testes referenciam Core e Game para cobrir regras e componentes de interface. O script C# referencia somente Core. Os projetos, dependências e lockfiles da solução permanecem os da branch. |
| Dados e encapsulamento | Os catálogos validam definições compartilhadas. `Fighter` possui o estado de cada combatente, e `Battle` coordena seu ciclo. A apresentação lê o estado e consome eventos. Dano, geometria e efetividade permanecem no Core. |
| IA e executor | `BehaviorPreferences.For` fornece uma única política de pesos. `MoveUtility`, `TacticalPosition` e `ThreatAssessment` estimam as escolhas. O controlador coordena intenções e `Battle` executa ações, consumo de PP, recarga, contato, sorteios e aplicação dos efeitos. A consolidação retirou `BalanceTrial`, o argumento `--balance-trial` e o desconto experimental, sem criar outra política. |
| Navegação e recursos | `ScreenNavigation` enfileira mudanças aplicadas em pontos seguros no Update. `PrototypeGame` coordena os estados e detém os recursos compartilhados. O menu possui suas texturas e conserva seu estado quando coberto. O encerramento encerra os estados antes de liberar os recursos. `PrototypeGame` ainda acumula a composição da arena, a entrada da aplicação e a coordenação dos diagnósticos. |
| Preferências | `SettingsScreen` edita um rascunho. `SettingsFile` valida os dados e os grava por substituição no diretório da aplicação. As preferências inválidas podem ser preservadas em cópia no salvamento. O Lab usa armazenamento próprio e o diagnóstico de menu usa uma pasta isolada. |
| Simulador e ferramentas | `BattleSimulation` instancia o executor de produção com catálogos e metadados de animação capturados para cada lote. O Lab acompanha a tarefa em segundo plano, aceita cancelamento e exporta o resultado em JSON 7. A cadeia de análise reaproveita o simulador, os eventos de combate e a observação das decisões. A ferramenta de assimetria opera em cópias temporárias de uma árvore de referência. |

Foram ajustados os pontos existentes em Core, Game, testes e ferramentas de análise. A consolidação dispensou novos componentes de produção e novas dependências. [Arquitetura vigente](ARCHITECTURE.md)

## Regressão e equivalência

- Restore em modo bloqueado com a auditoria NuGet ativa e build Release no Arch Linux x64 com SDK .NET 10.0.302. Build com zero avisos e zero erros.
- **557/557 testes aprovados**, tanto na árvore arquivada da PLE-004.7B quanto na consolidada, via VSTest. As adaptações cobrem pesos canônicos, renovação integral, espelhos dos perfis, opções de inicialização e os mesmos seis casos de alcance de Scratch. A suíte inclui as quatro espécies, os treze golpes, os dezoito tipos, PP e recarga, navegação, isolamento de preferências, Lab e simulador.
- **2.300 duelos equivalentes à candidata A**. O lote principal teve 1.000 duelos entre espécies e 960 entre perfis. A reserva teve 100 e 240, respectivamente. A comparação estrutural abrangeu todo o JSON dos lotes, incluindo semente, orientação, vencedor, ticks, HP, PP, decisões, eventos agregados e métricas. O único campo removido antes da comparação foi `settings.balanceTrial`, com valor histórico `AggressiveEffects` nos 24 grupos de perfis de cada lote. As quatro espécies e os quatro perfis apareceram, com uso de todos os treze golpes.
- O lote de reserva repetido foi idêntico byte a byte. Os casos de contato físico de Scratch e de prioridade letal reproduziram o JSON histórico de fixtures. A adaptação do script para a referência 7A também reproduziu byte a byte o controle simétrico de 400 duelos. Os demais controles históricos foram reaproveitados.
- Execução nativa Linux com MonoGame DesktopGL. Dois percursos `--menu-review` confirmaram menu, seleção, configurações de áudio/vídeo/controles, alternância janela/tela cheia, quatro sessões independentes, confronto espelhado e retorno ao menu. Os diagnósticos de sprites, novos golpes, VFX, impacto, movimento e arena direta com Lab encerraram normalmente.
- Em X11 virtual, o jogo iniciado sem argumentos gravou áudio desligado, volume de 60% e escala 2. Um segundo processo sem argumentos abriu em 960 × 540, conforme a escala salva. O Lab iniciou com seus padrões isolados, aceitou **Aplicar e reiniciar** e exportou pela aba **SIM** 100 duelos com Agressivo contra Equilibrado, semente 258 e limite de 60 s. A execução automatizada usou saída de áudio nula.

| Evidência | SHA-256 |
| --- | --- |
| Lote canônico, 1.960 duelos | `78920e73293ccbb6fbd2ecc99479bf132f384c0b3e264266203ad8eff23c3846` |
| Reserva e repetição, 340 duelos cada | `d8286227641796225a28bbd11edab6bd14d7078c9fd8ea0368c6950b48e34749` |
| Casos de Scratch e ordem de contatos | `c14e7ccb34db8264735cd8b968ac087af1bc93e857c6ee3bc030eb776dc62aa5` |
| `assets/species.json` | `205610d68cd14c6784b5e6312a3c2dbb14d54fc9e022af4929201a985f952637` |
| `assets/moves.json` | `02280c01ffe87094a9287f894da03bfa60a8c7c6f35f8f020d9325cc1fed7ef7` |

Os TRX, JSONs e capturas ficam em `artifacts/v0.2.0/evidence`. A validação acima é automatizada, executada pelo Codex. A aprovação jogável da versão consolidada nas duas plataformas foi relatada pelo responsável no fechamento do marco. [Comandos para reproduzir os lotes](BUILD.md#simulação-canônica-por-linha-de-comando)

## Publicações e execução

| Destino | Publicação Release autocontida | Validação automatizada de execução | Aprovação jogável |
| --- | --- | --- | --- |
| Linux x64 | `artifacts/v0.2.0/linux`, ELF x86-64 | Codex no Arch, em SDL offscreen e X11 virtual. | Relatada pelo responsável no fechamento. |
| Windows x64 | `artifacts/v0.2.0/windows`, PE32+ GUI x86-64, compilado e publicado no Arch | O ambiente de automação era Linux. | Relatada pelo responsável no fechamento. |

Cada pacote inclui o runtime .NET 10.0.10 e as bibliotecas nativas do DesktopGL. Os 130 arquivos de `assets/`, incluindo as licenças, e o arquivo de créditos foram conferidos byte a byte nas duas saídas. As publicações anteriores foram preservadas. Para executar a partir da raiz, use `./artifacts/v0.2.0/linux/LivingEmerald.Game` no Linux ou `& .\artifacts\v0.2.0\windows\LivingEmerald.Game.exe` no PowerShell. Mantenha a pasta publicada completa. Acrescente `--developer-lab` e pressione **F1** para abrir o painel. O uso dos sprites provisórios continua restrito à revisão interna. [Build e diagnóstico Windows](BUILD.md#publicação-autocontida) · [Créditos e termos](CREDITS.md)

## Dívidas técnicas

- **Contato das investidas.** O deslocamento pode parar fora da tolerância de contato no tick de validação, inclusive em direções cardinais a 54 px com Scratch.
- **Resolução simultânea.** A ordem de processamento pode decidir o vencedor quando dois contatos letais chegam no mesmo tick.
- **Assimetria espacial.** Posições iniciais, ordem de atualização e atribuição de sorteios afetam os espelhos.
- **Limitação da arena.** O executor foi construído para duelos. A integração com o mundo deverá investigar sua adaptação para múltiplas entidades.

A investigação fica para antes ou durante as etapas correspondentes da v0.3.0. Os casos de referência acima registram o comportamento atual. [Arquitetura](ARCHITECTURE.md#dívidas-técnicas-para-investigação-na-v030) · [Roadmap](ROADMAP.md#dívidas-técnicas-para-investigação-na-v030)

## Estado do Git e reprodução histórica

O fechamento parte de `30a8e81` em `develop/v0.2.0` e usa árvores temporárias para preparar os três commits. O histórico contém fontes, testes, scripts, lockfile da ferramenta e documentação. SDKs, executáveis, builds, caches, vídeos, capturas, logs, preferências pessoais e evidências extensas ficam fora do versionamento. Recursos necessários, manifestos, créditos e licenças permanecem na árvore de desenvolvimento.

- A árvore exata pré-consolidação, inclusive os arquivos que ainda estavam sem rastreamento, foi arquivada localmente em `artifacts/v0.2.0/evidence/source-ple004-7b.tar`, SHA-256 `5338caefde5320a12a2ec03d3ab3ff0d76e41d5029390b16ab0128bd9a2f856c`. Para reproduzir A/B/C e as opções antigas, extraia esse TAR em um diretório novo e use o SDK fixado e os comandos do relatório 7B nessa árvore. O `baseline-ple004-7a.tar` e os JSONs `candidate.json` e `holdout-candidate.json` ficam em `artifacts/ple004-7b-evidence`. Use caminhos absolutos para essas entradas ao reproduzir fora da raiz original. [Procedimentos da PLE-004.7B](PLE-004.7B_REPORT.md#9-instruções-de-reprodução)
- Os relatórios 6A–7A citam exportações e capturas locais em `artifacts/ple004-*-evidence`. As referências das etapas 6B, 6C e 7A dependem dos TARs locais das versões anteriores. Os ensaios 6B e 6C também usam, respectivamente, `baseline-metrics.patch` e `baseline-effects.patch` nesses diretórios. Um clone atual recebe os relatórios, comandos e hashes, mas precisa dessas entradas para repetir os comparativos exatos. [6A](PLE-004.6A_REPORT.md) · [6B](PLE-004.6B_REPORT.md) · [6C](PLE-004.6C_REPORT.md) · [7A](PLE-004.7A_REPORT.md)
- As capturas, TRX e publicações das etapas anteriores sob `docs/evidence` e `artifacts` são evidências locais. A parcela de `docs/evidence` que esteve versionada pode ser recuperada do commit `8997ee7`. O arquivo local de registro de backup `docs/evidence/reset.json` e as evidências posteriores à limpeza dependem da cópia local. [Recuperação das evidências antigas](BUILD.md#clone-limpo-e-arquivos-gerados--git-hygiene)

## Fechamento da versão

O responsável autorizou os três commits e a integração de `develop/v0.2.0` a partir da ponta remota de `main` em `dec25ee`. Os commits registram, em ordem, a referência 7A com a IA estratégica e os perfis, os ensaios 7B e a consolidação com a política A. A tag anotada `v0.2.0`, com descrição **Creature Expansion**, identifica o merge em `main`. O procedimento preserva a tag `v0.1.0` e todas as branches existentes.

O fechamento preserva a implementação aprovada, com alterações adicionais restritas às notas de aprovação e versionamento. A regressão final cobre a solução completa. As evidências comparativas da consolidação documentam a equivalência da política A.
