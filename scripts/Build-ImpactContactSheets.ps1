param([string]$Evidence = (Join-Path $PSScriptRoot '../docs/evidence/ple003-2/verified'), [switch]$Movement)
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
        $desired = @(($endFrame - 3), $endFrame, ($endFrame + 1), ($endFrame + 3), ($endFrame + 6), ($endFrame + 9), ($endFrame + 18), ($endFrame + 40))
        if ($case.Name -eq 'consecutive') {
            $events = @($review.events | Where-Object { $_.scenario -eq $case.Name })
            $hits = @($events | Where-Object { $_.Kind -eq 'hit' -and $_.HpLost -gt 0 } | Select-Object -First 4)
            $desired = @(foreach ($hit in $hits) { [int]$hit.frame; [int]$hit.frame + 3 })
        }
        if ($Movement) {
            $actor = if ($source -eq '0007') { 'enemy' } else { 'player' }
            $states = @($review.samples | Where-Object { $_.scenario -eq $case.Name })
            $recovery = $states | Where-Object { $_.$actor.move -eq $case.Focus -and $_.$actor.state -eq 'Recovering' } | Select-Object -First 1
            $complete = $states | Where-Object { $_.frame -gt $start.frame -and $null -eq $_.$actor.move } | Select-Object -First 1
            $recoveryFrame = if ($recovery) { [int]$recovery.frame } else { $releaseFrame + 30 }
            $completeFrame = if ($complete) { [int]$complete.frame } else { $releaseFrame + 50 }
            $desired = @(([int]$start.frame + 2), ($releaseFrame - 3), $releaseFrame, ($releaseFrame + 6), ($releaseFrame + 18), $recoveryFrame, ($completeFrame + 1), ($completeFrame + 18))
            if ($case.Name -in @('knockback-action','hitstop-moving')) {
                $events = @($review.events | Where-Object { $_.scenario -eq $case.Name })
                $incoming = $events | Where-Object { $_.Kind -eq 'hit' -and $_.HpLost -gt 0 -and $_.TargetId -eq '0258' } | Select-Object -First 1
                $at = [int]$incoming.frame
                $desired = @(($at - 3), $at, ($at + 1), ($at + 3), ($at + 6), ($at + 12), ($at + 24), ($completeFrame + 1))
            }
            if ($case.Name -eq 'reset-action') { $desired = @(30,39,42,45,48,54,72,96) }
        }
        $images = @(Get-ChildItem -LiteralPath (Join-Path $root ('sequences/' + $case.Name)) -Filter '*.png' | Sort-Object Name)
        $selected = @(foreach ($frame in $desired) { $images | Sort-Object { [Math]::Abs([int]$_.BaseName - $frame) } | Select-Object -First 1 }) | Sort-Object Name
        $bitmap = [Drawing.Bitmap]::new(1920, 1416)
        $gfx = [Drawing.Graphics]::FromImage($bitmap)
        try {
            $gfx.Clear([Drawing.Color]::FromArgb(20, 40, 46))
            $gfx.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
            $gfx.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::Half
            $gfx.DrawString(($case.Name + ' / ' + $case.Focus + ' / source ' + $source), $font, [Drawing.Brushes]::White, 8, 6)
            for ($i = 0; $i -lt $selected.Count; $i++) {
                $x = ($i % 2) * 960; $y = 30 + [int][Math]::Floor($i / 2) * 346
                $img = [Drawing.Bitmap]::new($selected[$i].FullName)
                try { $gfx.DrawImage($img, [Drawing.Rectangle]::new($x,$y,960,320), 0,50,480,160,[Drawing.GraphicsUnit]::Pixel) } finally { $img.Dispose() }
                $n = [int]$selected[$i].BaseName
                $labels = @($events | Where-Object { [int]$_.frame -eq $n } | ForEach-Object { $_.Kind + '/' + $_.Outcome }) -join ' '
                $gfx.DrawString(('frame {0:D4}  t={1:F3}s  {2}' -f $n,($n / 60.0),$labels), $font, [Drawing.Brushes]::White, $x+8, $y+324)
            }
            $bitmap.Save((Join-Path $output ($case.Name + '.png')), [Drawing.Imaging.ImageFormat]::Png)
        } finally { $gfx.Dispose(); $bitmap.Dispose() }
    }
} finally { $font.Dispose() }







