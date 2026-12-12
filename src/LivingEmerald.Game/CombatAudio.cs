using LivingEmerald.Core;
using Microsoft.Xna.Framework.Audio;

namespace LivingEmerald.Game;

// One consumer of CombatEvent. The Core and batch runner never create or reference this object.
internal sealed class CombatAudio(string assets, Func<Stream, SoundEffect>? loadSound = null) : IDisposable
{
    public const int MaxVoices = 4;
    private static readonly Dictionary<(string Kind, string Move), string> routes = new()
    {
        [("execute", "impact")] = "tackle/launch.wav",
        [("launch", "water")] = "water-gun/launch.wav",
        [("launch", "mud")] = "mud-slap/launch.wav",
        [("launch", "bubbles")] = "bubble/launch.wav",
        [("wave", "voice")] = "growl/launch.wav",
        [("wave", "tail")] = "tail-whip/launch.wav",
        [("hit", "impact")] = "tackle/impact.wav",
        [("hit", "water")] = "water-gun/impact.wav",
        [("hit", "mud")] = "mud-slap/impact.wav",
        [("hit", "bubbles")] = "bubble/impact.wav",
        [("launch", "leaves")] = "leaves/launch.wav",
        [("hit", "leaves")] = "leaves/impact.wav",
        [("launch", "embers")] = "embers/launch.wav",
        [("hit", "embers")] = "embers/impact.wav",
        [("execute", "claws")] = "claws/launch.wav",
        [("hit", "claws")] = "claws/impact.wav",
        [("wave", "glare")] = "glare/launch.wav",
        [("execute", "contact")] = "tackle/launch.wav",
        [("hit", "contact")] = "hit.wav"
    };
    internal static bool Supports(string set) => set == "silent" || routes.Keys.Any(key => key.Move == set);
    public static IEnumerable<string> Paths => routes.Values.Concat(["dodge.wav", "hit.wav", "defeat.wav"]).Distinct();
    private readonly Dictionary<string, SoundEffect?> clips = [];
    private readonly List<SoundEffectInstance> voices = [];
    private HashSet<CombatEvent> seen = new(ReferenceEqualityComparer.Instance);
    private bool enabled = true, paused;
    private float volume = .7f;
    public bool DeviceAvailable { get; private set; } = true;
    public int Requested { get; private set; }
    public int Played { get; private set; }
    public int FailedAssets { get; private set; }
    public int ActiveVoices => voices.Count;
    public bool Paused => paused;
    public bool Enabled
    {
        get => enabled;
        set { enabled = value; if (!value) ClearVoices(); }
    }
    public float Volume
    {
        get => volume;
        set
        {
            if (!float.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value));
            volume = Math.Clamp(value, 0, 1);
            if (volume == 0) ClearVoices();
            else Guard(() => { foreach (var voice in voices) voice.Volume = volume / MaxVoices; });
        }
    }
    public string Status => !Enabled ? "F2 SOM OFF  F3-/F4+" : !DeviceAvailable ? "F2 SOM INDISPONIVEL" :
        $"F2 SOM {(int)MathF.Round(Volume * 100)}%  F3-/F4+";

    internal static string? CueFor(CombatEvent e)
    {
        if (e.Kind == "dodge") return "dodge.wav";
        if (e.Kind == "finish") return "defeat.wav";
        if (e.Kind == "hit" && !(e.HpLost > 0)) return null;
        if (e.Presentation?.SoundSet == "silent") return null;
        return routes.TryGetValue((e.Kind, e.Presentation?.SoundSet ?? ""), out var path) ? path :
            e.Kind == "hit" && e.HpLost > 0 ? "hit.wav" : null;
    }

    public void Consume(IReadOnlyList<CombatEvent> events)
    {
        // Identity, not record equality: two real identical impacts are still two events.
        // Keep only the current batch, so references cannot accumulate over a long battle.
        var previous = seen;
        seen = new(ReferenceEqualityComparer.Instance);
        Prune();
        foreach (var e in events)
        {
            if (!seen.Add(e) || previous.Contains(e) || !Enabled || paused || Volume == 0) continue;
            if (CueFor(e) is not { } path) continue;
            Requested++;
            if (!Play(path) && DeviceAvailable && e.Kind == "hit" && e.HpLost > 0 && path != "hit.wav")
                Play("hit.wav"); // Fallback replaces a missing specific impact; never layers with it.
        }
    }

    private SoundEffect? Load(string path)
    {
        if (clips.TryGetValue(path, out var clip)) return clip;
        try
        {
            string file = SpeciesData.ResolveAsset(assets, "audio/sfx/" + path);
            using var stream = File.OpenRead(file);
            clip = loadSound != null ? loadSound(stream) : SoundEffect.FromStream(stream);
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            FailedAssets++;
        }
        catch (Exception error) when (Recoverable(error)) { DisableDevice(); }
        clips[path] = clip;
        return clip;
    }

    private bool Play(string path)
    {
        if (!DeviceAvailable) return false;
        var clip = Load(path);
        if (clip == null || !DeviceAvailable) return false;
        SoundEffectInstance? voice = null;
        try
        {
            if (voices.Count == MaxVoices)
            {
                voices[0].Stop(); voices[0].Dispose(); voices.RemoveAt(0);
            }
            voice = clip.CreateInstance();
            // Fixed headroom bounds a four-voice mix even with full-scale replacement WAVs.
            voice.Volume = Volume / MaxVoices;
            voice.Play(); voices.Add(voice); Played++;
            return true;
        }
        catch (Exception error) when (Recoverable(error))
        {
            try { voice?.Dispose(); } catch (Exception cleanup) when (Recoverable(cleanup)) { }
            DisableDevice();
            return false;
        }
    }

    private void Prune() => Guard(() =>
    {
        for (int i = voices.Count - 1; i >= 0; i--)
            if (voices[i].State == SoundState.Stopped) { voices[i].Dispose(); voices.RemoveAt(i); }
    });

    public void SetPaused(bool value)
    {
        if (paused == value) return;
        paused = value;
        Guard(() =>
        {
            foreach (var voice in voices)
                if (paused) voice.Pause(); else voice.Resume();
        });
    }

    public void Clear() { ClearVoices(); seen.Clear(); }
    private void ClearVoices()
    {
        foreach (var voice in voices)
            try { voice.Stop(); voice.Dispose(); } catch (Exception error) when (Recoverable(error)) { }
        voices.Clear();
    }
    private void DisableDevice() { DeviceAvailable = false; ClearVoices(); }
    private void Guard(Action action)
    {
        if (!DeviceAvailable) return;
        try { action(); } catch (Exception error) when (Recoverable(error)) { DisableDevice(); }
    }
    // Contain failures strictly at the optional native audio boundary, including lost devices.
    private static bool Recoverable(Exception error) => error is not (OutOfMemoryException or StackOverflowException);
    public void Dispose()
    {
        Clear();
        foreach (var clip in clips.Values)
            try { clip?.Dispose(); } catch (Exception error) when (Recoverable(error)) { }
        clips.Clear();
    }
}
