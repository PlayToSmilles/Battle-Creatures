using System.Numerics;
using System.Security.Cryptography;
using LivingEmerald.Core;
using Xunit;
using Xunit.Abstractions;

namespace LivingEmerald.Tests;

public sealed class VisualRegressionTests(ITestOutputHelper output)
{
    [Fact]
    public void StageMigrationScenarioWithStrategicOpponentRemainsDeterministic()
    {
        string digest = ReplayDigest(configuredMovement: false, previousEffects: true, historicalHp: 160);
        output.WriteLine(digest);
        // The previous signatures and the first differences appear in the PLE-004.6B report.
        Assert.Equal("5521DD713B701D87FCDFBD3672DCEDC68E4901F99309FAD0F2E13E627565C038", digest);
    }

    [Fact]
    public void AccuracyScenarioWithStrategicOpponentRemainsDeterministic()
    {
        Assert.Equal("7EFC9C3A78D8A2FCE1A4B641164E5C52B522C465923D71FBA77FEF632BFC23F8",
            ReplayDigest(impactPhysicsEnabled: true, historicalHp: 160));
    }

    [Fact]
    public void ControlToggleReplayWithAStationaryRivalRemainsDeterministic()
    {
        // PLE-004.6C changes the positional comparison on the first autonomous update.
        Assert.Equal("4E2BD314C6224184CAF5FCD7CB924113450B7B15A4014F047009B83E39B15EDB",
            ReplayDigest(impactPhysicsEnabled: true, historicalHp: 160, stationaryTarget: true));
    }

    [Fact]
    public void ManualExecutorReplayMatchesThePreviousVersion()
    {
        Assert.Equal("568123DDF60B5923327268F752BCE3DC699D27ECAE8F6378D566227E00085BFD",
            ReplayDigest(impactPhysicsEnabled: true, historicalHp: 160, stationaryTarget: true, manualOnly: true));
    }

    internal static string ReplayDigest(Action<Battle>? present = null, bool impactPhysicsEnabled = false, bool configuredMovement = true, bool previousEffects = false,
        int? historicalHp = null, bool stationaryTarget = false, bool manualOnly = false)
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
            impactPhysicsEnabled: impactPhysicsEnabled);
        if (stationaryTarget) CombatTests.FreezeEnemy(b);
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
            if (i == 1800)
            {
                b.Reset();
                if (stationaryTarget) CombatTests.FreezeEnemy(b);
            }
            if (!manualOnly && (i is 800 or 1400)) b.ToggleControl();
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
