# Battle-Creatures — Creature Expansion

A **v0.2.0 — Creature Expansion** é o marco interno concluído da arena provisória de combate em tempo real em **C# e MonoGame DesktopGL** para Windows x64 e Linux x64. O menu oferece seleção de personagem e preferências persistentes de áudio e vídeo. Escolha Mudkip, Squirtle, Treecko ou Torchic e entre na arena contra Squirtle. A seleção abre com Mudkip. [Changelog](CHANGELOG.md) · [Roadmap](docs/ROADMAP.md)

## Combate disponível

- Controle manual em oito direções, mira pelo mouse, modo autônomo e esquiva direcional. A movimentação voluntária pode variar entre preparação, execução e recuperação do golpe.
- Treze golpes com PP, recargas, investidas, projéteis e efeitos de status. Os impactos usam knockback, hitstop, flash, tremor da arena e efeitos sonoros provisórios.
- IA com seleção de golpes por utilidade, posicionamento e defesa. Os perfis Equilibrado, Agressivo, Cauteloso e Estratégico orientam as decisões e a exploração de combinações de efeitos.
- Dano físico e especial, estágios temporários de atributos, precisão de projéteis, efeitos secundários e efetividade dos 18 tipos, com suporte a espécies de tipo duplo. [Regras do combate](docs/COMBAT.md) · [Referência de atributos e tipos](docs/COMBAT_REFERENCE.md)

## Executar

Os pacotes autocontidos incluem o runtime .NET. Mantenha o executável junto das bibliotecas e da pasta `assets/` da publicação. Execute os comandos a partir da raiz do repositório em uma sessão gráfica. [Build, dependências e publicação](docs/BUILD.md)

**Linux x64**

```bash
./artifacts/v0.2.0/linux/LivingEmerald.Game
```

**Windows x64**

```powershell
& .\artifacts\v0.2.0\windows\LivingEmerald.Game.exe
```

| Controle | Ação |
|---|---|
| WASD ou setas | Mover |
| Mouse | Mirar no modo manual |
| Espaço | Esquivar na direção do movimento ou da orientação atual |
| 1 / 2 / 3 / 4 | Usar os quatro golpes do personagem, na ordem indicada pelo HUD |
| Tab | Alternar entre manual e autônomo. Durante uma ação, a troca aguarda a recuperação |
| F2 | Ligar ou desligar os efeitos sonoros |
| F3 / F4 | Diminuir ou aumentar o volume |
| R | Reiniciar a batalha |
| Esc | Voltar ao menu a partir da arena ou fechar o painel do Lab |

Em **Configurações**, consulte os controles e use **Aplicar** para salvar as alterações de áudio e vídeo. O responsável aprovou os testes jogáveis em Linux e Windows. A validação automatizada de execução foi realizada no Arch Linux. [Relatório do marco](docs/MILESTONE-002_REPORT.md)

## Developer Lab

Acrescente `--developer-lab` ao comando de execução e pressione **F1** ou clique na engrenagem. O painel pausa a batalha. Edite golpes, espécies, participantes e perfis comportamentais em rascunho e use **Aplicar e reiniciar**. As camadas de **Debug** podem continuar visíveis depois de fechar o painel. A aba **SIM** roda lotes determinísticos a partir de uma semente e exporta os resultados em JSON. A política canônica já inclui o ajuste aprovado do Agressivo na execução normal, no Lab e no simulador. [Controles e localização dos perfis](docs/BUILD.md#developer-lab)

## Compilar e testar

Use o SDK .NET **10.0.302** ou um patch compatível com `global.json`.

```text
dotnet restore LivingEmerald.sln --locked-mode
dotnet build LivingEmerald.sln -c Release --no-restore
dotnet test LivingEmerald.sln -c Release --no-build --no-restore
```

## Uso interno e créditos

Os sprites provisórios vêm do SpriteCollab, com atribuição original a CHUNSOFT. Os créditos e avisos de terceiros acompanham os recursos. O marco é destinado a acesso privado e fica reservado à revisão interna enquanto os termos dos recursos provisórios exigirem essa restrição. [Créditos, procedência e termos](docs/CREDITS.md) · [Arquitetura](docs/ARCHITECTURE.md) · [Histórico e auditoria Git](docs/GIT_HYGIENE_REPORT.md)
