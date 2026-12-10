param([string]$Evidence = (Join-Path $PSScriptRoot '../docs/evidence/ple003-1'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = (Resolve-Path -LiteralPath $Evidence).Path
$review = Get-Content -LiteralPath (Join-Path $root 'sequences/review.json') -Raw | ConvertFrom-Json
$output = Join-Path $root 'contact-sheets'
New-Item -ItemType Directory -Path $output -Force | Out-Null
$font = [Drawing.Font]::new('Consolas', 12, [Drawing.FontStyle]::Regular, [Drawing.GraphicsUnit]::Pixel)
try {
    foreach ($case in $review.cases) {
        $source = if ($case.Focus -in @('bubble','tail-whip')) { '0007' } else { '0258' }
        $events = @($review.events | Where-Object { $_.scenario -eq $case.Name -and $_.MoveId -eq $case.Focus -and $_.SourceId -eq $source })
        $start = $events | Where-Object Kind -EQ 'prepare' | Select-Object -First 1
        $release = $events | Where-Object Kind -In @('launch','wave') | Select-Object -First 1
        $end = $events | Where-Object Kind -In @('hit','miss') | Select-Object -First 1
        $releaseFrame = if ($release) { [int]$release.frame } else { [int]$start.frame + 26 }
        $endFrame = if ($end) { [int]$end.frame } else { $releaseFrame + 25 }
        $middle = if ($endFrame - $releaseFrame -gt 10) { [int](($releaseFrame + $endFrame) / 2) } else { $releaseFrame + 3 }
        $desired = @(([int]$start.frame + 3), $releaseFrame, ($releaseFrame + 6), $middle, $endFrame, ($endFrame + 6), ($endFrame + 20), ($endFrame + 40))
        $images = @(Get-ChildItem -LiteralPath (Join-Path $root ('sequences/' + $case.Name)) -Filter '*.png' | Sort-Object Name)
        $selected = @(foreach ($frame in $desired) { $images | Sort-Object { [Math]::Abs([int]$_.BaseName - $frame) } | Select-Object -First 1 }) | Sort-Object Name
        $bitmap = [Drawing.Bitmap]::new(1600, 1416)
        $gfx = [Drawing.Graphics]::FromImage($bitmap)
        try {
            $gfx.Clear([Drawing.Color]::FromArgb(20, 40, 46))
            $gfx.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
            $gfx.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::Half
            $gfx.DrawString(($case.Name + ' / ' + $case.Focus + ' / source ' + $source), $font, [Drawing.Brushes]::White, 8, 6)
            for ($i = 0; $i -lt $selected.Count; $i++) {
                $x = ($i % 2) * 800; $y = 30 + [int][Math]::Floor($i / 2) * 346
                $img = [Drawing.Bitmap]::new($selected[$i].FullName)
                try { $gfx.DrawImage($img, [Drawing.Rectangle]::new($x,$y,800,320), 40,50,400,160,[Drawing.GraphicsUnit]::Pixel) } finally { $img.Dispose() }
                $n = [int]$selected[$i].BaseName
                $labels = @($events | Where-Object { [int]$_.frame -eq $n } | ForEach-Object { $_.Kind + '/' + $_.Outcome }) -join ' '
                $gfx.DrawString(('frame {0:D4}  t={1:F3}s  {2}' -f $n,($n / 60.0),$labels), $font, [Drawing.Brushes]::White, $x+8, $y+324)
            }
            $bitmap.Save((Join-Path $output ($case.Name + '.png')), [Drawing.Imaging.ImageFormat]::Png)
        } finally { $gfx.Dispose(); $bitmap.Dispose() }
    }
} finally { $font.Dispose() }


