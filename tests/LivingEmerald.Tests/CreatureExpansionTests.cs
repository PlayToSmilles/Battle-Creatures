using System.Numerics;
using LivingEmerald.Core;
using LivingEmerald.Game;
using Microsoft.Xna.Framework.Input;
using Xunit;
using Rectangle = Microsoft.Xna.Framework.Rectangle;
using Route = LivingEmerald.Game.DeveloperLabPanel.InputResult;

namespace LivingEmerald.Tests;

public sealed class CreatureExpansionTests
{
    private static Dictionary<string, MoveDefinition> Moves() => MoveData.Load(Path.Combine(BattleSpecies.Assets, "moves.json"));
    private static SpeciesCatalog Catalog => BattleSpecies.Catalog;
    public static IEnumerable<object[]> Pairings => Catalog.Species.SelectMany(a => Catalog.Species.Select(b => new object[] { a.Id, b.Id }));

    private static Battle Create(Dictionary<string, MoveDefinition> moves, SpeciesCatalog catalog)
    {
        (SpeciesDefinition, Dictionary<string, AnimationClip>) Actor(string id) =>
            (catalog.Species.First(s => s.Id == id), BattleSpecies.Participant(id).Animations);
        return new(new(new(0, 0, 1000, 1000)), moves, Actor(catalog.PlayerId), Actor(catalog.EnemyId), new(300, 300), new(750, 750));
    }

    [Theory]
    [InlineData("0252", "Treecko", Element.Grass, 55, 48, 72, 58, 56, "pound,leafage,quick-attack,leer")]
    [InlineData("0255", "Torchic", Element.Fire, 65, 50, 76, 55, 46, "scratch,ember,peck,growl")]
    public void CanonicalRecordsContainExactlyTheApprovedExperimentalValues(string id, string name, Element type,
        float attack, float defense, float specialAttack, float specialDefense, float speed, string loadout)
    {
        var (species, clips) = BattleSpecies.Participant(id);
        Assert.Equal(name, species.Name); Assert.Equal(100, species.MaxHP); Assert.Equal(type, species.Element);
        Assert.Null(species.SecondaryElement); Assert.Equal(8, species.Radius);
        Assert.Equal((attack, defense, specialAttack, specialDefense, speed),
            (species.Attack, species.Defense, species.SpecialAttack, species.SpecialDefense, species.Speed));
        Assert.Equal(loadout.Split(','), species.MoveIds.ToArray());
        Assert.Equal($"sprites/{id}", species.SpriteDirectory); Assert.Equal($"sprites/{id}/AnimData.xml", species.AnimationPath);
        foreach (string move in species.MoveIds) Assert.Contains(Moves()[move].Animation, clips.Keys);
        Assert.Equal(("0258", "0007"), (Catalog.PlayerId, Catalog.EnemyId));
    }

    [Theory]
    [MemberData(nameof(Pairings))]
    public void EveryPairCanBeSelectedAppliedResetAndRestoredThroughTheExistingLab(string player, string enemy)
    {
        var lab = new Lab(); lab.OpenSpecies(); lab.ChooseDuel(player, enemy);
        var battle = lab.Apply(); Assert.Equal((player, enemy), (battle.Player.SpeciesId, battle.Enemy.SpeciesId));
        Assert.Equal(Catalog.Species.First(s => s.Id == player).Name, battle.Player.Name);
        Assert.Equal(Catalog.Species.First(s => s.Id == enemy).Name, battle.Enemy.Name);
        battle.Player.TakeDamage(10); battle.Player.ApplyEffect(AttributeKind.Speed, -1, 5); battle.Reset();
        Assert.Equal((player, enemy), (battle.Player.SpeciesId, battle.Enemy.SpeciesId));
        Assert.Equal(100, battle.Player.HP); Assert.Empty(battle.Player.Effects);
        lab.Frame(presses: [Keys.F1]); lab.Click(400, 163); // Restore all then apply explicitly.
        Assert.Equal((player, enemy), (battle.Player.SpeciesId, battle.Enemy.SpeciesId));
        var restored = lab.Apply(); Assert.Equal(("0258", "0007"), (restored.Player.SpeciesId, restored.Enemy.SpeciesId));
    }

