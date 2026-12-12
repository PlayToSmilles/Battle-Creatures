using System.Numerics;
using LivingEmerald.Core;
using LivingEmerald.Game;
using LivingEmerald.Game.VisualEffects;
using Xunit;
using Xunit.Abstractions;

namespace LivingEmerald.Tests;

public sealed class ProjectileAccuracyTests(ITestOutputHelper output)
{
    private static readonly Dictionary<string, MoveDefinition> moves = MoveData.Load(Path.Combine(BattleSpecies.Assets, "moves.json"));
    private static readonly (SpeciesDefinition, Dictionary<string, AnimationClip>) player = BattleSpecies.Player(), enemy = BattleSpecies.Enemy();
    private const float Dt = Battle.FixedStepSeconds;

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)]
    public void NonnegativeAccuracyLeavesTheDirectionUnchanged(int stage)
    {
        var battle = Create(258);
        if (stage != 0) battle.Player.ApplyEffect(AttributeKind.Accuracy, stage, 5);
        Commit(battle, 1);
        Assert.Equal(Vector2.UnitX, battle.Player.Aim);
        Assert.Equal(Vector2.UnitX, battle.Player.IntendedAim);
    }

    [Theory]
    [InlineData(-1, 10f)] [InlineData(-2, 20f)]
    public void AnglesAreBoundedSymmetricAndReproducible(int stage, float maximum)
    {
        var choices = new List<float>();
        for (int seed = 0; seed < 128; seed++)
        {
            var first = Dispersed(seed);
            var replay = Dispersed(seed);
            Assert.Equal(first, replay);
            choices.Add(Angle(first));
        }
        Assert.All(choices, angle => Assert.InRange(angle, -maximum, maximum));
        Assert.Contains(choices, angle => angle < -maximum * .85f);
        Assert.Contains(choices, angle => angle > maximum * .85f);

        Vector2 Dispersed(int seed)
        {
            var battle = Create(seed);
            battle.Player.ApplyEffect(AttributeKind.Accuracy, stage, 5);
            Commit(battle, 1);
            return battle.Player.Aim;
        }
    }

    [Fact]
    public void ManualProjectileKeepsBothDirectionsAfterExpiryAndRetargeting()
    {
        var battle = Create(258);
        battle.SetManualAim(Vector2.UnitX);
        Assert.True(battle.Order(1));
        battle.Player.ApplyEffect(AttributeKind.Accuracy, -2, .2f);
        battle.Update(Dt);
        var effective = battle.Player.Aim;
        Assert.NotEqual(Vector2.UnitX, effective);
        battle.SetManualAim(Vector2.UnitY);
        battle.Enemy.Position += Vector2.UnitY * 45;
        for (int i = 0; i < 100 && battle.Projectiles.Count == 0; i++) battle.Update(Dt);
        var shot = Assert.Single(battle.Projectiles);
        Assert.Equal(0, battle.Player.Stage(AttributeKind.Accuracy));
        Assert.Equal(Vector2.UnitX, shot.IntendedDirection);
        Assert.Equal(effective, battle.Player.Aim);
        Assert.InRange(Vector2.Distance(effective, shot.Direction), 0, 1e-6f);
    }

    [Fact]
    public void AutonomousAimIsSampledWhenTheExistingAiCommits()
    {
        var battle = Create(258, control: PlayerControlMode.Autonomous);
        battle.Player.ApplyEffect(AttributeKind.Accuracy, -2, 5);
        Assert.True(battle.Order(1));
        for (int i = 0; i < 90 && battle.Player.Active == null; i++) battle.Update(Dt);
        Assert.Equal("water-gun", battle.Player.Active?.Definition.Id);
        var intended = battle.Player.IntendedAim;
        Assert.Equal(WorldGeometry.NormalizeMovement(battle.Enemy.Position - battle.Player.CastOrigin), intended);
        Assert.NotEqual(intended, battle.Player.Aim);
        float dot = Math.Clamp(Vector2.Dot(intended, battle.Player.Aim), -1, 1);
        Assert.InRange(MathF.Acos(dot), 0, battle.Accuracy.HalfAngleRadians(-2));
    }

    [Theory]
    [InlineData(0)] [InlineData(3)]
    public void AccuracyDoesNotChangeDashesOrStatusWaves(int slot)
    {
        var battle = Create(258);
        battle.Player.ApplyEffect(AttributeKind.Accuracy, -2, 5);
        Commit(battle, slot);
        Assert.Equal(Vector2.UnitX, battle.Player.Aim);
    }

    [Fact]
    public void AccuracyStagesSaturateNeutralizeAndExpireInTheSameStageSystem()
    {
        var battle = Create(258);
        var target = battle.Enemy;
        var mud = moves["mud-slap"];
        var first = Hit(battle, mud);
        Assert.Equal("ACC-1", first.Stat?.Caption);
        Assert.Equal(5f, target.EffectRemaining(AttributeKind.Accuracy));
        Assert.Equal(target.Speed, target.MoveSpeed);
        Assert.Equal(-2, Hit(battle, mud).Stat?.Stage);
        Assert.Equal(StatChangeKind.Renewed, Hit(battle, mud).Stat?.Kind);
        Assert.Contains("20G", BattleDebugView.AttributeReadout(target, AttributeKind.Accuracy));
        Assert.Equal(StatChangeKind.Neutralized, target.ApplyEffect(AttributeKind.Accuracy, 2, 1).Kind);
        Assert.Equal(0f, target.EffectRemaining(AttributeKind.Accuracy));
        Hit(battle, mud);
        target.Tick(4, battle.Events);
        Assert.Equal(-1, target.Stage(AttributeKind.Accuracy));
        target.Tick(1, battle.Events);
        Assert.Equal(0, target.Stage(AttributeKind.Accuracy));
        Assert.Contains(battle.Events, e => e.Stat is { Attribute: AttributeKind.Accuracy, Kind: StatChangeKind.Expired });
    }

    [Theory]
    [InlineData(0, false, false)] [InlineData(100, true, false)]
    [InlineData(30, true, true)] [InlineData(30, false, true)]
    public void OnlyIntermediateEligibleHitsConsumeAChanceRoll(float chance, bool applies, bool consumes)
    {
        int seed = Enumerable.Range(0, 100).First(seed => (new Random(seed).NextDouble() < .3) == applies);
        var battle = Create(seed);
        var hit = Hit(battle, moves["bubble"] with { DebuffChance = chance });
        Assert.Equal(applies, hit.Stat != null);
        Assert.Equal(applies ? -1 : 0, battle.Enemy.Stage(AttributeKind.Speed));
        if (applies)
        {
            Assert.Equal(5f, battle.Enemy.EffectRemaining(AttributeKind.Speed));
            Assert.Equal(battle.Enemy.Speed * (2f / 3), battle.Enemy.MoveSpeed);
        }

        var timeline = new EffectTimeline();
        timeline.Add(hit, Vector2.Zero, Vector2.Zero);
        Assert.Equal(applies, timeline.Bursts.Any(e => e.Kind == "stat"));
        Assert.Contains(timeline.Bursts, e => e.Kind == "number");

        AssertNextAngle(battle, seed, consumes);
    }

    [Theory]
    [InlineData(false, false)] [InlineData(true, false)] [InlineData(false, true)]
    public void MissesAndLethalHitsDoNotApplyAnEffectOrConsumeChance(bool blocked, bool lethal)
    {
        const int seed = 258;
        var world = blocked ? new WorldGeometry(new(0, 0, 600, 300), [new(244, 140, 4, 20)]) : null;
        var battle = Create(seed, world: world);
        var bubble = moves["bubble"] with { Impact = new() };
        if (lethal) battle.Enemy.TakeDamage(battle.Enemy.HP - 1);
        if (blocked || lethal)
        {
            PlaceShot(battle, bubble);
        }
        else
        {
            var expired = new Projectile(battle.Player, bubble, battle.Player.Position, -Vector2.UnitX) { Distance = bubble.Range };
            battle.Projectiles.Add(expired);
        }
        battle.Update(Dt);
        var outcome = Assert.Single(battle.Events, e => e.Kind is "hit" or "miss");
        Assert.Equal(lethal ? "hit" : "miss", outcome.Kind);
        Assert.Null(outcome.Stat);
        Assert.Empty(battle.Enemy.Effects);
        if (!lethal) AssertNextAngle(battle, seed, consumes: false);
        else
        {
            // Probe the next sample directly because normal orders are blocked after defeat.
            battle.Player.PendingSlot = 1;
            battle.Player.ApplyEffect(AttributeKind.Accuracy, -1, 5);
            battle.TryStart(battle.Player, battle.Enemy, Vector2.UnitX);
            Assert.Equal(FirstAngle(seed, false), Angle(battle.Player.Aim), 4);
        }
    }

    [Theory]
    [InlineData("growl", AttributeKind.Attack)] [InlineData("tail-whip", AttributeKind.Defense)]
    public void CanonicalStatusEffectsStayGuaranteedOnContact(string id, AttributeKind attribute)
    {
        var battle = Create(258, playerMove: id);
        Assert.Equal(100, moves[id].DebuffChance);
        Commit(battle, 0);
        for (int i = 0; i < 100 && !battle.Events.Any(e => e.Kind == "hit"); i++) battle.Update(Dt);
        var hit = Assert.Single(battle.Events, e => e.Kind == "hit");
        Assert.Equal("attribute", hit.Outcome);
        Assert.Equal(0, hit.HpLost);
        Assert.Equal(attribute, hit.Stat?.Attribute);
        Assert.Equal(-1, battle.Enemy.Stage(attribute));
    }

    [Fact]
    public void BubbleChanceConvergesToThirtyPercentAcrossDeterministicHits()
    {
        const int trials = 4096;
        int applied = 0;
        for (int seed = 0; seed < trials; seed++)
        {
            var hit = Hit(Create(seed), moves["bubble"]);
            if (hit.Stat != null) applied++;
        }
        output.WriteLine($"Bubble: {applied}/{trials} ({applied / (double)trials:P2})");
        Assert.InRange(applied / (double)trials, .28, .32);
    }

    [Theory]
    [InlineData(-1f)] [InlineData(101f)] [InlineData(float.NaN)] [InlineData(float.PositiveInfinity)]
    public void CatalogRejectsInvalidPercentages(float chance) =>
        Assert.Throws<InvalidDataException>(() => MoveData.ValidateCatalog([moves["bubble"] with { DebuffChance = chance }]));

    private static Battle Create(int seed, PlayerControlMode control = PlayerControlMode.Manual,
        WorldGeometry? world = null, string? playerMove = null)
    {
        var selected = playerMove == null ? player : (player.Item1 with { MoveIds = player.Item1.MoveIds.SetItem(0, playerMove) }, player.Item2);
        var battle = new Battle(world ?? new(new(0, 0, 600, 300)), moves, selected, enemy,
            new(200, 150), new(250, 150), seed, initialControl: control);
        CombatTests.FreezeEnemy(battle);
        return battle;
    }

    private static void Commit(Battle battle, int slot)
    {
        battle.SetManualAim(Vector2.UnitX);
        Assert.True(battle.Order(slot));
        battle.Update(Dt);
        Assert.NotNull(battle.Player.Active);
    }

    private static void PlaceShot(Battle battle, MoveDefinition move) =>
        battle.Projectiles.Add(new(battle.Player, move, battle.Enemy.Position - new Vector2(10, 0), Vector2.UnitX));

    private static CombatEvent Hit(Battle battle, MoveDefinition move)
    {
        battle.Events.Clear();
        PlaceShot(battle, move with { Impact = new() });
        battle.Update(Dt);
        return Assert.Single(battle.Events, e => e.Kind == "hit");
    }

    private static void AssertNextAngle(Battle battle, int seed, bool consumes)
    {
        battle.Player.ApplyEffect(AttributeKind.Accuracy, -1, 5);
        Commit(battle, 1);
        Assert.Equal(FirstAngle(seed, consumes), Angle(battle.Player.Aim), 4);
    }

    private static float FirstAngle(int seed, bool consumes)
    {
        var random = new Random(seed);
        if (consumes) random.NextDouble();
        return (float)(2 * random.NextDouble() - 1) * ProjectileAccuracySettings.Default.MinusOneDegrees;
    }

    private static float Angle(Vector2 direction) => MathF.Atan2(direction.Y, direction.X) * (180 / MathF.PI);
}
