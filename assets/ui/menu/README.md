# Menu provisório original — PLE-004.5A

Arquivos externos, lidos ao iniciar a aplicação, sem Content Pipeline novo:

- `background.png`: PNG RGB/RGBA **480×270**. Fundo original de montanhas, árvores e rio, gerado por `scripts/Generate-MenuArtwork.ps1`. Desenhado com cobertura em escala inteira e recorte central quando a resolução lógica for maior.
- `buttons.png`: PNG RGB/RGBA **200×104**, quatro faixas verticais de **200×26**, na ordem normal, selecionado, hover e pressionado. Textos são desenhados pela fonte existente de PixelCanvas.
- `logo.png`: opcional, PNG RGBA **360×54**, transparência onde necessário. Desenhado centralizado, sem reescala; se ausente, usa o título pela fonte existente. Grafia exata, inclusive no Linux.

Para substituir a arte, conservar dimensões/nomes, trocar os arquivos na pasta `assets/ui/menu` da publicação e reiniciar o jogo. Não é necessário recompilar; não há hot reload. Recursos obrigatórios ausentes/dimensões incorretas geram erro explícito; logo opcional usa fallback textual.

As duas imagens fornecidas são síntese gráfica original e provisória, sem extração de jogos comerciais. Fontes/arte futuras precisam de créditos e procedência próprios. A geração offline usa System.Drawing no PowerShell Windows já disponível, preserva arquivos existentes e não é executada pelo build/jogo. O consumo dos PNGs em produção usa apenas MonoGame compartilhado entre plataformas.