    [Theory]
    [MemberData(nameof(Pairings))]
    public void SmallTwoBattleSampleRunsEveryOrderedPairIncludingMirrors(string firstId, string secondId)
    {
        var simulation = new BattleSimulation(new(2, 44, 12), new(new(24, 82, 432, 118),
            [new(78, 100, 18, 13), new(382, 159, 20, 13)], 163.2f, 143.1f, 316.8f, 124.2f),
            Moves(), BattleSpecies.Participant(firstId), BattleSpecies.Participant(secondId));
        var result = simulation.Run();
        Assert.Equal(2, result.Battles.Length); Assert.False(result.Cancelled);
        Assert.Equal(firstId, result.First.Species.Id); Assert.Equal(secondId, result.Second.Species.Id);
        Assert.True(result.Battles[0].FirstOnLeft); Assert.False(result.Battles[1].FirstOnLeft);
        Assert.All(result.Battles, b => { Assert.InRange(b.FirstHP, 0, 100); Assert.InRange(b.SecondHP, 0, 100); Assert.InRange(b.Ticks, 1, 12 * 60); });
        Assert.Equal(firstId == secondId ? 1 : 2, result.Species.Length);
        Assert.Equal(2, result.Combatants.Length);
    }

    [Theory]
    [InlineData("0252")]
    [InlineData("0255")]
    public void MirrorsKeepDamagePpCooldownStagesAnimationAndResetIndependent(string id)
    {
        var battle = Create(Moves(), Catalog with { PlayerId = id, EnemyId = id });
        CombatTests.FreezeEnemy(battle);
        battle.Player.TakeDamage(3); battle.Player.ApplyEffect(AttributeKind.Attack, -1, 10);
        Assert.Equal(100, battle.Enemy.HP); Assert.Empty(battle.Enemy.Effects);
        Assert.NotSame(battle.Player.Moves[1], battle.Enemy.Moves[1]);
        battle.SetManualAim(Vector2.UnitX); Assert.True(battle.Order(1));
        battle.Update(Battle.FixedStepSeconds);
        Assert.Equal(battle.Player.Moves[1].Definition.PP - 1, battle.Player.Moves[1].PP);
        Assert.Equal(battle.Enemy.Moves[1].Definition.PP, battle.Enemy.Moves[1].PP);
        Assert.True(battle.Player.Moves[1].Cooldown > 0); Assert.Equal(0, battle.Enemy.Moves[1].Cooldown);
        Assert.Equal("Hurt", SpriteSet.Animation(battle.Player)); Assert.Equal("Idle", SpriteSet.Animation(battle.Enemy));
        for (int i = 0; i < 18; i++) battle.Update(Battle.FixedStepSeconds);
        Assert.Equal("Charge", SpriteSet.Animation(battle.Player)); Assert.Equal("Idle", SpriteSet.Animation(battle.Enemy));
        battle.Player.TakeDamage(100); Assert.True(battle.Finished); Assert.Equal("Faint", SpriteSet.Animation(battle.Player));
        battle.Reset(); Assert.False(battle.Finished); Assert.Empty(battle.Player.Effects); Assert.Equal(100, battle.Player.HP);
    }

    [Theory]
    [InlineData("0252")]
    [InlineData("0255")]
    public void NewSpeedsWorkInEightDirectionsWithoutChangingDodgeDistance(string id)
    {
        var battle = Create(Moves(), Catalog with { PlayerId = id });
        foreach (var direction in new[] { new Vector2(1,0), new(1,1), new(0,1), new(-1,1), new(-1,0), new(-1,-1), new(0,-1), new(1,-1) })
        {
            battle.Reset(); CombatTests.FreezeEnemy(battle); var start = battle.Player.Position;
            battle.SetManualMovement(direction);
            for (int i = 0; i < 60; i++) battle.Update(Battle.FixedStepSeconds);
            Assert.Equal(battle.Player.Speed, Vector2.Distance(start, battle.Player.Position), 2);
            var dodgeStart = battle.Player.Position; Assert.True(battle.TryManualDodge());
            battle.SetManualMovement(Vector2.Zero);
            for (int i = 0; i < 10; i++) battle.Update(Battle.FixedStepSeconds);
            Assert.Equal(22, Vector2.Distance(dodgeStart, battle.Player.Position), 2);
        }
    }

