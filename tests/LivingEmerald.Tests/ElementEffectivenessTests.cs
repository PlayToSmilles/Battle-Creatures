using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using LivingEmerald.Core;
using LivingEmerald.Game;
using LivingEmerald.Game.VisualEffects;
using Xunit;

namespace LivingEmerald.Tests;

public sealed class ElementEffectivenessTests
{
    // Bulbapedia's Gen VI+ chart in its original defender order. '.' is 1x and 'h' is 0.5x.
    // Cross-checked against https://pokemondb.net/type before transcribing.
    private static readonly Element[] defenders =
    [
        Element.Normal, Element.Fighting, Element.Flying, Element.Poison, Element.Ground, Element.Rock,
        Element.Bug, Element.Ghost, Element.Steel, Element.Fire, Element.Water, Element.Grass, Element.Electric,
        Element.Psychic, Element.Ice, Element.Dragon, Element.Dark, Element.Fairy
    ];

    private static readonly string assets = BattleSpecies.Assets;
    private static readonly Dictionary<string, MoveDefinition> moves = MoveData.Load(Path.Combine(assets, "moves.json"));

    [Theory]
    [InlineData(Element.Normal, ".....h.0h.........")]
    [InlineData(Element.Fighting, "2.hh.2h02....h2.2h")]
    [InlineData(Element.Flying, ".2...h2.h..2h.....")]
    [InlineData(Element.Poison, "...hhh.h0..2.....2")]
    [InlineData(Element.Ground, "..02.2h.22.h2.....")]
    [InlineData(Element.Rock, ".h2.h.2.h2....2...")]
    [InlineData(Element.Bug, ".hhh...hhh.2.2..2h")]
    [InlineData(Element.Ghost, "0......2.....2..h.")]
    [InlineData(Element.Steel, ".....2..hhh.h.2..2")]
    [InlineData(Element.Fire, ".....h2.2hh2..2h..")]
    [InlineData(Element.Water, "....22...2hh...h..")]
    [InlineData(Element.Grass, "..hh22h.hh2h...h..")]
    [InlineData(Element.Electric, "..2.0.....2hh..h..")]
    [InlineData(Element.Psychic, ".2.2....h....h..0.")]
    [InlineData(Element.Ice, "..2.2...hhh2..h2..")]
    [InlineData(Element.Dragon, "........h......2.0")]
    [InlineData(Element.Dark, ".h.....2.....2..hh")]
    [InlineData(Element.Fairy, ".2.h....hh.....22.")]
    public void EveryIndividualMatchupMatchesTheReference(Element attack, string row)
    {
        Assert.Equal(18, defenders.Length);
        Assert.Equal(Enum.GetValues<Element>().Order(), defenders.Order());
        Assert.Equal(defenders.Length, row.Length);
        for (int i = 0; i < defenders.Length; i++)
        {
            float expected = row[i] switch { 'h' => .5f, '0' => 0, '2' => 2, '.' => 1, _ => throw new FormatException() };
            float actual = ElementEffectiveness.Against(attack, defenders[i]);
            Assert.True(expected == actual, $"{attack} vs {defenders[i]}: {actual}, expected {expected}");
        }
    }

    [Fact]
    public void AttackAndDefenseOrderAreAsymmetric()
    {
        Assert.Equal(2f, ElementEffectiveness.Against(Element.Water, Element.Fire));
        Assert.Equal(.5f, ElementEffectiveness.Against(Element.Fire, Element.Water));
        Assert.Equal(0f, ElementEffectiveness.Against(Element.Ground, Element.Flying));
        Assert.Equal(1f, ElementEffectiveness.Against(Element.Flying, Element.Ground));
    }

    [Theory]
    [InlineData(Element.Water, Element.Grass, .25f, 2)]
    [InlineData(Element.Fire, Element.Rock, 4f, 45)]
    [InlineData(Element.Fire, Element.Grass, 1f, 11)]
    public void DualTypesMultiplyBeforeTheExistingDamageFloor(Element primary, Element secondary, float effectiveness, int damage)
    {
        var battle = Create(defense: primary, defense2: secondary);
        var waterGun = moves["water-gun"];
        Assert.Equal(effectiveness, ElementEffectiveness.Against(waterGun.Element, primary, secondary));
        Assert.Equal(damage, Damage.Calculate(battle.Player, battle.Enemy, waterGun));
    }

