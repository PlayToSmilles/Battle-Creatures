using System.Numerics;
using LivingEmerald.Core;
using LivingEmerald.Game;
using LivingEmerald.Game.VisualEffects;
using Microsoft.Xna.Framework.Input;
using Xunit;
using Rectangle = Microsoft.Xna.Framework.Rectangle;
using Route = LivingEmerald.Game.DeveloperLabPanel.InputResult;

namespace LivingEmerald.Tests;

public sealed class SpeciesTests
{
    private const float Dt = 1f / 60;
    private static Dictionary<string, MoveDefinition> Moves() =>
        MoveData.Load(Path.Combine(BattleSpecies.Assets, "moves.json"));

    [Theory]
    [InlineData("0258", "Mudkip", "mud-slap", "growl")]
    [InlineData("0007", "Squirtle", "bubble", "tail-whip")]
    public void CatalogPreservesExistingStatsLoadoutsAndClips(string id, string name, string third, string fourth)
    {
        var (species, animations) = BattleSpecies.Participant(id);
        Assert.Equal(name, species.Name);
        Assert.Equal(100, species.MaxHP);
        Assert.Equal((65f, 58f, 62f, 60f), (species.Attack, species.Defense, species.SpecialAttack, species.SpecialDefense));
        Assert.Equal((44f, 8f, Element.Water), (species.Speed, species.Radius, species.Element));
        Assert.Equal(new[] { "tackle", "water-gun", third, fourth }, species.MoveIds.ToArray());
        foreach (var moveId in species.MoveIds) Assert.Contains(Moves()[moveId].Animation, animations.Keys);
        Assert.True(Directory.Exists(SpeciesData.ResolveAsset(BattleSpecies.Assets, species.SpriteDirectory)));
        Assert.Throws<InvalidDataException>(() =>
            SpeciesData.ResolveAsset(BattleSpecies.Assets, species.AnimationPath.Replace("AnimData", "animdata")));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void InvalidSpeciesOrReferencesAreRejected(int variation)
    {
        var good = BattleSpecies.HistoricalCatalog;
        var species = good.Species[0];
        var invalid = variation switch
        {
            0 => good with { PlayerId = "unknown" },
            1 => good with { Species = good.Species.Add(species) },
            2 => good with { Species = good.Species.SetItem(0, species with { MaxHP = 0 }) },
            3 => good with { Species = good.Species.SetItem(0, species with { Radius = float.NaN }) },
            4 => good with { Species = good.Species.SetItem(0, species with { MoveIds = ["tackle"] }) },
            5 => good with { Species = good.Species.SetItem(0, species with { MoveIds = species.MoveIds.SetItem(3, "unknown") }) },
            _ => good with { Species = good.Species.SetItem(0, species with { AnimationPath = "../AnimData.xml" }) }
        };
        Assert.Throws<InvalidDataException>(() => SpeciesData.Validate(invalid, Moves()));
        Assert.Throws<InvalidDataException>(() => SpeciesData.ResolveAsset(BattleSpecies.Assets, "sprites/absent/AnimData.xml"));
    }

    [Theory]
    [InlineData("0258", "0258")]
    [InlineData("0007", "0007")]
    [InlineData("0007", "0258")]
    public void CombatantsKeepIndependentSlotsPositionDamageAndFeedback(string playerId, string enemyId)
    {
        var battle = CreateBattle(Moves(), BattleSpecies.HistoricalCatalog with { PlayerId = playerId, EnemyId = enemyId });
        var player = battle.Player;
        var enemy = battle.Enemy;
        Assert.Equal((playerId, enemyId), (player.SpeciesId, enemy.SpeciesId));
        Assert.NotEqual(player.CombatantId, enemy.CombatantId);
        var move = player.Moves[1].Definition;
        Assert.Same(move, enemy.Moves[1].Definition);
        Assert.NotSame(player.Moves[1], enemy.Moves[1]);
        CombatTests.FreezeEnemy(battle);
        player.TakeDamage(2);
        battle.SetManualAim(Vector2.UnitX);
        Assert.True(battle.Order(1));
        for (int frame = 0; frame < 90 && battle.Hits == 0; frame++)
        {
            int eventsBefore = battle.Events.Count;
            battle.Update(Dt);
            if (battle.Events.Skip(eventsBefore).Any(e => e.Kind == "launch"))
                Assert.Equal("Shoot", SpriteSet.Animation(player));
        }
        var impact = Assert.Single(battle.Events, e => e.Kind == "hit");
        Assert.Equal(playerId, impact.SourceId);
        Assert.Equal(enemyId, impact.TargetId);
        Assert.Equal(player.CombatantId, impact.SourceCombatantId);
        Assert.Equal(enemy.CombatantId, impact.TargetCombatantId);
        Assert.Equal(player.MaxHP - 2, player.HP);
        Assert.True(enemy.HP < enemy.MaxHP);
        Assert.Equal(move.PP - 1, player.Moves[1].PP);
        Assert.Equal(move.PP, enemy.Moves[1].PP);
        Assert.True(player.Moves[1].Cooldown > 0);
        Assert.Equal(0, enemy.Moves[1].Cooldown);
        Assert.NotEqual(player.Position, enemy.Position);
        Assert.Equal("Hurt", SpriteSet.Animation(enemy));
        var feedback = new ImpactFeedback();
        feedback.Add(impact);
        Assert.True(feedback.Flash(enemy.CombatantId) > 0);
        Assert.Equal(0, feedback.Flash(player.CombatantId));
    }

    [Fact] public void CollisionUsesEachCombatantsConfiguredRadius()
    {
        var canonical = BattleSpecies.HistoricalCatalog;
        var catalog = canonical with { Species = canonical.Species.SetItem(0, canonical.Species[0] with { Radius = 16 }) };
        var battle = CreateBattle(Moves(), catalog);
        battle.World.MoveFighter(battle.Player, battle.Enemy, Vector2.UnitX, 100, 1);
        Assert.Equal(16, battle.Player.Radius);
        Assert.Equal(8, battle.Enemy.Radius);
        Assert.Equal(24, Vector2.Distance(battle.Player.Position, battle.Enemy.Position), 3);
    }

    [Fact] public void MirroredSpeciesStillGiveOnlyTheRivalAutomaticOrders()
    {
        var catalog = BattleSpecies.HistoricalCatalog with { EnemyId = BattleSpecies.HistoricalCatalog.PlayerId };
        var battle = CreateBattle(Moves(), catalog);
        for (int frame = 0; frame < 400; frame++) battle.Update(Dt);
        Assert.Contains(battle.Events, e => e.Kind == "prepare" && e.SourceCombatantId == battle.Enemy.CombatantId);
        Assert.DoesNotContain(battle.Events, e => e.Kind == "prepare" && e.SourceCombatantId == battle.Player.CombatantId);
    }

    [Fact] public void EditorAppliesStatsSlotsAndRosterTogetherAndRestoresTheSelectedSpecies()
    {
        var lab = new Lab();
        lab.OpenSpecies();
        lab.Click(456, 91); // HP
        lab.Click(350, 115);
        lab.Frame("205");
        lab.Click(456, 77); // Equipped moves
        lab.Click(454, 115); // slot 1: tackle -> water gun
        lab.Click(456, 77); // Duel
        lab.Click(456, 91); // Rival
        lab.Click(454, 115); // Squirtle -> Mudkip
        var active = lab.Apply();
        Assert.Equal(("0258", "0258"), (active.Player.SpeciesId, active.Enemy.SpeciesId));
        Assert.Equal((205, 205), (active.Player.HP, active.Enemy.HP));
        Assert.Equal("water-gun", active.Player.Moves[0].Definition.Id);
        Assert.NotSame(active.Player.Moves[0], active.Enemy.Moves[0]);

        lab.Frame(presses: [Keys.F1]);
        lab.Click(280, 163); // Restore selected species.
        Assert.Equal(205, active.Player.HP);
        var restored = lab.Apply();
        Assert.Equal("0258", restored.Enemy.SpeciesId);
        Assert.Equal((100, 100), (restored.Player.HP, restored.Enemy.HP));
        Assert.Equal("tackle", restored.Player.Moves[0].Definition.Id);
    }

    [Fact] public void EditorRejectsInvalidAttributesAndCanRestoreTheCanonicalRoster()
    {
        var lab = new Lab();
        lab.OpenSpecies();
        lab.Click(456, 91);
        lab.Click(350, 115);
        lab.Frame("0");
        Assert.Equal(Route.Apply, lab.Click(350, 150));
        Assert.Null(lab.Panel.Apply((_, _, _, _) => throw new InvalidOperationException("Invalid draft reached the battle factory.")));
        Assert.True(lab.Panel.IsOpen);
        lab.Click(400, 163); // Restore all.
        var restored = lab.Apply();
        Assert.Equal(("0258", "0007"), (restored.Player.SpeciesId, restored.Enemy.SpeciesId));
    }

    [Fact] public void DuelProfilesApplyIndependentlyAndStayOutOfSpeciesFiles()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"living-emerald-behavior-{Guid.NewGuid():N}");
        try
        {
            var files = new DeveloperLabFiles(folder);
            var lab = new Lab(files);
            lab.OpenSpecies();
            lab.Click(456, 77); lab.Click(456, 77); // Duelo.
            lab.Click(456, 91); // Rival.
            lab.Click(454, 115); // Same species as player.
            lab.Click(456, 91); lab.Click(454, 115); // Aggressive player.
            lab.Click(456, 91); lab.Click(432, 115); // Strategic rival by wrapping left.
            lab.Click(280, 177); // Save only the existing species draft.
            var battle = lab.Apply();
            Assert.Equal(battle.Player.SpeciesId, battle.Enemy.SpeciesId);
            Assert.Equal(BehaviorProfile.Aggressive, battle.Player.Profile);
            Assert.Equal(BehaviorProfile.Strategic, battle.Enemy.Profile);

            var reopened = new Lab(files);
            reopened.OpenSpecies();
            reopened.Click(400, 177);
            var loaded = reopened.Apply();
            Assert.Equal(loaded.Player.SpeciesId, loaded.Enemy.SpeciesId);
            Assert.Equal(BehaviorProfile.Balanced, loaded.Player.Profile);
            Assert.Equal(BehaviorProfile.Balanced, loaded.Enemy.Profile);

            lab.OpenSpecies();
            lab.Click(400, 177); // Loading species does not replace the current profile draft.
            var retained = lab.Apply();
            Assert.Equal(BehaviorProfile.Strategic, retained.Enemy.Profile);
            lab.OpenSpecies();
            lab.Click(400, 163); // Restore all.
            Assert.Equal(BehaviorProfile.Balanced, lab.Apply().Enemy.Profile);
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true); }
    }

    [Fact] public void SpeciesProfileAndExportRetainTheRosterAndRejectEditedResourcePaths()
    {
        var directory = Directory.CreateTempSubdirectory("battle-species-profile-");
        try
        {
            var files = new DeveloperLabFiles(directory.FullName);
            var catalog = BattleSpecies.HistoricalCatalog with { PlayerId = "0007", EnemyId = "0007" };
            files.SaveSpecies(catalog, Moves());
            var exported = files.ExportSpecies(catalog, Moves());
            Assert.Equal("0007", SpeciesData.Load(exported, Moves()).PlayerId);

            var reopened = new Lab(files);
            reopened.OpenSpecies();
            reopened.Click(400, 177);
            var active = reopened.Apply();
            Assert.Equal(("0007", "0007"), (active.Player.SpeciesId, active.Enemy.SpeciesId));

            var pathsChanged = catalog with { PlayerId = "0258", Species = catalog.Species.SetItem(0,
                catalog.Species[0] with { AnimationPath = "sprites/0007/AnimData.xml" }) };
            files.SaveSpecies(pathsChanged, Moves());
            reopened.Frame(presses: [Keys.F1]);
            reopened.Click(400, 177);
            Assert.Equal("0007", reopened.Apply().Player.SpeciesId);
        }
        finally { directory.Delete(recursive: true); }
    }

    [Fact]
    public void EditorRoundTripsBothTypesAndCanRemoveTheOptionalType()
    {
        var directory = Directory.CreateTempSubdirectory("battle-dual-type-");
        try
        {
            var files = new DeveloperLabFiles(directory.FullName);
            var lab = new Lab(files);
            lab.OpenSpecies();
            for (int i = 0; i < 8; i++) lab.Click(456, 91);
            var names = Enum.GetValues<Element>();
            int primarySteps = Array.IndexOf(names, Element.Fire) - Array.IndexOf(names, Element.Water);
            for (int i = 0; i < primarySteps; i++) lab.Click(454, 115);
            lab.Click(456, 91);
            int optionalSteps = 1 + Array.IndexOf(names, Element.Flying);
            for (int i = 0; i < optionalSteps; i++) lab.Click(454, 115);
            lab.Click(280, 177); // Save draft.
            lab.Click(280, 190); // Export the same draft.
            var saved = files.LoadSpecies(Moves()).Species[0];
            var exported = SpeciesData.Load(Assert.Single(Directory.GetFiles(Path.Combine(directory.FullName, "exports"))), Moves());
            Assert.Equal((Element.Fire, Element.Flying), (saved.Element, saved.SecondaryElement!.Value));
            Assert.Equal(saved.SecondaryElement, exported.Species[0].SecondaryElement);
            Assert.Equal(Element.Flying, lab.Apply().Player.SecondaryElement);

            var reopened = new Lab(files);
            reopened.OpenSpecies();
            reopened.Click(400, 177);
            var applied = reopened.Apply();
            Assert.Equal(Element.Fire, applied.Player.Element);
            Assert.Equal(Element.Flying, applied.Player.SecondaryElement);
            Assert.Null(applied.Enemy.SecondaryElement);

            reopened.Frame(presses: [Keys.F1]);
            for (int i = 0; i < 9; i++) reopened.Click(456, 91);
            for (int i = 0; i < optionalSteps; i++) reopened.Click(431, 115);
            Assert.Null(reopened.Apply().Player.SecondaryElement);

            reopened.Frame(presses: [Keys.F1]);
            reopened.Click(280, 163);
            var restored = reopened.Apply();
            Assert.Equal(Element.Water, restored.Player.Element);
            Assert.Null(restored.Player.SecondaryElement);
        }
        finally { directory.Delete(recursive: true); }
    }

    private static Battle CreateBattle(Dictionary<string, MoveDefinition> moves, SpeciesCatalog catalog,
        (BehaviorProfile Player, BehaviorProfile Enemy) profiles = default)
    {
        (SpeciesDefinition, Dictionary<string, AnimationClip>) Participant(string id) =>
            (catalog.Species.First(s => s.Id == id), BattleSpecies.Participant(id).Animations);
        return new(new(new(0, 0, 640, 320)), moves, Participant(catalog.PlayerId), Participant(catalog.EnemyId),
            new(200, 150), new(250, 150), playerProfile: profiles.Player, enemyProfile: profiles.Enemy);
    }

    private sealed class Lab(DeveloperLabFiles? files = null)
    {
        public DeveloperLabPanel Panel { get; } = new(Moves(), files, BattleSpecies.HistoricalCatalog);

        public Route Frame(string text = "", Keys[]? presses = null, int x = 0, int y = 0, bool down = false) =>
            Panel.RouteInput(new Rectangle(0, 0, 480, 270), new Vector2(x, y),
                down ? ButtonState.Pressed : ButtonState.Released, new KeyboardState(),
                (presses ?? []).ToHashSet(), new Queue<char>(text), true);

        public Route Click(int x, int y)
        {
            Frame(x: x, y: y, down: true);
            return Frame(x: x, y: y);
        }

        public void OpenSpecies()
        {
            Frame(presses: [Keys.F1]);
            Click(446, 31);
        }

        public Battle Apply()
        {
            Assert.Equal(Route.Apply, Click(350, 150));
            return Assert.IsType<Battle>(Panel.Apply((moves, species, _, profiles) => CreateBattle(moves, species!, profiles)));
        }
    }
}
