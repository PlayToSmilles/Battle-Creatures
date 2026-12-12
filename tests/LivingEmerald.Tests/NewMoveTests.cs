using System.Numerics;
using LivingEmerald.Core;
using LivingEmerald.Game;
using LivingEmerald.Game.Diagnostics;
using LivingEmerald.Game.VisualEffects;
using Xunit;

namespace LivingEmerald.Tests;

public sealed class NewMoveTests
{
    private static Dictionary<string, MoveDefinition> Moves() => MoveData.Load(Path.Combine(BattleSpecies.Assets, "moves.json"));
    private static Battle Fixture(string moveId, Dictionary<string, MoveDefinition>? moves = null)
    {
        moves ??= Moves();
        var catalog = VisualReview.ExperimentalSpecies(BattleSpecies.Catalog);
        var player = catalog.Species.First(s => s.MoveIds.Contains(moveId) && s.Id is "0252" or "0255");
        var clips = AnimationClip.Load(SpeciesData.ResolveAsset(BattleSpecies.Assets, player.AnimationPath));
        var battle = new Battle(new(new(0, 0, 600, 300)), moves, (player, clips), BattleSpecies.Enemy(), new(200, 150), new(238, 150));
        CombatTests.FreezeEnemy(battle);
        battle.SetManualAim(Vector2.UnitX);
        return battle;
    }

    [Theory]
    [InlineData("pound")] [InlineData("leafage")] [InlineData("quick-attack")] [InlineData("leer")]
    [InlineData("scratch")] [InlineData("ember")] [InlineData("peck")]
    public void EachNewMoveUsesRealClipsContactPpCooldownAndEventMetadata(string id)
    {
        var b = Fixture(id); var move = Moves()[id]; int slot = Array.FindIndex(b.Player.Moves, m => m.Definition.Id == id);
        int expectedDamage = Damage.Calculate(b.Player, b.Enemy, move);
        Assert.True(b.Order(slot));
        b.Update(Battle.FixedStepSeconds);
        Assert.Equal(move.PP - 1, b.Player.Moves[slot].PP);
        Assert.Equal(move.Cooldown, b.Player.Moves[slot].Cooldown);
        Assert.False(b.Order(slot));
        int peakShots = 0; float? releasePhase = null;
        for (int i = 0; i < 180; i++)
        {
            b.Update(Battle.FixedStepSeconds); peakShots = Math.Max(peakShots, b.Projectiles.Count);
            if (releasePhase == null && b.Events.Any(e => e.MoveId == id && e.Kind is "launch" or "wave" or "hit"))
                releasePhase = b.Player.PhaseTime;
        }
        Assert.True(releasePhase >= b.Player.Animations[move.Animation].HitTime - .00001);
        var hit = Assert.Single(b.Events, e => e.Kind == "hit" && e.MoveId == id);
        Assert.Equal(expectedDamage, hit.HpLost);
        Assert.Equal(move.Presentation, hit.Presentation);
        var release = Assert.Single(b.Events, e => e.MoveId == id && e.Kind is "execute" or "launch" or "wave");
        Assert.NotNull(CombatAudio.CueFor(release));
        if (expectedDamage > 0) Assert.NotNull(CombatAudio.CueFor(hit));
        else Assert.Null(CombatAudio.CueFor(hit));
        Assert.Equal(b.Enemy.MaxHP - expectedDamage, b.Enemy.HP);
        var timeline = new EffectTimeline(); timeline.Add(hit, Vector2.One, new(238, 140));
        Assert.NotEmpty(timeline.Bursts);
        if (move.Category == MoveCategory.Projectile)
        {
            Assert.Equal(1, peakShots); Assert.Single(b.Events, e => e.Kind == "launch" && e.MoveId == id);
            Assert.Empty(b.Projectiles);
        }
        else Assert.Equal(0, peakShots);
        if (id == "leer") { Assert.Equal(-1, b.Enemy.Stage(AttributeKind.Defense)); Assert.Equal(0, expectedDamage); }
        Assert.Null(b.Player.Active);
    }

    [Theory]
    [InlineData("leafage", AttributeKind.Attack, AttributeKind.SpecialAttack)]
    [InlineData("ember", AttributeKind.SpecialAttack, AttributeKind.Attack)]
    public void PhysicalAndSpecialProjectilesSelectTheirOwnAttributesAtImpact(string id, AttributeKind used, AttributeKind unrelated)
    {
        var b = Fixture(id); var move = Moves()[id]; int before = Damage.Calculate(b.Player, b.Enemy, move);
        b.Player.ApplyEffect(unrelated, -2, 10);
        Assert.Equal(before, Damage.Calculate(b.Player, b.Enemy, move));
        int slot = Array.FindIndex(b.Player.Moves, m => m.Definition.Id == id); b.Order(slot);
        for (int i = 0; i < 120 && b.Projectiles.Count == 0; i++) b.Update(Battle.FixedStepSeconds);
        Assert.Single(b.Projectiles); b.Player.ApplyEffect(used, -1, 10);
        int expected = Damage.Calculate(b.Player, b.Enemy, move); Assert.True(expected < before);
        for (int i = 0; i < 60; i++) b.Update(Battle.FixedStepSeconds);
        Assert.Equal(expected, Assert.Single(b.Events, e => e.Kind == "hit" && e.MoveId == id).HpLost);
    }