    [Theory]
    [InlineData(Element.Water, null, 11)]
    [InlineData(Element.Normal, Element.Water, 11)]
    [InlineData(Element.Normal, Element.Grass, 7)]
    public void StabMatchesEitherSourceType(Element primary, Element? secondary, int damage)
    {
        var battle = Create(attack: primary, attack2: secondary);
        Assert.Equal(damage, Damage.Calculate(battle.Player, battle.Enemy, moves["water-gun"]));
    }

    [Theory]
    [InlineData(Element.Flying, Element.Rock)]
    [InlineData(Element.Rock, Element.Flying)]
    public void ImmuneProjectileIsAContactWithoutDamageOrSecondaryFeedback(Element primary, Element secondary)
    {
        var battle = Create(defense: primary, defense2: secondary);
        var move = moves["mud-slap"];
        var before = battle.Enemy.HP;
        var shot = new Projectile(battle.Player, move, battle.Enemy.Position - new Vector2(10, 0), Vector2.UnitX);
        battle.Projectiles.Add(shot);
        battle.Update(Battle.FixedStepSeconds);
        var hit = Assert.Single(battle.Events);
        Assert.True(shot.Expired);
        Assert.Empty(battle.Projectiles);
        Assert.Equal("hit", hit.Kind);
        Assert.Equal("immune", hit.Outcome);
        Assert.Equal(0f, hit.Effectiveness);
        Assert.Equal(0, Damage.Calculate(battle.Player, battle.Enemy, move));
        Assert.Equal(0, hit.HpLost);
        Assert.Equal(before, battle.Enemy.HP);
        Assert.Equal(0, battle.Enemy.HurtTime);
        Assert.Equal(0, battle.Enemy.KnockbackRemaining);
        Assert.Equal(0, battle.HitstopRemaining);
        Assert.Null(hit.Feedback);
        Assert.Null(hit.Stat);
        Assert.Empty(battle.Enemy.Effects);
        Assert.Equal(1, battle.Hits);
        Assert.Equal(0, battle.Misses);
        Assert.Null(CombatAudio.CueFor(hit));
        var feedback = new ImpactFeedback();
        feedback.Add(hit);
        Assert.Equal(0, feedback.FlashCount);
        Assert.False(feedback.Shaking);
        var timeline = new EffectTimeline();
        timeline.Add(hit, shot.Position, hit.Position);
        var label = Assert.Single(timeline.Bursts);
        Assert.Equal(("effectiveness", "IMUNE"), (label.Kind, label.Text));
        Assert.Empty(timeline.Marks);
    }

    [Fact]
    public void ImmuneTackleMakesContactWithoutBecomingATrajectoryMiss()
    {
        var battle = Create(defense: Element.Ghost, enemyX: 219);
        Assert.True(battle.Order(0));
        for (int tick = 0; tick < 95; tick++) battle.Update(Battle.FixedStepSeconds);
        var hit = Assert.Single(battle.Events, e => e.Kind == "hit");
        Assert.Equal(("immune", "tackle"), (hit.Outcome, hit.MoveId));
        Assert.Equal(0, battle.Misses);
        Assert.Equal(battle.Enemy.MaxHP, battle.Enemy.HP);
    }

    [Theory]
    [InlineData("growl", AttributeKind.Attack)]
    [InlineData("tail-whip", AttributeKind.Defense)]
    public void StatusEffectsIgnoreDamageImmunity(string id, AttributeKind attribute)
    {
        var battle = Create(defense: Element.Ghost);
        battle.Player.Moves[0] = new(moves[id]);
        Assert.True(battle.Order(0));
        for (int tick = 0; tick < 95; tick++) battle.Update(Battle.FixedStepSeconds);
        var hit = Assert.Single(battle.Events, e => e.Kind == "hit");
        Assert.Equal("attribute", hit.Outcome);
        Assert.Null(hit.Effectiveness);
        Assert.Equal(0, hit.HpLost);
        Assert.Equal(-1, battle.Enemy.Stage(attribute));
    }

