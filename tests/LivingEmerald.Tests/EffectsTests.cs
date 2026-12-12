using System.Numerics;
using LivingEmerald.Core;
using LivingEmerald.Game.VisualEffects;
using Xunit;

namespace LivingEmerald.Tests;

public sealed class EffectsTests
{
    private static readonly Dictionary<string, MoveDefinition> catalog = MoveData.Load(Path.Combine(BattleSpecies.Assets, "moves.json"));
    [Theory]
    [InlineData("water-gun")] [InlineData("bubble")] [InlineData("mud-slap")]
    public void LaunchProducesOnlyMuzzleEffectWithOriginalMoveIdentity(string move)
    {
        var state = new EffectTimeline(); var origin = new Vector2(5, 8);
        state.Add(new("launch", Vector2.Zero, Element.Water, MoveId: move), origin, Vector2.One);
        var e = Assert.Single(state.Bursts);
        Assert.Equal("muzzle", e.Kind); Assert.Equal(move, e.MoveId); Assert.Equal(origin, e.Position);
        Assert.Empty(state.Marks);
    }
    [Theory]
    [InlineData("growl", "sound")] [InlineData("tail-whip", "arc")]
    public void AttributeWavesDoNotInventSuccessfulDebuffs(string move, string kind)
    {
        var state = new EffectTimeline();
        state.Add(new("wave", Vector2.Zero, Element.Normal, MoveId: move, Presentation: catalog[move].Presentation), Vector2.One, Vector2.Zero);
        Assert.Equal(kind, Assert.Single(state.Bursts).Kind);
        state.Add(new("miss", Vector2.Zero, Element.Normal, MoveId: move, Outcome: "range"), Vector2.Zero, Vector2.Zero);
        Assert.DoesNotContain(state.Bursts, e => e.Kind == "stat");
        var hit = new CombatEvent("hit", Vector2.Zero, Element.Normal, MoveId: move, Outcome: "attribute");
        state.Add(hit, Vector2.Zero, new(3, 4));
        Assert.DoesNotContain(state.Bursts, e => e.Kind == "stat");
        var stat = new StatChange(move == "growl" ? AttributeKind.Attack : AttributeKind.Defense, 0, -1, 7, StatChangeKind.Changed);
        state.Add(hit with { Stat = stat }, Vector2.Zero, new(3, 4));
        Assert.Contains(state.Bursts, e => e.Kind == "stat" && e.Position == new Vector2(3, 4));
    }
    [Fact] public void MissedTackleCannotShowContactOnOpponent()
    {
        var state = new EffectTimeline();
        state.Add(new("miss", Vector2.Zero, Element.Normal, MoveId: "tackle", Outcome: "miss"), Vector2.Zero, new(100, 100));
        Assert.Empty(state.Bursts);
        state.Add(new("hit", new(100, 100), Element.Normal, "-8", "tackle", Outcome: "pokemon"), Vector2.Zero, new(100, 94));
        Assert.Contains(state.Bursts, e => e.Kind == "impact" && e.Position == new Vector2(100, 94));
    }
    [Fact] public void EffectsExpireAndResetClearsMarksAndBursts()
    {
        var state = new EffectTimeline();
        state.Add(new("hit", new(20, 20), Element.Ground, "-4", "mud-slap", Outcome: "pokemon", Presentation: catalog["mud-slap"].Presentation), Vector2.Zero, new(20, 12));
        Assert.Single(state.Marks); Assert.Equal(2, state.Bursts.Count);
        state.Update(.7f); Assert.Empty(state.Bursts); Assert.Single(state.Marks);
        state.Update(1.2f); Assert.Empty(state.Marks);
        state.Add(new("hit", Vector2.Zero, Element.Ground, MoveId: "mud-slap", Presentation: catalog["mud-slap"].Presentation), Vector2.Zero, Vector2.Zero);
        state.Clear(); Assert.Empty(state.Bursts); Assert.Empty(state.Marks);
    }
    [Fact] public void ParticleAndGroundMarkCapacityIsBounded()
    {
        var state = new EffectTimeline();
        for (int i = 0; i < 600; i++)
        {
            state.Add(new("hit", new(i, 0), Element.Ground, MoveId: "mud-slap", Presentation: catalog["mud-slap"].Presentation), Vector2.Zero, Vector2.Zero);
            state.Dust(new(i, 0), Vector2.UnitX);
        }
        Assert.Equal(EffectTimeline.MaxBursts, state.Bursts.Count); Assert.Equal(EffectTimeline.MaxMarks, state.Marks.Count);
        state.Update(2); Assert.Empty(state.Bursts); Assert.Empty(state.Marks);
    }
    [Fact] public void ConsumingEffectsCannotAlterSimulationTrajectoryDamageOrTimers()
    {
        var state = new EffectTimeline();
        string withoutEffects = VisualRegressionTests.ReplayDigest();
        string withEffects = VisualRegressionTests.ReplayDigest(b =>
        {
            state.Update(1f / 60);
            foreach (var e in b.Events) state.Add(e, e.Position, e.Position);
            if (b.Time < .02f) state.Clear();
        });
        Assert.Equal(withoutEffects, withEffects);
    }
    [Fact] public void SpawnAndImpactMetadataDescribeSameActualProjectile()
    {
        string assets = Path.Combine(AppContext.BaseDirectory, "assets");
        var b = new Battle(new(new(0, 0, 600, 300)), MoveData.Load(Path.Combine(assets, "moves.json")),
            BattleSpecies.Player(), BattleSpecies.Enemy(), new(200, 150), new(250, 150));
        CombatTests.FreezeEnemy(b, -100);
        b.Order(1);
        for (int i = 0; i < 100; i++) b.Update(1f / 60);
        var launch = Assert.Single(b.Events, e => e.Kind == "launch");
        var impact = Assert.Single(b.Events, e => e.Kind == "hit");
        Assert.Equal("water-gun", impact.MoveId); Assert.Equal("0258", impact.SourceId);
        Assert.Equal(Vector2.UnitX, launch.Direction); Assert.Equal(launch.Direction, impact.Direction);
        Assert.Same(launch.Shot, impact.Shot); Assert.Equal("pokemon", impact.Outcome);
        Assert.Equal(b.Enemy.MaxHP - 5, b.Enemy.HP);
        var state = new EffectTimeline();
        state.Add(impact with { Kind = "miss", MoveId = "mud-slap", Presentation = catalog["mud-slap"].Presentation, Outcome = "expired" }, Vector2.Zero, Vector2.Zero);
        Assert.Equal("fade", Assert.Single(state.Bursts).Kind); Assert.Empty(state.Marks);
        state.Add(impact with { Kind = "miss", MoveId = "mud-slap", Presentation = catalog["mud-slap"].Presentation, Outcome = "obstacle" }, Vector2.Zero, Vector2.Zero);
        Assert.Single(state.Marks); Assert.Contains(state.Bursts, e => e.Kind == "impact");
    }
}
