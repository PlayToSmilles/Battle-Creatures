# Battle-Creatures — Combat Foundation

Protótipo de combate em tempo real em **C# e MonoGame DesktopGL**, para Windows x64 e Linux x64. O marco interno **v0.1.0** consolida o duelo Mudkip × Squirtle, com **100 HP canônicos** para cada combatente. A tag anotada `v0.1.0` identifica este estado de desenvolvimento interno. [Changelog](CHANGELOG.md) · [Roadmap](docs/ROADMAP.md)

## Combate disponível

- Controle manual em oito direções, mira pelo mouse, modo autônomo e esquiva direcional. A movimentação voluntária pode variar entre preparação, execução e recuperação do golpe.
- Seis golpes com PP, recargas, colisão de investidas e projéteis. Os impactos usam knockback, hitstop, flash, tremor da arena e efeitos sonoros provisórios.
- Dano físico e especial, estágios temporários de atributos, precisão de projéteis, efeitos secundários e efetividade dos 18 tipos. O motor aceita dois tipos por espécie. Mudkip e Squirtle continuam Água puro. [Regras do combate](docs/COMBAT.md) · [Referência de atributos e tipos](docs/COMBAT_REFERENCE.md)

## Executar

Os pacotes autocontidos incluem o runtime .NET. Mantenha o executável junto das bibliotecas e da pasta `assets/` da publicação. Execute os comandos a partir da raiz do repositório em uma sessão gráfica. [Build, dependências e publicação](docs/BUILD.md)

**Linux x64**

```bash
./artifacts/linux/LivingEmerald.Game
```

**Windows x64**

```powershell
& .\artifacts\windows\LivingEmerald.Game.exe
```

| Controle | Ação |
|---|---|
| WASD ou setas | Mover |
| Mouse | Mirar no modo manual |
| Espaço | Esquivar na direção do movimento ou da orientação atual |
| 1 / 2 / 3 / 4 | Tackle / Water Gun / Mud-Slap / Growl na configuração padrão do jogador |
| Tab | Alternar entre manual e autônomo. Durante uma ação, a troca aguarda a recuperação |
| F2 | Ligar ou desligar os efeitos sonoros |
| F3 / F4 | Diminuir ou aumentar o volume |
| R | Reiniciar a batalha |
| Esc | Sair ou fechar o painel, conforme o contexto |

## Developer Lab

Acrescente `--developer-lab` ao comando de execução e pressione **F1** ou clique na engrenagem. O painel pausa a batalha. Edite golpes e espécies em rascunho e use **Aplicar e reiniciar** para experimentar. Os perfis salvos são locais. As camadas de **Debug** podem continuar visíveis depois de fechar o painel. A aba **SIM** roda lotes reproduzíveis sem renderização de batalha e exporta os resultados em JSON. [Controles e localização dos perfis](docs/BUILD.md)

## Compilar e testar

Use o SDK .NET **10.0.302** ou um patch compatível com `global.json`.

```text
dotnet restore LivingEmerald.sln --locked-mode
dotnet build LivingEmerald.sln -c Release --no-restore
dotnet test LivingEmerald.sln -c Release --no-build --no-restore
```

## Uso interno e créditos

Os sprites provisórios vêm do SpriteCollab, com atribuição original a CHUNSOFT. Os créditos e avisos de terceiros acompanham os recursos. O marco é destinado a acesso privado e fica reservado à revisão interna enquanto os termos dos recursos provisórios exigirem essa restrição. [Créditos, procedência e termos](docs/CREDITS.md) · [Arquitetura](docs/ARCHITECTURE.md) · [Histórico e auditoria Git](docs/GIT_HYGIENE_REPORT.md)
