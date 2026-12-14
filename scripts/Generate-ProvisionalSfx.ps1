param(
    [string]$OutputDirectory = (Join-Path $PSScriptRoot '../assets/audio/sfx'),
    [switch]$OverwriteExisting,
    [switch]$ExpansionOnly
)
$ErrorActionPreference = 'Stop'
# Deliberate offline tool. Never invoked by the build or the game.
if (-not ('ProvisionalSfx' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Collections.Generic;

public static class ProvisionalSfx
{
    public const int Rate = 44100;
    static double Sine(double phase) => Math.Sin(2 * Math.PI * phase);
    static double Triangle(double phase) => 2 / Math.PI * Math.Asin(Sine(phase));
    static double Sweep(double t, double duration, double from, double to) =>
        Sine(from * t + (to - from) * t * t / (2 * duration));
    static double Pop(double t, double start, double length, double pitch)
    {
        double u = t - start;
        return u < 0 || u >= length ? 0 : Sweep(u, length, pitch, pitch * 2.1) * Math.Sin(Math.PI * u / length) * Math.Exp(-u * 26);
    }
    public static Dictionary<string, byte[]> Generate()
    {
        string[] names = { "tackle/launch", "tackle/impact", "water-gun/launch", "water-gun/impact",
            "mud-slap/launch", "mud-slap/impact", "bubble/launch", "bubble/impact",
            "growl/launch", "tail-whip/launch", "dodge", "hit", "defeat",
            "leaves/launch", "leaves/impact", "embers/launch", "embers/impact", "claws/launch", "claws/impact", "glare/launch" };
        double[] lengths = { .16, .21, .32, .24, .28, .24, .40, .18, .55, .14, .13, .10, .62,
            .24, .18, .28, .20, .16, .18, .30 };
        var result = new Dictionary<string, byte[]>();
        for (int sound = 0; sound < names.Length; sound++)
        {
            double duration = lengths[sound], low = 0, smooth = 0;
            uint random = (uint)(258 + sound * 7919);
            double[] samples = new double[(int)Math.Round(duration * Rate)];
            for (int i = 0; i < samples.Length; i++)
            {
                random ^= random << 13; random ^= random >> 17; random ^= random << 5;
                double noise = random / (double)uint.MaxValue * 2 - 1;
                double t = i / (double)Rate, u = t / duration;
                low += .09 * (noise - low); smooth += .025 * (noise - smooth);
                double high = noise - low, value;
                switch (sound)
                {
                    case 0: value = low * (1 - u) + .14 * Sweep(t, duration, 340, 85) * Math.Exp(-t * 30); break;
                    case 1: value = .8 * Sweep(t, duration, 140, 42) * Math.Exp(-t * 18) + low * Math.Exp(-t * 35); break;
                    case 2: value = high * (.5 + .15 * Sine(t * 38)) * Math.Sin(Math.PI * u) + .09 * Sweep(t, duration, 2100, 850); break;
                    case 3: value = high * Math.Exp(-t * 17) + .3 * Pop(t, .025, .08, 600) + .25 * Pop(t, .08, .08, 850); break;
                    case 4: value = smooth * 2 * (1 - u) + .25 * Sweep(t + .0006 * Sine(t * 31), duration, 170, 65) * Math.Sin(Math.PI * u); break;
                    case 5: value = low * 1.5 * Math.Exp(-t * 16) + .4 * Sweep(t, duration, 95, 38) * Math.Exp(-t * 20); break;
                    case 6: value = Pop(t, 0, .10, 320) + Pop(t, .075, .11, 480) + Pop(t, .16, .11, 390) + Pop(t, .26, .12, 600); break;
                    case 7: value = .8 * Pop(t, 0, .055, 960) + .5 * Pop(t, .04, .06, 710) + high * .25 * Math.Exp(-t * 55); break;
                    case 8:
                        double phase = 88 * t - 21 * t * t + .07 * Sine(t * 13);
                        value = (Sine(phase) + .45 * Sine(phase * 2) + .2 * Triangle(phase * 3)) * (.8 + .2 * Sine(t * 19)) + smooth * .25;
                        break;
                    case 9: value = high * Math.Pow(Math.Sin(Math.PI * u), 2) + .12 * Sweep(t, duration, 1800, 300); break;
                    case 10: value = low * Math.Sin(Math.PI * u) + .08 * Sweep(t, duration, 440, 180); break;
                    case 11: value = high * Math.Exp(-t * 65) + .65 * Sweep(t, duration, 180, 65) * Math.Exp(-t * 45); break;
                    case 12: value = (Triangle(380 * t - 180 * t * t) * .7 + Sine(190 * t - 90 * t * t) * .3) * (1 - u); break;
                    case 13: value = high * (.4 + .6 * Math.Pow(Sine(t * 12), 2)) * Math.Sin(Math.PI * u) + .12 * Sweep(t, duration, 1600, 250); break;
                    case 14: value = high * Math.Exp(-t * 18) + .2 * Triangle(110 * t) * Math.Exp(-t * 20); break;
                    case 15: value = low * (1 - u) + .45 * Triangle(90 * t + 80 * t * t) * Math.Sin(Math.PI * u); break;
                    case 16: value = smooth * Math.Exp(-t * 23) + .2 * Sine(170 * t) * Math.Exp(-t * 32); break;
                    case 17: value = high * Math.Sin(Math.PI * u) * (.6 + .4 * Sine(t * 24)) + .15 * Sweep(t, duration, 2200, 700); break;
                    case 18: value = high * Math.Exp(-t * 16) + .25 * Sweep(t, duration, 500, 90) * Math.Exp(-t * 18); break;
                    default: value = (Sine(740 * t - 250 * t * t) + .35 * Sine(1110 * t - 375 * t * t)) * Math.Sin(Math.PI * u); break;
                }
                double fade = Math.Min(1, t / .005) * Math.Min(1, (duration - t - 1d / Rate) / .012);
                samples[i] = value * Math.Max(0, fade);
            }
            double mean = 0, peak = 0, square = 0;
            foreach (double sample in samples) mean += sample / samples.Length;
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] -= mean; peak = Math.Max(peak, Math.Abs(samples[i])); square += samples[i] * samples[i];
            }
            double gain = Math.Min(.16 / Math.Sqrt(square / samples.Length), .78 / peak);
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + samples.Length * 2);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16);
                writer.Write((short)1); writer.Write((short)1); writer.Write(Rate); writer.Write(Rate * 2);
                writer.Write((short)2); writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(samples.Length * 2);
                foreach (double sample in samples) writer.Write((short)Math.Round(sample * gain * 32767));
                result.Add(names[sound] + ".wav", stream.ToArray());
            }
        }
        return result;
    }
}
'@
}
$root = [IO.Path]::GetFullPath($OutputDirectory)
foreach ($sound in [ProvisionalSfx]::Generate().GetEnumerator()) {
    if ($ExpansionOnly -and $sound.Key -notmatch '^(leaves|embers|claws|glare)/') { continue }
    $path = Join-Path $root $sound.Key
    if ((Test-Path -LiteralPath $path) -and -not $OverwriteExisting) {
        Write-Output "Preservado: $($sound.Key)"
        continue
    }
    New-Item -ItemType Directory -Path (Split-Path $path) -Force | Out-Null
    $mode = if ($OverwriteExisting) { [IO.FileMode]::Create } else { [IO.FileMode]::CreateNew }
    $stream = [IO.File]::Open($path, $mode, [IO.FileAccess]::Write, [IO.FileShare]::None)
    try { $stream.Write($sound.Value, 0, $sound.Value.Length) } finally { $stream.Dispose() }
    Write-Output "Gerado: $($sound.Key)"
}
