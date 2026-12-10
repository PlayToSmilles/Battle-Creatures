param([string]$Evidence = (Join-Path $PSScriptRoot '../docs/evidence/ple003-2/verified'), [switch]$Movement)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath $Evidence).Path
$review = Get-Content -LiteralPath (Join-Path $root 'sequences/review.json') -Raw | ConvertFrom-Json
$failures = [Collections.Generic.List[string]]::new()
$previous = $null; $paused = 0; $aimChecks = 0; $collisionChecks = 0
$phaseChecks = 0; $facingChecks = 0; $speedChecks = 0; $launchChecks = 0
foreach ($sample in $review.samples) {
    if ($Movement) {
        foreach ($actor in @('player','enemy')) {
            $point = $sample.$actor
            if ($null -ne $point.move) {
                $phaseChecks++
                if ($point.MovementMultiplier -lt 0 -or $point.MovementMultiplier -gt 1 -or $point.animation -eq 'Walk') { $failures.Add("Invalid committed movement/pose: $($sample.scenario)/$($sample.frame)") }
                if ([Math]::Abs($point.aimX - $point.facingX) -gt .001 -or [Math]::Abs($point.aimY - $point.facingY) -gt .001) { $failures.Add('Committed facing differs from attack aim') }
                if ($previous -and $previous.scenario -eq $sample.scenario -and $previous.$actor.move -eq $point.move) {
                    $facingChecks++
                    if ($point.aimX -ne $previous.$actor.aimX -or $point.aimY -ne $previous.$actor.aimY) { $failures.Add('Committed attack redirected') }
                }
            } elseif ($point.MovementMultiplier -ne 1) { $failures.Add('Free movement is not full speed') }
        }
        if ($previous -and $previous.scenario -eq $sample.scenario -and $previous.player.move -and
            !($previous.player.move -eq 'tackle' -and $previous.player.state -eq 'Executing') -and !$sample.PausedThisUpdate -and
            $sample.player.KnockbackRemaining -eq 0 -and $previous.player.KnockbackRemaining -eq 0 -and $sample.scenario -ne 'autonomous-mudkip') {
            $speedChecks++
            $maximum = $sample.player.speed * $previous.player.MovementMultiplier + .01
            if ([Math]::Sqrt($sample.player.vx*$sample.player.vx + $sample.player.vy*$sample.player.vy) -gt $maximum) { $failures.Add("Voluntary speed exceeds phase factor: $($sample.scenario)/$($sample.frame)") }
        }
    }
    if ($sample.PausedThisUpdate -and $previous -and $previous.scenario -eq $sample.scenario) {
        $paused++
        if ($sample.Time -ne $previous.Time) { $failures.Add("Time advanced during stop: $($sample.scenario)/$($sample.frame)") }
        foreach ($actor in @('player','enemy')) {
            foreach ($property in @('x','y','HP','PhaseTime','KnockbackRemaining','animation','bodyFrame')) {
                if ($sample.$actor.$property -ne $previous.$actor.$property) { $failures.Add("Paused $actor.$property changed: $($sample.scenario)/$($sample.frame)") }
            }
        }
        if (($sample.projectiles | ConvertTo-Json -Compress -Depth 5) -ne ($previous.projectiles | ConvertTo-Json -Compress -Depth 5)) { $failures.Add('Projectile advanced during stop') }
    }
    if ($sample.scenario -eq 'aim-shake' -and ($sample.shakeX -ne 0 -or $sample.shakeY -ne 0)) {
        $aimChecks++
        if ([Math]::Abs($sample.pointerX + $sample.shakeX - 300) -gt .001 -or [Math]::Abs($sample.pointerY + $sample.shakeY - 130) -gt .001) { $failures.Add('Aim screen position drifted') }
    }
    foreach ($actor in @('player','enemy')) {
        $point = $sample.$actor; $collisionChecks++
        if ($point.x -lt 31.999 -or $point.x -gt 448.001 -or $point.y -lt 89.999 -or $point.y -gt 192.001) { $failures.Add("Outside bounds: $($sample.scenario)/$($sample.frame)") }
        foreach ($box in @(@(78,100,18,13),@(382,159,20,13))) {
            $nearX = [Math]::Clamp([double]$point.x, [double]$box[0], [double]($box[0]+$box[2]))
            $nearY = [Math]::Clamp([double]$point.y, [double]$box[1], [double]($box[1]+$box[3]))
            if ([Math]::Pow($point.x-$nearX,2)+[Math]::Pow($point.y-$nearY,2) -lt 63.99) { $failures.Add("Inside stone: $($sample.scenario)/$($sample.frame)") }
        }
    }
    if ([Math]::Pow($sample.player.x-$sample.enemy.x,2)+[Math]::Pow($sample.player.y-$sample.enemy.y,2) -lt 255.99) { $failures.Add("Bodies overlap: $($sample.scenario)/$($sample.frame)") }
    $previous = $sample
}
if ($Movement) {
    foreach ($event in @($review.events | Where-Object Kind -EQ 'launch')) {
        $state = $review.samples | Where-Object { $_.scenario -eq $event.scenario -and $_.frame -eq $event.frame } | Select-Object -First 1
        $actor = if ($event.SourceId -eq '0258') { $state.player } else { $state.enemy }
        if ($actor.KnockbackRemaining -eq 0) {
            $launchChecks++
            if ([Math]::Abs($actor.x-$event.x) -gt .001 -or [Math]::Abs($actor.y-$event.y) -gt .001) { $failures.Add('Projectile release did not use current emitter position') }
        }
    }
    $activeKnock = @($review.samples | Where-Object { $_.scenario -eq 'knockback-action' -and $_.player.move -and $_.player.KnockbackRemaining -gt 0 }).Count
    $movingPause = @($review.samples | Where-Object { $_.scenario -eq 'hitstop-moving' -and $_.PausedThisUpdate -and $_.player.move -and [Math]::Abs($_.player.vx) -gt 1 }).Count
    if ($activeKnock -eq 0 -or $movingPause -eq 0) { $failures.Add('Missing required active-action knockback/moving hitstop scenario') }
}
$rows = foreach ($case in $review.cases) {
    $source = if ($case.Focus -in @('bubble','tail-whip')) { '0007' } else { '0258' }
    [pscustomobject]@{ scenario=$case.Name; events=@($review.events | Where-Object { $_.scenario -eq $case.Name -and $_.MoveId -eq $case.Focus -and $_.SourceId -eq $source } | Select-Object frame,Kind,Outcome,HpLost,TargetId) }
}
$rows | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $root 'event-audit.json')
[pscustomobject]@{ completed=$review.completed; cases=@($review.cases).Count; resetClearChecks=$review.resetClearChecks; impactResetChecks=$review.impactResetChecks;
    frames=@($review.samples).Count; pausedFramesVerified=$paused; aimShakeFramesVerified=$aimChecks; geometryPointsVerified=$collisionChecks;
    committedPhaseChecks=$phaseChecks; committedDirectionChecks=$facingChecks; voluntarySpeedChecks=$speedChecks; currentEmitterLaunchChecks=$launchChecks;
    images=@(Get-ChildItem -LiteralPath (Join-Path $root 'sequences') -Recurse -Filter '*.png').Count; failures=@($failures) } |
    ConvertTo-Json -Depth 4 | Tee-Object -FilePath (Join-Path $root 'audit.json')
if ($failures.Count -gt 0) { throw "Runtime audit failed: $($failures.Count)" }


