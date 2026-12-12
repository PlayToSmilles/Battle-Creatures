using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using LivingEmerald.Core;
using LivingEmerald.Game;
using LivingEmerald.Game.VisualEffects;
using Microsoft.Xna.Framework.Input;
using Xunit;
using Rectangle = Microsoft.Xna.Framework.Rectangle;

namespace LivingEmerald.Tests;

public sealed class AttributeStageTests
{
    private static string MovePath => Path.Combine(BattleSpecies.Assets, "moves.json");
    private const float Dt = Battle.FixedStepSeconds;

    [Theory]
    [InlineData(-2, .5f)] [InlineData(-1, 2f / 3)] [InlineData(0, 1f)]
    [InlineData(1, 1.5f)] [InlineData(2, 2f)]
    public void AllFiveAttributesUseOneStageCurveWithoutChangingBase(int stage, float factor)
    {
        var actor = ImpactTests.Create().Player;
        int initialHp = actor.MaxHP;
        foreach (var kind in Enum.GetValues<AttributeKind>().Where(kind => kind != AttributeKind.Accuracy))
        {
            float before = actor.BaseAttribute(kind);
            if (stage != 0) actor.ApplyEffect(kind, stage, 7);
            Assert.Equal(stage, actor.Stage(kind));
            Assert.Equal(factor, actor.Multiplier(kind));
            Assert.Equal(before * factor, actor.Effective(kind));
            Assert.Equal(before, actor.BaseAttribute(kind));
        }
        Assert.Equal(initialHp, actor.MaxHP); Assert.Equal(initialHp, actor.HP);
        Assert.Equal(stage == 0 ? 0 : 5, actor.Effects.Count);
    }

    [Fact]
    public void AlgebraicStackingSaturatesWithoutDebtAndKeepsOneTimer()
    {
        var a = ImpactTests.Create().Player;
        Assert.Equal(StatChangeKind.Changed, a.ApplyEffect(AttributeKind.Attack, -1, 7).Kind);
        a.Tick(2);
        a.ApplyEffect(AttributeKind.Attack, -1, 3);
        Assert.Equal(-2, a.Stage(AttributeKind.Attack)); Assert.Equal(5, a.EffectRemaining(AttributeKind.Attack));
        var capped = a.ApplyEffect(AttributeKind.Attack, -2, 9);
        Assert.Equal(StatChangeKind.Renewed, capped.Kind); Assert.Equal(-2, capped.Stage);
        Assert.Equal("ATK-2 RENOVA", capped.Caption);
        Assert.Equal(9, a.EffectRemaining(AttributeKind.Attack)); Assert.Single(a.Effects);
        a.ApplyEffect(AttributeKind.Attack, 1, 2);
        Assert.Equal(-1, a.Stage(AttributeKind.Attack)); Assert.Equal(9, a.EffectRemaining(AttributeKind.Attack));
        var cancelled = a.ApplyEffect(AttributeKind.Attack, 1, 4);
        Assert.Equal(StatChangeKind.Neutralized, cancelled.Kind); Assert.Empty(a.Effects);
        Assert.Equal(0, a.EffectRemaining(AttributeKind.Attack)); Assert.Equal(65, a.Effective(AttributeKind.Attack));
        a.ApplyEffect(AttributeKind.Attack, 2, 4); a.ApplyEffect(AttributeKind.Attack, 2, 5);
        a.ApplyEffect(AttributeKind.Attack, -1, 1);
        Assert.Equal(1, a.Stage(AttributeKind.Attack)); Assert.Equal(5, a.EffectRemaining(AttributeKind.Attack));
    }

    [Theory]
    [InlineData(0, 7)] [InlineData(3, 7)] [InlineData(-3, 7)] [InlineData(1, 0)] [InlineData(-1, -1)]
    public void InvalidDirectChangesCannotBypassTheCoreContract(int delta, float seconds)
    {
        var a = ImpactTests.Create().Player;
        Assert.Throws<ArgumentOutOfRangeException>(() => a.ApplyEffect(AttributeKind.Speed, delta, seconds));
        Assert.Empty(a.Effects);
        Assert.Throws<ArgumentOutOfRangeException>(() => a.ApplyEffect(AttributeKind.Speed, 1, float.NaN));
    }

