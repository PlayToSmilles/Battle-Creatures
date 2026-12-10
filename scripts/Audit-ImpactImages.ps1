param([string]$Evidence = (Join-Path $PSScriptRoot '../docs/evidence/ple003-2/verified'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = (Resolve-Path -LiteralPath $Evidence).Path
$review = Get-Content -LiteralPath (Join-Path $root 'sequences/review.json') -Raw | ConvertFrom-Json
$hit = $review.events | Where-Object { $_.scenario -eq 'aim-shake' -and $_.Kind -eq 'hit' } | Select-Object -First 1
$hashes = @(); $cursor = @()
$regions = @([Drawing.Rectangle]::new(0,0,480,40), [Drawing.Rectangle]::new(0,200,480,70),
    [Drawing.Rectangle]::new(12,47,138,29), [Drawing.Rectangle]::new(330,47,138,29))
foreach ($frame in @([int]$hit.frame, ([int]$hit.frame+1), ([int]$hit.frame+3))) {
    $bitmap = [Drawing.Bitmap]::new((Join-Path $root ('sequences/aim-shake/{0:D4}.png' -f $frame)))
    try {
        $pixel = $bitmap.GetPixel(300,130)
        $cursor += [pscustomobject]@{frame=$frame; r=$pixel.R; g=$pixel.G; b=$pixel.B; correct=($pixel.R -eq 242 -and $pixel.G -eq 236 -and $pixel.B -eq 208)}
        $row = foreach ($rectangle in $regions) {
            $crop = $bitmap.Clone($rectangle, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
            $stream = [IO.MemoryStream]::new()
            try { $crop.Save($stream, [Drawing.Imaging.ImageFormat]::Png); [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream.ToArray())) }
            finally { $stream.Dispose(); $crop.Dispose() }
        }
        $hashes += [pscustomobject]@{frame=$frame; regions=@($row)}
    } finally { $bitmap.Dispose() }
}
$stable = ($hashes[0].regions -join ',') -eq ($hashes[1].regions -join ',') -and ($hashes[0].regions -join ',') -eq ($hashes[2].regions -join ',')
[pscustomobject]@{hudStableDuringShake=$stable; hudHashes=$hashes; cursor=$cursor} | ConvertTo-Json -Depth 6 | Tee-Object (Join-Path $root 'image-audit.json')
if (!$stable -or @($cursor | Where-Object { !$_.correct }).Count -gt 0) { throw 'HUD/cursor image audit failed' }

