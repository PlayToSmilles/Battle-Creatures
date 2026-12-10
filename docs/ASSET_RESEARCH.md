# Pesquisa seletiva dos VFX

Referências fixadas:

- [pret/pokeemerald](https://github.com/pret/pokeemerald/tree/6794a61d4d2d1efdc5a8002bd0fd05ac2a06f516/graphics/battle_anims/sprites).
- [PMDCollab/RawAsset](https://github.com/PMDCollab/RawAsset/tree/cc5fed660939e64c0d5ea7b2379e1a656da5c701), diretório `Particle` na árvore consultada. URLs individuais, revisões e hashes estão no [manifesto preservado](research/effects-manifest.json).
- [Formato PMD](https://wiki.pmdo.pmdcollab.org/PMD_Sprite_Format): metadados corporais já integrados, não novos sprites nesta etapa.

| Amostra PNG | Dimensões | Cores distintas | Alfa zero | Células geométricas possíveis |
|---|---:|---:|---:|---|
| Emerald bubble | 16×48 | 4 | 0 | 3 de 16×16 |
| Emerald bubble_burst | 16×112 | 3 | 0 | 7 de 16×16 |
| Emerald small_bubbles | 16×40 | 6 | 0 | 10 de 8×8 |
| Emerald water_impact | 32×32 | 5 | 0 | 1 de 32×32 |
| Emerald mud_sand_0 | 8×8 | 4 | 0 | 1 de 8×8 |
| PMD Bubbles_Blue.None | 128×16 | 5 | 1347 | 8 de 16×16 |
| PMD Bubble_Pop_Blue.None | 312×24 | 5 | 6460 | 13 de 24×24 |
| PMD Water_Spout_Splash.None | 128×32 | 5 | 3589 | 4 de 32×32 |
| PMD Attack_Order_Dust.Flip | 336×48 | 6 | 14492 | 7 de 48×48 |

São divisões geométricas das imagens, não uma declaração de sequências/timings importados. Emerald usa 4bpp indexado; a transparência não está codificada como alfa nesses PNGs. Foi consultada também a paleta mud_sand.pal. A integração exigiria examinar os comandos de animação e paletas da engine, em vez de simplesmente tratar o fundo como transparente. PMD tem alfa e tiras horizontais, mas escala/orientação/termos exigiriam adaptação. RawAsset não apresentou licença global no metadado consultado; não se inferiu permissão.

Decisão: nenhuma amostra foi integrada ao runtime. Foram usadas somente referências de escala, linguagem de gotas/bolhas e cores; toda composição entregue é original em primitivas. Não se importaram coleções completas, código de engine, ROM ou áudio. Os exemplos externos permanecem no arquivo local de evidências, fora de assets, do runtime e da proposta de versionamento. O manifesto research/effects-manifest.json preserva os dados essenciais de procedência; respostas brutas da API e imagens continuam no histórico e no arquivo local. CREDITS documenta os recursos corporais e software já existentes.

O arquivo local `docs/evidence/ple003-1/research/anchors-at-hit.json` registra a inspeção dos marcadores originais de Attack/Shoot/Charge, oito direções, duas espécies (48 combinações). A cabeça é uma aproximação da boca; não há marcador específico de boca/cauda. Rush/Return e durações permanecem no XML e no executor original.