    [Theory]
    [InlineData(DamageCategory.Physical, AttributeKind.Attack, AttributeKind.Defense)]
    [InlineData(DamageCategory.Special, AttributeKind.SpecialAttack, AttributeKind.SpecialDefense)]
    public void TheSameProjectileUsesTheChosenPairAtActualImpact(DamageCategory category, AttributeKind attack, AttributeKind defense)
    {
        var b = ImpactTests.Create();
        var move = b.Player.Moves[1].Definition with { DamageCategory = category, Impact = new() };
        Assert.Single(MoveData.ValidateCatalog([move]));
        int before = Damage.Calculate(b.Player, b.Enemy, move);
        b.Projectiles.Add(new(b.Player, move, b.Enemy.Position - new Vector2(12, 0), Vector2.UnitX));
        // Changes after launch must affect contact; neither the execution nor the move snapshot changes.
        b.Player.ApplyEffect(attack, 1, 7); b.Enemy.ApplyEffect(defense, -1, 7);
        int expected = Damage.Calculate(b.Player, b.Enemy, move);
        Assert.NotEqual(before, expected);
        b.Update(Dt);
        Assert.Equal(expected, Assert.Single(b.Events, e => e.Kind == "hit").HpLost);
        Assert.Equal(b.Enemy.MaxHP - expected, b.Enemy.HP);
        Assert.Equal(MoveCategory.Projectile, move.Category);
        Assert.Equal(25, b.Player.Moves[1].PP);
    }

    [Fact]
    public void PhysicalAndSpecialStagesAreIndependentAndStatusDoesNotDealDamage()
    {
        var b = ImpactTests.Create(); var water = b.Player.Moves[1].Definition;
        var physicalShot = water with { DamageCategory = DamageCategory.Physical };
        int originalPhysical = Damage.Calculate(b.Player, b.Enemy, physicalShot);
        Assert.Equal(5, Damage.Calculate(b.Player, b.Enemy, water));
        b.Player.ApplyEffect(AttributeKind.Attack, -2, 7);
        b.Enemy.ApplyEffect(AttributeKind.Defense, 1, 7);
        Assert.True(Damage.Calculate(b.Player, b.Enemy, physicalShot) < originalPhysical);
        Assert.Equal(5, Damage.Calculate(b.Player, b.Enemy, water));
        b.Player.ApplyEffect(AttributeKind.SpecialAttack, 2, 7);
        b.Enemy.ApplyEffect(AttributeKind.SpecialDefense, -2, 7);
        Assert.True(Damage.Calculate(b.Player, b.Enemy, water) > 5);
        Assert.Equal(0, Damage.Calculate(b.Player, b.Enemy, water with { DamageCategory = DamageCategory.Status }));
    }

    [Fact]
    public void CanonicalMigrationOnlyChangesTheApprovedEffectsAndDamageSelection()
    {
        var moves = MoveData.Load(MovePath); var b = ImpactTests.Create(moves: moves);
        Assert.Equal(new[] { 8, 5, 4, 5 }, new[] { "tackle", "water-gun", "mud-slap", "bubble" }
            .Select(id => Damage.Calculate(b.Player, b.Enemy, moves[id])));
        foreach (var move in new[] { "tackle", "water-gun", "mud-slap", "bubble", "growl", "tail-whip" }.Select(id => moves[id]))
        {
            Assert.Equal(move.Category == MoveCategory.Attribute ? DamageCategory.Status :
                move.Id == "tackle" ? DamageCategory.Physical : DamageCategory.Special, move.DamageCategory);
            if (move.Debuff != null) Assert.Equal(-1, move.StageDelta);
        }
        b.Enemy.ApplyEffect(AttributeKind.Defense, moves["tail-whip"].StageDelta, 7);
        Assert.Equal(11, Damage.Calculate(b.Player, b.Enemy, moves["tackle"]));
        b.Enemy.ApplyEffect(AttributeKind.Defense, -1, 7);
        Assert.Equal(14, Damage.Calculate(b.Player, b.Enemy, moves["tackle"]));
    }

