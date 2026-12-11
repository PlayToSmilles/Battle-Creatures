# Pokémon Living Emerald — Combat Lab

Protótipo para Windows x64 e Linux x64 em **C# / MonoGame DesktopGL**. Na PLE-003.3, Mudkip começa com **controle manual, mira pelo mouse e movimento durante golpes conforme a fase**; Tab alterna para o modo autônomo. Squirtle permanece inteiramente autônomo e usa os mesmos multiplicadores. Inicia diretamente no campo de grama com dois obstáculos.

```powershell
dotnet run --project src/LivingEmerald.Game -c Release
```

Após publicar conforme [BUILD](docs/BUILD.md), execute `artifacts/windows/LivingEmerald.Game.exe` no Windows ou `./artifacts/linux/LivingEmerald.Game` no Linux. O pacote inclui o runtime .NET. Mantenha a pasta inteira junta.

No Arch Linux, a partir da raiz do repositório e em uma sessão gráfica:

```bash
./artifacts/linux/LivingEmerald.Game
```

| Tecla | Ação |
|---|---|
| WASD / setas | Movimentação manual contínua em oito direções |
| Mouse | Mira; o ataque guarda a direção no momento da ordem |
| Tab | Alternar controle manual/autônomo (aguarda a recuperação de um golpe ativo) |
| 1 | Tackle: investida física na direção da mira |
| 2 | Water Gun: projétil de água |
| 3 | Mud-Slap: projétil de lama e lentidão temporária |
| 4 | Growl: redução temporária de ataque |
| R | Reiniciar HP, PP, recargas, efeitos e posições |
| Esc | Sair |

No modo manual, os golpes não fazem Mudkip se aproximar nem girar para o adversário: mire com o mouse e use 1–4. A mira fica travada durante o golpe, enquanto o cursor pode apontar o próximo. No modo autônomo, uma ordem fora de alcance faz Mudkip se aproximar, como na PLE-001. Durante uma ação, novas ordens são recusadas; Tab agenda a troca para depois da recuperação. A faixa inferior mostra modo, atalhos, ação, ordens e indisponibilidade. R reinicia no modo manual.

```powershell
dotnet build LivingEmerald.sln -c Release
dotnet test LivingEmerald.sln -c Release
```

[Visão](docs/PROJECT_VISION.md) · [Arquitetura](docs/ARCHITECTURE.md) · [Combate e simplificações](docs/COMBAT.md) · [Build e dependências](docs/BUILD.md) · [Créditos](docs/CREDITS.md) · [Roadmap](docs/ROADMAP.md) · [Relatório PLE-002](docs/PLE-002_REPORT.md) · [Histórico PLE-001](docs/REPORT.md).

Os sprites reais são fornecidos pelo SpriteCollab, com créditos originais CHUNSOFT. O protótipo não usa ROM, código da engine Emerald, WSL ou emulador. Não é afiliado aos titulares de Pokémon. Consulte os limites de uso dos recursos em CREDITS.

PLE-001 e PLE-002 aprovadas pelo responsável. A PLE-003.1 aprimora somente os efeitos dos seis golpes existentes: jato de água, bolhas, lama, investida, ondas e arco de cauda. Controles e regras preservados. [Relatório e evidências da PLE-003.1](docs/PLE-003.1_REPORT.md).

A PLE-003.1 foi aprovada pelo responsável. A PLE-003.2 acrescenta knockback curto, hitstop, flash, tremor discreto da arena e números do HP efetivamente perdido, mantendo os controles. Parâmetros experimentais por golpe em `assets/moves.json`. [Relatório PLE-003.2](docs/PLE-003.2_REPORT.md).

## Movimento durante golpes — PLE-003.3

WASD/setas agora também permitem movimento durante ações, conforme a fase e o perfil em `assets/moves.json`. A mira permanece capturada na ordem: é possível recuar enquanto Water Gun sai para a direção oposta. Tackle bloqueia movimento voluntário na preparação/execução e mantém sua investida; a recuperação permite metade da velocidade. Manual e autônomo usam a mesma regra. Controles e HUD preservados.

A PLE-003.3 recebeu aprovação visual do responsável. [Relatório PLE-003.3](docs/PLE-003.3_REPORT.md)

## Developer Lab

Passe `--developer-lab` ao executável para habilitar a engrenagem. Clique nela ou use **F1** para pausar e abrir o painel. Na aba **Debug**, marque as camadas que quer acompanhar e feche o painel para jogar com elas ativas. Na seção **Duelo**, escolha as espécies do jogador e do rival. Use **Aplicar e reiniciar** para testar o rascunho. A aba **SIM** executa lotes a partir das definições ativas e exporta os resultados em JSON. [Comandos e localização dos perfis](docs/BUILD.md) · [Relatório da simulação](docs/PLE-003.3B.6_REPORT.md)

A auditoria Git Hygiene recebeu aprovação final. As evidências estão fora do índice e podem ser recuperadas pelo commit histórico. [Relatório de auditoria](docs/GIT_HYGIENE_REPORT.md)
