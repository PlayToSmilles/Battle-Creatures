using System.Numerics;
using System.Security.Cryptography;
using LivingEmerald.Core;
using LivingEmerald.Game;
using Microsoft.Xna.Framework.Audio;
using Xunit;

namespace LivingEmerald.Tests;

public sealed class AudioTests
{
    private static string Assets => Path.Combine(AppContext.BaseDirectory, "assets");
    private static readonly Dictionary<string, MoveDefinition> catalog = MoveData.Load(Path.Combine(Assets, "moves.json"));
    private static CombatEvent Event(string kind, string move = "", int? hp = null) =>
        new(kind, Vector2.Zero, Element.Normal, MoveId: move, HpLost: hp, Presentation: catalog.GetValueOrDefault(move)?.Presentation);

    [Theory]
    [InlineData("execute", "tackle", null, "tackle/launch.wav")]
    [InlineData("launch", "water-gun", null, "water-gun/launch.wav")]
    [InlineData("launch", "mud-slap", null, "mud-slap/launch.wav")]
    [InlineData("launch", "bubble", null, "bubble/launch.wav")]
    [InlineData("wave", "growl", null, "growl/launch.wav")]
    [InlineData("wave", "tail-whip", null, "tail-whip/launch.wav")]
    [InlineData("hit", "tackle", 8, "tackle/impact.wav")]
    [InlineData("hit", "water-gun", 5, "water-gun/impact.wav")]
    [InlineData("hit", "mud-slap", 5, "mud-slap/impact.wav")]
    [InlineData("hit", "bubble", 5, "bubble/impact.wav")]
    [InlineData("dodge", "", null, "dodge.wav")]
    [InlineData("hit", "future-move", 5, "hit.wav")]
    [InlineData("finish", "", null, "defeat.wav")]
    public void EachActualEventSelectsASingleSpecificOrFallbackSound(string kind, string move, int? hp, string file) =>
        Assert.Equal(file, CombatAudio.CueFor(Event(kind, move, hp)));

    [Theory]
    [InlineData("prepare", "tackle", null)]
    [InlineData("prepare", "water-gun", null)]
    [InlineData("miss", "tackle", null)]
    [InlineData("miss", "water-gun", null)]
    [InlineData("hit", "growl", 0)]
    [InlineData("hit", "tail-whip", 0)]
    [InlineData("hit", "water-gun", 0)]
    public void PreparationMissesAndNonDamageNeverInventAnImpact(string kind, string move, int? hp) =>
        Assert.Null(CombatAudio.CueFor(Event(kind, move, hp)));

    [Fact]
    public void ConsumingSameEventTwiceDoesNotReplayButEqualIndependentHitsDo()
    {
        using var audio = new CombatAudio(Assets, _ => null!);
        var hit = Event("hit", "water-gun", 5);
        audio.Consume([hit, hit]); Assert.Equal(1, audio.Requested);
        audio.Consume([hit]); Assert.Equal(1, audio.Requested);
        audio.Consume([hit with { }]); Assert.Equal(2, audio.Requested);
        audio.Clear(); audio.Consume([hit]); Assert.Equal(3, audio.Requested);
    }

    [Fact]
    public void MutePauseAndZeroVolumeDiscardEventsInsteadOfQueuingThem()
    {
        int loads = 0;
        using var audio = new CombatAudio(Assets, _ => { loads++; return null!; });
        var muted = Event("launch", "water-gun");
        audio.Enabled = false; audio.Consume([muted]);
        audio.Enabled = true; audio.Consume([muted]);
        audio.SetPaused(true); var paused = Event("dodge"); audio.Consume([paused]);
        audio.SetPaused(false); audio.Consume([paused]);
        audio.Volume = 0; var silent = Event("finish"); audio.Consume([silent]);
        audio.Volume = 1; audio.Consume([silent]);
        Assert.Equal(0, audio.Requested); Assert.Equal(0, loads);
        audio.Consume([Event("dodge")]); Assert.Equal(1, loads);
        Assert.Equal(1, audio.Requested);
        audio.Volume = 2; Assert.Equal(1, audio.Volume);
        audio.Volume = -1; Assert.Equal(0, audio.Volume);
        Assert.Throws<ArgumentOutOfRangeException>(() => audio.Volume = float.NaN);
    }

    [Fact]
    public void MissingAndInvalidAssetsAreOptionalAndOnlyAttemptedOncePerSession()
    {
        string directory = TemporaryAssets();
        try
        {
            using var missing = new CombatAudio(directory, _ => throw new Exception("Must not open a nonexistent file"));
            missing.Consume([Event("dodge"), Event("dodge")]);
            Assert.Equal(1, missing.FailedAssets); Assert.Equal(0, missing.Played);
            Assert.True(missing.DeviceAvailable);
            File.WriteAllText(Path.Combine(directory, "audio", "sfx", "dodge.wav"), "not a WAV");
            using var invalid = new CombatAudio(directory, _ => throw new InvalidDataException("Invalid WAV"));
            invalid.Consume([Event("dodge"), Event("dodge")]);
            Assert.Equal(1, invalid.FailedAssets); Assert.Equal(0, invalid.Played);
            Assert.True(invalid.DeviceAvailable);
        }
        finally { Directory.Delete(directory, recursive: true); }
    }