    [Fact]
    public void ExpiryIsOneRealEventAndHudAndReadoutsUseLiveEffectiveState()
    {
        var b = ImpactTests.Create();
        b.Player.ApplyEffect(AttributeKind.Speed, -1, Dt * 2);
        b.Player.ApplyEffect(AttributeKind.SpecialDefense, 1, Dt * 4);
        Assert.Equal(new[] { "SPD-1", "SDF+1" }, b.Player.Effects.Select(BattleHud.EffectLabel));
        string readout = BattleDebugView.AttributeReadout(b.Player, AttributeKind.Speed);
        Assert.Contains("29.3", readout); Assert.Contains("-1", readout);
        b.Update(Dt); Assert.Equal(-1, b.Player.Stage(AttributeKind.Speed));
        b.Update(Dt); Assert.Equal(0, b.Player.Stage(AttributeKind.Speed));
        var expired = Assert.Single(b.Events, e => e.Kind == "stat");
        Assert.Equal(StatChangeKind.Expired, expired.Stat!.Kind);
        Assert.Equal(b.Player.CombatantId, expired.TargetCombatantId);
        var visual = new EffectTimeline(); visual.Add(expired, Vector2.Zero, Vector2.One);
        Assert.Equal("SPD FIM", Assert.Single(visual.Bursts).Text);
        b.Events.Clear(); b.Update(Dt); Assert.DoesNotContain(b.Events, e => e.Kind == "stat");
        Assert.Single(b.Player.Effects);
        b.Update(Dt); Assert.Empty(b.Player.Effects); Assert.Equal(44, b.Player.MoveSpeed);
    }

    [Fact]
    public void RenewalsAndNeutralizationsDoNotAnnounceAnotherReduction()
    {
        var actor = ImpactTests.Create().Enemy;
        actor.ApplyEffect(AttributeKind.Defense, -2, 7);
        var renewed = actor.ApplyEffect(AttributeKind.Defense, -1, 7);
        var timeline = new EffectTimeline();
        timeline.Add(new("hit", Vector2.Zero, Element.Normal, Outcome: "attribute", Stat: renewed), Vector2.Zero, Vector2.Zero);
        var popup = Assert.Single(timeline.Bursts);
        Assert.Equal("DEF-2 RENOVA", popup.Text); Assert.False(popup.StageChanged);
        var neutral = actor.ApplyEffect(AttributeKind.Defense, 2, 7);
        timeline.Clear();
        timeline.Add(new("hit", Vector2.Zero, Element.Normal, Outcome: "attribute", Stat: neutral), Vector2.Zero, Vector2.Zero);
        Assert.Equal("DEF 0", Assert.Single(timeline.Bursts).Text);
        Assert.Empty(actor.Effects);
    }

    [Fact]
    public void MovementUsesEffectiveSpeedButDodgePushAndDashKeepTheirOwnRules()
    {
        var b = ImpactTests.Create(enemy: new(500, 150));
        b.Player.ApplyEffect(AttributeKind.Speed, -1, 7); b.SetManualMovement(Vector2.UnitY);
        var start = b.Player.Position;
        for (int i = 0; i < 60; i++) b.Update(Dt);
        Assert.InRange(Vector2.Distance(start, b.Player.Position), 29.332f, 29.335f);
        start = b.Player.Position; Assert.True(b.TryManualDodge());
        for (int i = 0; i < 10; i++) b.Update(Dt);
        Assert.InRange(Vector2.Distance(start, b.Player.Position), 21.999f, 22.001f);
        b.SetManualMovement(Vector2.Zero); start = b.Player.Position; b.Player.Push(Vector2.UnitX, 12);
        for (int i = 0; i < 10; i++) b.Update(Dt);
        Assert.InRange(Vector2.Distance(start, b.Player.Position), 11.999f, 12.001f);
        var normal = ImpactTests.Create(enemy: new(500, 150));
        var slowed = ImpactTests.Create(enemy: new(500, 150)); slowed.Player.ApplyEffect(AttributeKind.Speed, -2, 7);
        foreach (var battle in new[] { normal, slowed })
        {
            battle.SetManualAim(Vector2.UnitX); battle.Order(0);
            for (int i = 0; i < 100; i++) battle.Update(Dt);
        }
        Assert.Equal(normal.Player.Position, slowed.Player.Position);
    }