    [Theory]
    [InlineData(Element.Grass, "POUCO EFETIVO")]
    [InlineData(Element.Fire, "SUPER EFETIVO")]
    [InlineData(Element.Normal, null)]
    public void FeedbackKeepsActualDamageAndLabelsOnlyNonneutralHits(Element defense, string? label)
    {
        var battle = Create(defense: defense);
        var move = moves["water-gun"];
        battle.Projectiles.Add(new(battle.Player, move, battle.Enemy.Position - new Vector2(10, 0), Vector2.UnitX));
        battle.Update(Battle.FixedStepSeconds);
        var hit = Assert.Single(battle.Events);
        var timeline = new EffectTimeline();
        timeline.Add(hit, Vector2.Zero, hit.Position);
        Assert.Equal("-" + hit.HpLost, Assert.Single(timeline.Bursts, b => b.Kind == "number").Text);
        if (label == null)
            Assert.DoesNotContain(timeline.Bursts, b => b.Kind == "effectiveness");
        else
            Assert.Equal(label, Assert.Single(timeline.Bursts, b => b.Kind == "effectiveness").Text);
    }

    [Fact]
    public void SingleTypeCatalogsLoadAndInvalidOrDuplicateTypesAreRejected()
    {
        string source = Path.Combine(assets, "species.json");
        var canonical = SpeciesData.Load(source, moves);
        Assert.All(canonical.Species, entry =>
        {
            Assert.Equal(entry.Id switch { "0252" => Element.Grass, "0255" => Element.Fire, _ => Element.Water }, entry.Element);
            Assert.Null(entry.SecondaryElement);
        });
        using var stream = new MemoryStream();
        SpeciesData.Write(stream, canonical);
        using var exported = JsonDocument.Parse(stream.ToArray());
        Assert.All(exported.RootElement.GetProperty("species").EnumerateArray(), entry =>
            Assert.False(entry.TryGetProperty("secondaryElement", out _)));
        var species = canonical.Species[0];
        Assert.Throws<InvalidDataException>(() => Validate(species with { SecondaryElement = species.Element }));
        Assert.Throws<InvalidDataException>(() => Validate(species with { SecondaryElement = (Element)99 }));
        Assert.Throws<InvalidDataException>(() => Validate(species with { Element = (Element)(-1) }));

        var json = JsonNode.Parse(File.ReadAllText(source))!;
        json["species"]![0]!.AsObject().Remove("element");
        string file = Path.GetTempFileName();
        try
        {
            File.WriteAllText(file, json.ToJsonString());
            Assert.Throws<JsonException>(() => SpeciesData.Load(file, moves));
        }
        finally { File.Delete(file); }

        SpeciesCatalog Validate(SpeciesDefinition entry) =>
            SpeciesData.Validate(canonical with { Species = canonical.Species.SetItem(0, entry) }, moves);
    }

    [Fact]
    public void SimulatedBattlesUseDualTypesAndCountImmuneContactsAsHits()
    {
        var first = BattleSpecies.Player();
        var second = BattleSpecies.Enemy();
        var result = new BattleSimulation(new(6, 258, 12), new(new(0, 0, 480, 270), [], 160, 130, 192, 130),
            moves, (first.Species with { Speed = .1f, MoveIds = ["mud-slap", "mud-slap", "mud-slap", "mud-slap"] }, first.Animations),
            (second.Species with { Speed = .1f, SecondaryElement = Element.Flying, MoveIds = ["growl", "growl", "growl", "growl"] },
                second.Animations)).Run();
        Assert.Equal(Element.Flying, result.Second.Species.SecondaryElement);
        var mud = Assert.Single(result.Combatants[0].Moves);
        Assert.Equal("mud-slap", mud.MoveId);
        Assert.True(mud.ImmuneContacts > 0);
        Assert.Equal(mud.Hits, mud.ImmuneContacts);
        Assert.Equal(mud.ImmuneContacts, Assert.Single(result.Species.Single(s => s.Id == first.Species.Id).Moves).ImmuneContacts);
        Assert.Equal(0, mud.Damage);
        Assert.Equal(0, result.Combatants[1].DamageTaken);
        Assert.Equal(mud.Hits / (double)(mud.Hits + mud.Misses), mud.HitRate);
    }

    private static Battle Create(Element attack = Element.Water, Element? attack2 = null,
        Element defense = Element.Normal, Element? defense2 = null, int enemyX = 250)
    {
        var a = BattleSpecies.Player();
        var b = BattleSpecies.Enemy();
        var battle = new Battle(new(new(0, 0, 600, 300)), moves,
            (a.Species with { Element = attack, SecondaryElement = attack2 }, a.Animations),
            (b.Species with { Element = defense, SecondaryElement = defense2 }, b.Animations),
            new(200, 150), new(enemyX, 150));
        CombatTests.FreezeEnemy(battle);
        return battle;
    }
}