    [Fact]
    public void CatalogGrowsWithoutChangingTheCanonicalSpeciesOrOriginalMoves()
    {
        var moves = Moves(); Assert.Equal(13, moves.Count); CombatEffects.ValidatePresentation(moves.Values);
        Assert.Equal(new[] { "0258", "0007", "0252", "0255" }, BattleSpecies.Catalog.Species.Select(s => s.Id));
        Assert.Equal(2, moves.Values.Count(m => m.Debuff == AttributeKind.Defense)); // Tail Whip + Leer
        Assert.Null(moves["ember"].Debuff);
        Assert.Equal("leaves", moves["leafage"].Presentation!.VisualStyle);
        Assert.Equal("Charge", Fixture("leafage").Player.Animations["Shoot"].ResourceName);
    }

    [Fact]
    public void NewIdentityCanReuseStylesWithoutCodeAndUnknownReferencesAreRejected()
    {
        var moves = Moves(); var copy = moves["leafage"] with { Id = "future-leaf", Name = "Future Leaf" };
        moves.Add(copy.Id, copy);
        MoveData.ValidateCatalog(moves.Values); CombatEffects.ValidatePresentation(moves.Values);
        var e = new CombatEvent("launch", Vector2.Zero, copy.Element, MoveId: copy.Id, Presentation: copy.Presentation);
        Assert.Equal("leaves/launch.wav", CombatAudio.CueFor(e));
        var timeline = new EffectTimeline(); timeline.Add(e, Vector2.One, Vector2.Zero);
        Assert.Equal("leaves", Assert.Single(timeline.Bursts).Style);
        Assert.Throws<InvalidDataException>(() => CombatEffects.ValidatePresentation([copy with { Presentation = new("unknown", "leaves") }]));
        Assert.Throws<InvalidDataException>(() => CombatEffects.ValidatePresentation([copy with { Presentation = new("voice", "leaves") }]));
        Assert.Throws<InvalidDataException>(() => CombatEffects.ValidatePresentation([copy with { Presentation = new("leaves", "unknown") }]));
    }

    [Fact]
    public void MetadataDoesNotChangeTheActualSimulationOrSelectStatistics()
    {
        Assert.Equal(VisualRegressionTests.ReplayDigest(), VisualRegressionTests.ReplayDigest(b =>
        {
            var timeline = new EffectTimeline();
            foreach (var e in b.Events) timeline.Add(e, Vector2.Zero, Vector2.One);
        }));
        var b = Fixture("leafage"); var leaf = Moves()["leafage"];
        Assert.Equal(Damage.Calculate(b.Player, b.Enemy, leaf), Damage.Calculate(b.Player, b.Enemy, leaf with { Presentation = new("embers", "silent") }));
        Assert.True(Damage.Calculate(b.Player, b.Enemy, leaf) > Damage.Calculate(b.Player, b.Enemy, leaf with { Element = Element.Normal }));
    }

    [Fact]
    public void SixMoveProfilesCannotReplaceTheExpandedProfileSilently()
    {
        var directory = Directory.CreateTempSubdirectory("old-six-moves-");
        try
        {
            var files = new DeveloperLabFiles(directory.FullName); var moves = Moves();
            var old = moves.Values.Take(6).ToArray();
            using (var output = File.Create(files.ProfilePath)) MoveData.WriteProfile(output, old, ProjectileAccuracySettings.Default);
            byte[] before = File.ReadAllBytes(files.ProfilePath);
            Assert.Throws<InvalidDataException>(() => files.Save(moves.Values));
            Assert.Equal(before, File.ReadAllBytes(files.ProfilePath));
            Assert.Equal(13, MoveData.Load(files.Export(moves.Values)).Count);
            Assert.Equal(before, File.ReadAllBytes(files.ProfilePath));
        }
        finally { directory.Delete(true); }
    }

    [Theory]
    [InlineData("tackle", "hit", "impact", .18f)]
    [InlineData("water-gun", "launch", "muzzle", .14f)]
    [InlineData("mud-slap", "launch", "muzzle", .14f)]
    [InlineData("bubble", "launch", "muzzle", .14f)]
    [InlineData("growl", "wave", "sound", .40f)]
    [InlineData("tail-whip", "wave", "arc", .28f)]
    public void SixOriginalVisualTimelinesRetainTheirApprovedKindsAndDurations(string id, string kind, string expected, float seconds)
    {
        var move = Moves()[id]; var e = new CombatEvent(kind, Vector2.Zero, move.Element, MoveId: id, HpLost: 8, Presentation: move.Presentation);
        var timeline = new EffectTimeline(); timeline.Add(e, new(10, 20), new(30, 40));
        var visual = Assert.Single(timeline.Bursts, item => item.Kind == expected);
        Assert.Equal(seconds, visual.Duration);
        Assert.Equal(kind == "hit" ? new Vector2(30, 40) : new Vector2(10, 20), visual.Position);
    }
}