    [Fact]
    public void LostOrUnavailableDeviceCannotPreventCombatFromAdvancing()
    {
        int attempts = 0;
        using var audio = new CombatAudio(Assets, _ => { attempts++; throw new NoAudioHardwareException("No test device"); });
        var b = ImpactTests.Create(); b.Order(1);
        for (int i = 0; i < 180; i++)
        {
            b.Update(Battle.FixedStepSeconds); audio.Consume(b.Events); b.Events.Clear();
        }
        Assert.Equal(1, attempts); Assert.False(audio.DeviceAvailable);
        Assert.Equal(0, audio.Played); Assert.Equal(0, audio.ActiveVoices);
        Assert.True(b.Enemy.HP < b.Enemy.MaxHP);
        audio.Clear(); audio.SetPaused(true); audio.Volume = .2f; audio.Enabled = false;
    }

    [Fact]
    public void RestartedAudioReadsReplacementExternalWavWithoutRecompilation()
    {
        string directory = TemporaryAssets();
        try
        {
            string file = Path.Combine(directory, "audio", "sfx", "dodge.wav");
            File.Copy(Path.Combine(Assets, "audio", "sfx", "dodge.wav"), file);
            var hashes = new List<string>();
            SoundEffect Read(Stream stream) { hashes.Add(Convert.ToHexString(SHA256.HashData(stream))); return null!; }
            using (var audio = new CombatAudio(directory, Read)) audio.Consume([Event("dodge")]);
            File.Copy(Path.Combine(Assets, "audio", "sfx", "hit.wav"), file, overwrite: true);
            using (var audio = new CombatAudio(directory, Read)) audio.Consume([Event("dodge")]);
            Assert.Equal(2, hashes.Count); Assert.NotEqual(hashes[0], hashes[1]);
        }
        finally { Directory.Delete(directory, recursive: true); }
    }

    [Fact]
    public void GeneratedResourcesAreDistinctMono44100Pcm16WithBoundedPeaksAndSimilarRms()
    {
        var hashes = new HashSet<string>(); var levels = new List<double>();
        Assert.Equal(20, CombatAudio.Paths.Count());
        foreach (string relative in CombatAudio.Paths)
        {
            string file = SpeciesData.ResolveAsset(Assets, "audio/sfx/" + relative);
            byte[] bytes = File.ReadAllBytes(file);
            Assert.True(hashes.Add(Convert.ToHexString(SHA256.HashData(bytes))));
            using var reader = new BinaryReader(new MemoryStream(bytes));
            Assert.Equal("RIFF", new string(reader.ReadChars(4))); Assert.Equal(bytes.Length - 8, reader.ReadInt32());
            Assert.Equal("WAVEfmt ", new string(reader.ReadChars(8))); Assert.Equal(16, reader.ReadInt32());
            Assert.Equal(1, reader.ReadInt16()); Assert.Equal(1, reader.ReadInt16());
            Assert.Equal(44100, reader.ReadInt32()); Assert.Equal(88200, reader.ReadInt32());
            Assert.Equal(2, reader.ReadInt16()); Assert.Equal(16, reader.ReadInt16());
            Assert.Equal("data", new string(reader.ReadChars(4))); Assert.Equal(bytes.Length - 44, reader.ReadInt32());
            double peak = 0, square = 0; int longestSilence = 0, silence = 0;
            while (reader.BaseStream.Position < bytes.Length)
            {
                short sample = reader.ReadInt16(); double value = sample / 32768d;
                peak = Math.Max(peak, Math.Abs(value)); square += value * value;
                silence = sample == 0 ? silence + 1 : 0; longestSilence = Math.Max(longestSilence, silence);
            }
            levels.Add(Math.Sqrt(square / ((bytes.Length - 44) / 2)));
            Assert.InRange(peak, .1, .79); Assert.InRange(longestSilence, 0, 2205);
        }
        Assert.InRange(levels.Max() / levels.Min(), 1, 1.4);
    }

    [Fact]
    public void DodgeAndTackleNotifyOnlyWhenTheyActuallyStartNotOnOrderOrHitstop()
    {
        var b = ImpactTests.Create(); Assert.True(b.TryManualDodge()); Assert.False(b.TryManualDodge());
        Assert.Single(b.Events, e => e.Kind == "dodge"); b.Reset();
        b.Order(0); Assert.DoesNotContain(b.Events, e => e.Kind == "execute");
        for (int i = 0; i < 120; i++) b.Update(Battle.FixedStepSeconds);
        Assert.Single(b.Events, e => e.Kind == "execute" && e.MoveId == "tackle");
        var effect = b.Events.Single(e => e.Kind == "execute");
        Assert.Equal(b.Player.CombatantId, effect.SourceCombatantId);
    }

    [Fact]
    public void AudioConsumerCannotChangeReplayOrBatchSimulationResults()
    {
        using var audio = new CombatAudio(Assets, _ => throw new NoAudioHardwareException("No test device"));
        string expected = VisualRegressionTests.ReplayDigest();
        Assert.Equal(expected, VisualRegressionTests.ReplayDigest(b => audio.Consume(b.Events)));
        var moves = MoveData.Load(Path.Combine(Assets, "moves.json"));
        var simulation = new BattleSimulation(new(2, 258, 10), new(new(0, 0, 480, 270), [], 160, 130, 210, 130),
            moves, BattleSpecies.Player(), BattleSpecies.Enemy());
        int before = audio.Requested;
        var result = simulation.Run();
        Assert.Equal(2, result.Battles.Length); Assert.Equal(before, audio.Requested);
        Assert.DoesNotContain(typeof(Battle).Assembly.GetReferencedAssemblies(), a => a.Name!.Contains("MonoGame"));
    }

    private static string TemporaryAssets()
    {
        string path = Path.Combine(Path.GetTempPath(), "living-emerald-audio-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(path, "audio", "sfx"));
        return path;
    }
}
