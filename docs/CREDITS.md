# Créditos e condições dos recursos

## Menu provisório original — PLE-004.5A

`assets/ui/menu/background.png` e `buttons.png` são arte procedural original deste projeto, produzida offline por `scripts/Generate-MenuArtwork.ps1` (retângulos/polígonos de montanhas, árvores, rio e molduras). Não foram extraídos gráficos de jogos comerciais nem usadas novas fontes. O título e textos usam a fonte bitmap existente de PixelCanvas; um logo externo opcional poderá substituí-lo. Procedência e SHA-256 em `assets/provenance/menu-artwork.json`; contrato em `assets/ui/menu/README.md`. Esses recursos não alteram os termos dos sprites de terceiros abaixo.

## Sprites Mudkip e Squirtle

Origem: [PMDCollab/SpriteCollab](https://github.com/PMDCollab/SpriteCollab), catálogo [sprites.pmdcollab.org](https://sprites.pmdcollab.org/). Revisão fixada: `d7cc48410e8df57b904372170c11e2156671b4eb`.

Somente `sprite/0258` (Mudkip) e `sprite/0007` (Squirtle): AnimData.xml, credits.txt e componentes Anim/Offsets/Shadow das animações Idle, Walk, Attack, Shoot, Hurt, Faint e Charge. São 42 PNGs; não foram importados retratos, variantes ou outras espécies. Imagens e XML permanecem originais.

Os dois `credits.txt` atribuem essas animações a **CHUNSOFT**, entrada de 2020-10-07; `credit_names.txt` identifica [CHUNSOFT / Spike Chunsoft](https://www.spike-chunsoft.com/). Os arquivos originais de créditos, nomes e licença foram preservados. Manifesto com URL e SHA-256 por arquivo em `assets/provenance/imported-assets.json`.

O repositório publica CC BY-NC 4.0, com atribuição e uso não comercial; a íntegra está em `assets/provenance/SpriteCollab-LICENSE.md`. Esses sprites são identificados como oficiais nos créditos. A licença publicada pela coleção **não concede direitos sobre a propriedade intelectual Pokémon nem demonstra relicenciamento dos sprites oficiais**. Nintendo, Creatures, GAME FREAK, Chunsoft/Spike Chunsoft e demais titulares mantêm seus direitos. Não tratar este protótipo ou a publicação local como autorização de distribuição pública/comercial.

Formato investigado: [PMD Sprite Format](https://wiki.pmdo.pmdcollab.org/PMD_Sprite_Format). Durações em 1/60 s, oito linhas S→SE→E→NE→N→NW→W→SW, marcadores de sombra e offsets preservados.

## Recursos gráficos provisórios — Treecko e Torchic (PLE-004.2)

Importação isolada de `sprite/0252` (Treecko normal) e `sprite/0255` (Torchic normal), revisão SpriteCollab **b4fc2f503bb6a282f610d0cd579531eeed861238**. Não são registros do catálogo de combate nesta etapa.

Foram preservados byte a byte **39 PNGs, dois AnimData.xml e dois credits.txt**. Treecko tem seis trios físicos (Idle, Walk, Attack, Charge, Hurt, Faint); Shoot é o alias de Charge declarado no XML, sem duplicar arquivos. Torchic tem sete trios, incluindo Shoot próprio. Os dois créditos originais atribuem as animações a **CHUNSOFT**, entradas de 2020-10-07. [Crédito Treecko](../assets/sprites/0252/credits.txt) · [Crédito Torchic](../assets/sprites/0255/credits.txt).

URLs fixadas e SHA-256 individuais foram acrescentados ao manifesto `assets/provenance/imported-assets.json`, mantendo todos os registros anteriores. A licença LICENSE.md da nova revisão foi conferida: é idêntica à cópia já preservada em `assets/provenance/SpriteCollab-LICENSE.md` (SHA-256 `284233A8BC62AC54D878552845EF66AB94B25112E6FC8F902FCDFA6149748C31`). Os nomes de créditos originais e as ressalvas sobre recursos oficiais acima continuam aplicáveis. Não se presume autorização de distribuição pública/comercial. O remoto do projeto foi consultado e confirmou visibilidade privada; nenhum push foi feito.

Importação mínima reproduzível em `scripts/Import-CreatureSprites.ps1`: confirma o inventário antes de baixar, verifica o blob Git original e recusa sobrescrever recursos locais. Não executar para substituir arquivos existentes. [Relatório e diagnóstico](PLE-004.2_REPORT.md).

## Efeitos e cenário

Foram investigados [os efeitos de Emerald](https://github.com/pret/pokeemerald/tree/master/graphics/battle_anims/sprites), incluindo `bubble`, `small_bubbles`, `water_impact` e `mud_sand`. Inventário consultado em `assets/provenance/emerald-effects-research.json`. **Nenhum gráfico, código ou áudio do pret/pokeemerald foi copiado para o novo protótipo.**

Terreno, pedras, fonte bitmap, trilhas de água, bolhas, lama, partículas e ondas de atributos são implementações simples originais em primitivas MonoGame. Não reutilizam a engine original. Os efeitos visuais não determinam dano.

## Software

### Feedback de impacto — PLE-003.2

O flash usa uma máscara branca gerada em memória a partir do alfa dos sprites já existentes, com os mesmos quadros, direções e offsets. Não altera PNGs nem importa recursos. Tremor e indicadores usam código/primitivas originais.

Investigação: [máscara de cor SpriteBatch](https://docs.monogame.net/api/Microsoft.Xna.Framework.Graphics.SpriteBatch.html), [multiplicação de cores](https://docs.monogame.net/articles/tutorials/building_2d_games/06_working_with_textures/), [Texture2D](https://docs.monogame.net/api/Microsoft.Xna.Framework.Graphics.Texture2D.html) e [BlendState](https://docs.monogame.net/api/Microsoft.Xna.Framework.Graphics.BlendState.html). Tint multiplicativo não clareia pixels pretos; foi escolhida uma silhueta branca sobreposta, preservando alfa, criada uma vez no carregamento, sem shader/dependência adicional.

- Os pacotes de runtime e host .NET 10.0.10 para Windows x64 e Linux x64 contêm os mesmos textos de LICENSE e THIRD-PARTY-NOTICES, com finais de linha diferentes entre plataformas. Ambas as publicações levam os arquivos originais do pacote Windows em `assets/licenses/dotnet-10.0.10-*`. O manifesto registra a origem e os hashes para cada plataforma. Os termos abrangem os componentes .NET. [Manifesto dos avisos .NET](../assets/provenance/dotnet-notices.json)
- MonoGame 3.8.6.1: MS-PL e avisos da distribuição, cópia em `assets/licenses/MonoGame-LICENSE.txt`.
- SDL / pacote MonoGame.Library.SDL 2.32.10.2: licença preservada em `assets/licenses/SDL-LICENSE.txt`.
- OpenAL Soft / pacote 1.24.3.4: licença e avisos compostos preservados em `assets/licenses/OpenAL-LICENSE.txt`, incluindo LGPL e porções BSD. Manter a biblioteca dinâmica e os termos originais ao redistribuir.
- NVorbis 0.10.4: licença preservada em `assets/licenses/NVorbis-LICENSE.txt`.
- xUnit, Microsoft.NET.Test.Sdk e runner: ferramentas de teste; não fazem parte do runtime do jogo. Licenças dos respectivos pacotes NuGet.

O novo código do projeto não aplica uma licença global aos recursos de terceiros. Nenhum arquivo de licença original foi alterado.

## Áudio provisório original — PLE-003.5

A PLE-004.3 acrescentou sete WAVs originais do mesmo gerador offline: leaves/launch e impact, embers/launch e impact, claws/launch e impact, glare/launch. São sínteses matemáticas, sem amostras comerciais, em PCM mono 16 bits/44100 Hz. Os 13 arquivos anteriores permanecem byte a byte intactos; Pound/Quick Attack reutilizam Tackle, e Peck reutiliza liberação de Tackle e hit genérico. O manifesto provisional-sfx.json, revisão 2, conserva os registros antigos e acrescenta hashes/níveis dos sete arquivos novos. `-ExpansionOnly` limita a geração aos recursos novos e a proteção contra sobrescrita continua padrão. [Contrato e avaliação](PLE-004.3_REPORT.md).

Os 13 WAVs iniciais em `assets/audio/sfx/` foram produzidos para este projeto por síntese matemática em `scripts/Generate-ProvisionalSfx.ps1`: ondas, ruído determinístico, filtros, envelopes e camadas. Não contêm amostras extraídas de jogos comerciais ou bibliotecas externas. Formato PCM mono, 16 bits, 44100 Hz. Origem, parâmetros de formato e hashes da revisão inicial estão em `assets/provenance/provisional-sfx.json`.

São recursos provisórios substituíveis; a procedência dos futuros arquivos deve ser registrada ao incorporá-los ao fonte. A síntese original não altera os direitos sobre Pokémon ou outros recursos de terceiros. [Substituição e geração](PLE-003.5_REPORT.md).

## Pesquisa visual adicional — PLE-003.1

Consultados seletivamente [pret/pokeemerald](https://github.com/pret/pokeemerald/tree/6794a61d4d2d1efdc5a8002bd0fd05ac2a06f516/graphics/battle_anims/sprites) e [PMDCollab/RawAsset](https://github.com/PMDCollab/RawAsset/tree/cc5fed660939e64c0d5ea7b2379e1a656da5c701). Apenas nove pequenos PNGs e uma paleta foram salvos como material de pesquisa em `docs/evidence/ple003-1/research/`, com dimensões, cores, transparência e hashes. Nenhum integra `assets/` nem o pacote do jogo. Essa pasta de pesquisa contém referências externas, não arte original nem concessão de licença de redistribuição.

Amostras PMD: Bubbles_Blue, Bubble_Pop_Blue, Water_Spout_Splash e Attack_Order_Dust. A API consultada não declarou licença global para RawAsset; não foi inferida autorização de integração. Os PNGs Emerald consultados são indexados sem alfa, exigindo interpretação de paleta/transparência e animação; não foram convertidos nem integrados. Os seis VFX entregues são composições originais de pixels, linhas, arcos e partículas em código. Ver [inventário da pesquisa](ASSET_RESEARCH.md).
