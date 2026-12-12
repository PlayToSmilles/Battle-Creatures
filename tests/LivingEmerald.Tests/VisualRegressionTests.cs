using System.Numerics;
using System.Security.Cryptography;
using LivingEmerald.Core;
using Xunit;
using Xunit.Abstractions;

namespace LivingEmerald.Tests;

public sealed class VisualRegressionTests(ITestOutputHelper output)
{
    [Fact]
    public void ApprovedStageMigrationReplayRemainsDeterministic()
    {
        string digest = ReplayDigest(configuredMovement: false, previousEffects: true, historicalHp: 160);
        output.WriteLine(digest);
        // PLE-003.6B: approved 0.7 -> 2/3, stacking and real stage notifications. See the report's neutral old/new replay.
        Assert.Equal("66661B4A00D01C694CABC784DEDB77C7C6101A956EB084C07D4E4D93F49D5632", digest);
    }

    [Fact]
    public void CanonicalAccuracyReplayIsUnchangedByTheElementChart()
    {
        // Captured from the approved PLE-003.6C.1 build with current movement and impact physics.
        Assert.Equal("E65A664AE2673B05327ECAA49092F0A10FA5F86209303D9A49DE6965DE27ADCE",
            ReplayDigest(impactPhysicsEnabled: true, historicalHp: 160));
    }

    internal static string ReplayDigest(Action<Battle>? present = null, bool impactPhysicsEnabled = false, bool configuredMovement = true, bool previousEffects = false,
        int? historicalHp = null)
    {
        string assets = Path.Combine(AppContext.BaseDirectory, "assets");
        var moves = MoveData.Load(Path.Combine(assets, "moves.json"));
        if (previousEffects)
        {
            moves["mud-slap"] = moves["mud-slap"] with { Debuff = AttributeKind.Speed, DebuffDuration = 3 };
            moves["bubble"] = moves["bubble"] with { Debuff = null, DebuffDuration = 0, StageDelta = 0, DebuffChance = 100 };
        }
        if (!configuredMovement) moves = moves.ToDictionary(p => p.Key, p => p.Value with { Movement = new() });
        var b = new Battle(new(new(24, 82, 432, 118), [new(78, 100, 18, 13), new(382, 159, 20, 13)]), moves,
            BattleSpecies.Player(historicalHp), BattleSpecies.Enemy(historicalHp), new(163.2f, 143.1f), new(316.8f, 124.2f),
            impactPhysicsEnabled: impactPhysicsEnabled); // Keep the original golden replay; test new impact physics separately.
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        void Vector(Vector2 p) { writer.Write(p.X); writer.Write(p.Y); }
        void FighterState(Fighter f)
        {
            Vector(f.Position); Vector(f.Velocity); Vector(f.Facing); Vector(f.Aim);
            writer.Write(f.HP); writer.Write((int)f.State); writer.Write(f.PhaseTime);
            writer.Write(f.PendingSlot ?? -1); writer.Write(f.Active?.Definition.Id ?? "");
            foreach (var m in f.Moves) { writer.Write(m.PP); writer.Write(m.Cooldown); }
            foreach (var e in f.Effects) { writer.Write((int)e.Kind); writer.Write(StatEffect.Factor(e.Stage)); writer.Write(e.Remaining); }
            writer.Write(-1);
        }
        for (int i = 0; i < 2400; i++)
        {
            if (i == 1800) b.Reset();
            if (i is 800 or 1400) b.ToggleControl();
            b.SetManualMovement(i < 300 ? new(1, -.5f) : Vector2.Zero);
            b.SetManualAim(new(MathF.Cos(i * .01f), MathF.Sin(i * .01f)));
            if (i % 120 == 0) b.Order(i / 120 % 4);
            b.Update(1f / 60);
            FighterState(b.Player); FighterState(b.Enemy);
            writer.Write(b.Hits); writer.Write(b.Misses); writer.Write((int)b.ControlMode);
            foreach (var p in b.Projectiles)
            { writer.Write(p.Move.Id); Vector(p.Position); Vector(p.Direction); writer.Write(p.Distance); }
            writer.Write("end-shots");
            // Added execution notifications carry presentation timing, not changes to this golden combat replay.
            foreach (var e in b.Events.Where(e => e.Kind != "execute"))
            { writer.Write(e.Kind); writer.Write(e.Text); Vector(e.Position); writer.Write((int)e.Element); }
            writer.Write("end-events");
            present?.Invoke(b);
            b.Events.Clear();
        }
        return Convert.ToHexString(SHA256.HashData(stream.ToArray()));
    }
}
