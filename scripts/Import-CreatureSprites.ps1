# PLE-004.2: fixed, minimal normal-variant import. Never overwrites local resources.
$ErrorActionPreference = 'Stop'
$revision = 'b4fc2f503bb6a282f610d0cd579531eeed861238'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$manifestPath = Join-Path $root 'assets/provenance/imported-assets.json'
$client = [Net.Http.HttpClient]::new()
$client.DefaultRequestHeaders.UserAgent.ParseAdd('Battle-Creatures-Resource-Import')
try {
    $planned = @()
    foreach ($id in @('0252', '0255')) {
        $names = @('Idle','Walk','Attack','Charge','Hurt','Faint')
        if ($id -eq '0255') { $names += 'Shoot' }
        $files = @('AnimData.xml','credits.txt') + @($names | ForEach-Object {
            "$($_)-Anim.png"; "$($_)-Offsets.png"; "$($_)-Shadow.png"
        })
        $listing = $client.GetStringAsync("https://api.github.com/repos/PMDCollab/SpriteCollab/contents/sprite/$id`?ref=$revision").GetAwaiter().GetResult() | ConvertFrom-Json
        foreach ($file in $files) {
            $entry = @($listing | Where-Object { $_.name -ceq $file -and $_.type -eq 'file' })
            if ($entry.Count -ne 1) { throw "Missing source resource: $id/$file" }
            $relative = "assets/sprites/$id/$file"
            if (Test-Path -LiteralPath (Join-Path $root $relative)) { throw "Preserving existing file: $relative" }
            $planned += [pscustomobject]@{path=$relative; source="https://raw.githubusercontent.com/PMDCollab/SpriteCollab/$revision/sprite/$id/$file"; blob=$entry[0].sha}
        }
    }
    if ($planned.Count -ne 43 -or @($planned | Where-Object path -Like '*.png').Count -ne 39) { throw 'Unexpected inventory' }
    Write-Output 'Preflight: 39 PNG + 2 XML + 2 credits; all fixed source entries exist, no destination overwritten.'
    # Download/verify everything in memory before writing any resource or appending the manifest.
    $downloads = @()
    foreach ($entry in $planned) {
        [byte[]]$bytes = $client.GetByteArrayAsync($entry.source).GetAwaiter().GetResult()
        [byte[]]$header = [Text.Encoding]::ASCII.GetBytes("blob $($bytes.Length)`0")
        $blob = [Convert]::ToHexString([Security.Cryptography.SHA1]::HashData([byte[]]($header + $bytes))).ToLowerInvariant()
        if ($blob -cne $entry.blob) { throw "Git blob verification failed: $($entry.path)" }
        $downloads += [pscustomobject]@{path=$entry.path; bytes=$bytes; source=$entry.source; sha256=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))}
    }
    $manifest = [IO.File]::ReadAllText($manifestPath)
    $existing = @($manifest | ConvertFrom-Json)
    if (@($existing.path | Where-Object { $_ -in $planned.path }).Count) { throw 'Manifest already contains destination paths' }
    foreach ($entry in $downloads) {
        $destination = Join-Path $root $entry.path
        [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destination)) | Out-Null
        # CreateNew prevents races from replacing local work.
        $stream = [IO.File]::Open($destination, [IO.FileMode]::CreateNew)
        try { $stream.Write($entry.bytes) } finally { $stream.Dispose() }
    }
    $newEntries = @($downloads | Select-Object path,sha256,source) | ConvertTo-Json -Depth 4
    $append = $newEntries.Trim().Substring(1, $newEntries.Trim().Length - 2).Trim()
    $closing = $manifest.LastIndexOf(']')
    $updated = $manifest.Substring(0,$closing).TrimEnd() + ",`n" + $append + "`n]`n"
    [IO.File]::WriteAllText($manifestPath, $updated, [Text.UTF8Encoding]::new($false))
    Write-Output "Imported $($downloads.Count) byte-verified resources from $revision; historical manifest entries preserved."
}
finally { $client.Dispose() }