    [Theory]
    [InlineData("0252")]
    [InlineData("0255")]
    public void EditingAttributesAndLoadoutRestoresTheRegisteredSpeciesWithoutChangingFiles(string id)
    {
        var lab = new Lab(); lab.OpenSpecies();
        int index = Catalog.Species.IndexOf(Catalog.Species.First(s => s.Id == id));
        for (int i = 0; i < index; i++) lab.Click(456, 46);
        lab.Click(456, 91); lab.Click(350, 115); lab.Frame(text: "123"); // HP
        lab.Click(456, 77); lab.Click(454, 115); // Equipped first move -> next entry.
        lab.Click(456, 77); // Duel, choose player from the existing list.
        for (int i = 0; i < index; i++) lab.Click(454, 115);
        var edited = lab.Apply(); Assert.Equal(id, edited.Player.SpeciesId); Assert.Equal(123, edited.Player.HP);
        Assert.NotEqual(Catalog.Species[index].MoveIds[0], edited.Player.Moves[0].Definition.Id);
        edited.Player.TakeDamage(4); edited.Reset(); Assert.Equal(123, edited.Player.HP);
        lab.Frame(presses: [Keys.F1]); lab.Click(280, 163);
        var restored = lab.Apply(); Assert.Equal(100, restored.Player.HP);
        Assert.Equal(Catalog.Species[index].MoveIds[0], restored.Player.Moves[0].Definition.Id);
        Assert.Equal(100, Catalog.Species[index].MaxHP);
    }

    [Fact]
    public void OldTwoSpeciesProfileIsPreservedDuringLoadSaveAndFreshExport()
    {
        var directory = Directory.CreateTempSubdirectory("old-species-profile-");
        try
        {
            var files = new DeveloperLabFiles(directory.FullName); files.SaveSpecies(BattleSpecies.HistoricalCatalog, Moves());
            byte[] original = File.ReadAllBytes(files.SpeciesPath);
            var lab = new Lab(files); lab.OpenSpecies(); lab.Click(400, 177);
            Assert.Equal(("0258", "0007"), (lab.Apply().Player.SpeciesId, lab.LastCatalog!.EnemyId));
            Assert.Equal(4, lab.LastCatalog.Species.Length);
            Assert.Throws<InvalidDataException>(() => files.SaveSpecies(Catalog, Moves()));
            string export = files.ExportSpecies(Catalog, Moves()); Assert.Equal(4, SpeciesData.Load(export, Moves()).Species.Length);
            Assert.Equal(original, File.ReadAllBytes(files.SpeciesPath));
        }
        finally { directory.Delete(true); }
    }

    private sealed class Lab
    {
        public DeveloperLabPanel Panel { get; }
        public SpeciesCatalog? LastCatalog { get; private set; }
        public Lab(DeveloperLabFiles? files = null) => Panel = new(Moves(), files, Catalog);
        public Route Frame(int x = 0, int y = 0, bool down = false, string text = "", Keys[]? presses = null) =>
            Panel.RouteInput(new Rectangle(0,0,480,270), new Vector2(x,y), down ? ButtonState.Pressed : ButtonState.Released,
                new KeyboardState(), (presses ?? []).ToHashSet(), new Queue<char>(text), true);
        public Route Click(int x, int y) { Frame(x,y,true); return Frame(x,y); }
        public void OpenSpecies() { Frame(presses: [Keys.F1]); Click(446,31); }
        public void ChooseDuel(string player, string enemy)
        {
            Click(456,77); Click(456,77);
            string[] ids = Catalog.Species.Select(s => s.Id).ToArray();
            for (int i = 0; i < Array.IndexOf(ids,player); i++) Click(454,115);
            Click(456,91);
            int steps = (Array.IndexOf(ids,enemy) - Array.IndexOf(ids,Catalog.EnemyId) + ids.Length) % ids.Length;
            for (int i = 0; i < steps; i++) Click(454,115);
        }
        public Battle Apply()
        {
            Assert.Equal(Route.Apply, Click(350,150));
            return Assert.IsType<Battle>(Panel.Apply((moves, species, _, _) => { LastCatalog = species; return Create(moves, species!); }));
        }
    }
}