    [Fact]
    public void HitstopPauseAndResetRespectEveryStageTimer()
    {
        var b = ImpactTests.Create(); b.Player.ApplyEffect(AttributeKind.SpecialAttack, 1, 7);
        var shot = b.Enemy.Moves[1].Definition with { Impact = new(0, 33) };
        b.Projectiles.Add(new(b.Enemy, shot, b.Player.Position + new Vector2(12, 0), -Vector2.UnitX));
        b.Update(Dt); float remaining = b.Player.EffectRemaining(AttributeKind.SpecialAttack);
        b.Update(Dt); Assert.True(b.PausedThisUpdate);
        Assert.Equal(remaining, b.Player.EffectRemaining(AttributeKind.SpecialAttack));
        var lab = new DeveloperLabPanel(MoveData.Load(MovePath));
        for (int i = 0; i < 20; i++)
        {
            var result = lab.RouteInput(new Rectangle(0, 0, 480, 270), Vector2.Zero, ButtonState.Released,
                new KeyboardState(), i == 0 ? new HashSet<Keys> { Keys.F1 } : new HashSet<Keys>(), new(), true);
            if (result == DeveloperLabPanel.InputResult.Pass) b.Update(Dt);
        }
        Assert.Equal(remaining, b.Player.EffectRemaining(AttributeKind.SpecialAttack));
        b.Reset(); Assert.Empty(b.Player.Effects); Assert.Empty(b.Enemy.Effects);
        Assert.Equal(62, b.Player.Effective(AttributeKind.SpecialAttack));
    }

    [Theory]
    [InlineData("stageDelta", "3")]
    [InlineData("stageDelta", "0")]
    [InlineData("debuffDuration", "0")]
    [InlineData("debuff", "\"Unknown\"")]
    [InlineData("damageCategory", "\"Unknown\"")]
    [InlineData("damageCategory", "\"Physical\"")]
    public void InvalidCatalogsAreRejected(string property, string json)
    {
        var data = JsonNode.Parse(File.ReadAllText(MovePath))!.AsArray();
        data[3]![property] = JsonNode.Parse(json); // Growl: changing it to Physical is incoherent with Power 0.
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, data.ToJsonString());
            var error = Record.Exception(() => MoveData.Load(path));
            Assert.True(error is InvalidDataException or JsonException);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void LegacyProfilesAreExplicitlyRejectedAndCannotBeOverwrittenBySave()
    {
        var directory = Directory.CreateTempSubdirectory("legacy-stage-profile-");
        try
        {
            var files = new DeveloperLabFiles(directory.FullName);
            var data = JsonNode.Parse(File.ReadAllText(MovePath))!.AsArray();
            data[3]!["debuffMultiplier"] = .7;
            File.WriteAllText(files.ProfilePath, data.ToJsonString());
            byte[] before = File.ReadAllBytes(files.ProfilePath);
            Assert.Contains("antigo", Assert.Throws<InvalidDataException>(() => files.Load()).Message);
            var moves = MoveData.Load(MovePath);
            Assert.Throws<InvalidDataException>(() => files.Save(moves.Values));
            Assert.Equal(before, File.ReadAllBytes(files.ProfilePath));
            Assert.True(File.Exists(files.Export(moves.Values)));
            Assert.Equal(before, File.ReadAllBytes(files.ProfilePath));
            data[3]!.AsObject().Remove("debuffMultiplier"); data[0]!.AsObject().Remove("damageCategory");
            File.WriteAllText(files.ProfilePath, data.ToJsonString());
            Assert.Throws<InvalidDataException>(() => files.Load());
        }
        finally { directory.Delete(recursive: true); }
    }

    [Fact]
    public void SimulationsKeepStagesIndependentAndDoNotModifyTheCatalogOrVisibleBattle()
    {
        var moves = MoveData.Load(MovePath); var visible = ImpactTests.Create();
        visible.Player.ApplyEffect(AttributeKind.SpecialDefense, 2, 5);
        var runner = new BattleSimulation(new(4, 258, 8), new(new(0, 0, 480, 270), [], 160, 130, 210, 130),
            moves, BattleSpecies.Player(), BattleSpecies.Enemy());
        var first = runner.Run(); var second = runner.Run();
        Assert.Equal(5, first.FormatVersion); Assert.Equal(first.Battles, second.Battles);
        Assert.Equal(2, visible.Player.Stage(AttributeKind.SpecialDefense));
        Assert.Equal(5, visible.Player.EffectRemaining(AttributeKind.SpecialDefense));
        Assert.Equal(-1, moves["growl"].StageDelta);
    }
}
