using System.Numerics;
using System.Text.Json.Nodes;
using LivingEmerald.Core;
using LivingEmerald.Game;
using LivingEmerald.Game.VisualEffects;
using Microsoft.Xna.Framework.Input;
using Xunit;
using Rectangle = Microsoft.Xna.Framework.Rectangle;
using Route = LivingEmerald.Game.DeveloperLabPanel.InputResult;

namespace LivingEmerald.Tests;

public sealed class DeveloperLabTests
{
    private const float Dt = 1f / 60;
    private static readonly string MovePath = Path.Combine(AppContext.BaseDirectory, "assets", "moves.json");
    private static Battle CreateBattle(Dictionary<string, MoveDefinition> moves) => ImpactTests.Create(enemy: new(450, 150), moves: moves);

    [Theory]
    [InlineData(0, "water-gun", "180", 180, false, 1)]
    [InlineData(1, "mud-slap", "135", 135, false, 2)]
    [InlineData(2, "bubble", "100", 100, true, 2)]
    [InlineData(0, "water-gun", "173,25", 173.25f, false, 1)]
    [InlineData(1, "mud-slap", "211.5", 211.5f, false, 2)]
    [InlineData(2, "bubble", "720", 720, true, 2)]
    public void EditorChangesPhysicalDisplacementInTheExistingBattle(int selection, string id, string input,
        float expectedSpeed, bool enemy, int slot)
    {
        var lab = new Lab();
        lab.Open();
        lab.Edit(selection, input);
        var battle = lab.Apply();
        var owner = enemy ? battle.Enemy : battle.Player;
        var rival = enemy ? battle.Player : battle.Enemy;
        Assert.Equal(id, owner.Moves[slot].Definition.Id);
        owner.Active = null; // Release the reused stationary-enemy fixture when the enemy is the shooter.
        owner.PendingSlot = slot;
        battle.TryStart(owner, rival, Vector2.UnitY);
        for (int frame = 0; frame < 120 && battle.Projectiles.Count == 0; frame++) battle.Update(Dt);
        var projectile = Assert.Single(battle.Projectiles);
        Assert.Equal(expectedSpeed, projectile.Move.ProjectileSpeed);
        var start = projectile.Position;
        var distance = projectile.Distance;
        battle.Update(Dt);
        Assert.Same(projectile, Assert.Single(battle.Projectiles));
        Assert.Equal(Vector2.UnitY, projectile.Direction);
        Assert.Equal(expectedSpeed * Dt, projectile.Position.Y - start.Y, 4);
        Assert.Equal(expectedSpeed * Dt, projectile.Distance - distance, 5);
    }

    [Theory]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("-Infinity")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("721")]
    [InlineData("1,2.3")]
    [InlineData("1e100")]
    [InlineData("")]
    public void InvalidDraftNeverReplacesExistingBattleOrPartiallyApplies(string input)
    {
        var lab = new Lab();
        lab.Open();
        lab.Edit(0, "180");
        var active = lab.Apply();
        active.Player.TakeDamage(7);
        active.Order(1);
        active.Update(Dt);

        lab.Open();
        lab.Edit(0, "190");
        lab.Edit(1, input);
        Assert.Equal(Route.Apply, lab.Key(Keys.Enter));
        Assert.Null(lab.Panel.Apply((_, _, _, _) => throw new InvalidOperationException("Factory must not be called.")));
        Assert.True(lab.Panel.IsOpen);
        Assert.Equal(180, active.Player.Moves[1].Definition.ProjectileSpeed);
        Assert.Equal(115, active.Player.Moves[2].Definition.ProjectileSpeed);
        Assert.Equal(24, active.Player.Moves[1].PP);
        Assert.Equal(active.Player.MaxHP - 7, active.Player.HP);
        Assert.Equal(Dt, active.Time);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(721)]
    public void LoaderUsesTheSameSpeedRange(float speed)
    {
        var moves = JsonNode.Parse(File.ReadAllText(MovePath))!;
        moves[1]!["projectileSpeed"] = speed;
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, moves.ToJsonString());
            Assert.Throws<InvalidDataException>(() => MoveData.Load(path));
        }
        finally { File.Delete(path); }
    }

    [Fact] public void CloseApplyResetAndRestoreKeepOriginalActiveAndDraftSeparate()
    {
        var lab = new Lab();
        var before = CreateBattle(lab.Original);
        before.Player.TakeDamage(30);
        before.Player.ApplyEffect(AttributeKind.Speed, -1, 4);
        before.Order(1);
        before.Update(Dt);
        lab.Open();
        lab.Edit(0, "180");
        Assert.Equal(Route.Consumed, lab.Key(Keys.Escape));
        Assert.False(lab.Panel.IsOpen);
        Assert.Equal(before.Player.MaxHP - 30, before.Player.HP);
        Assert.Equal(150, before.Player.Moves[1].Definition.ProjectileSpeed);

        lab.Open();
        Assert.Equal(Route.Apply, lab.Click(new(350, 150)));
        var active = Assert.IsType<Battle>(lab.Panel.Apply((moves, _, _, _) => CreateBattle(moves)));
        Assert.Equal(150, lab.Original["water-gun"].ProjectileSpeed);
        Assert.Equal(180, active.Player.Moves[1].Definition.ProjectileSpeed);
        Assert.Equal(active.Player.MaxHP, active.Player.HP);
        Assert.Equal(25, active.Player.Moves[1].PP);
        Assert.Equal(0, active.Player.Moves[1].Cooldown);
        Assert.Equal(0, active.Time);
        Assert.Null(active.Player.Active);
        Assert.Empty(active.Player.Effects);
        Assert.Empty(active.Projectiles);
        active.Player.TakeDamage(20);
        active.Reset();
        Assert.Equal(180, active.Player.Moves[1].Definition.ProjectileSpeed);
        Assert.Equal(active.Player.MaxHP, active.Player.HP);

        lab.Open();
        Assert.Equal(Route.Consumed, lab.Click(new(350, 163))); // Restore changes the draft only.
        Assert.Equal(180, active.Player.Moves[1].Definition.ProjectileSpeed);
        Assert.Equal(Route.Apply, lab.Click(new(350, 150)));
        var restored = Assert.IsType<Battle>(lab.Panel.Apply((moves, _, _, _) => CreateBattle(moves)));
        Assert.Equal(150, restored.Player.Moves[1].Definition.ProjectileSpeed);
        Assert.Equal(115, restored.Player.Moves[2].Definition.ProjectileSpeed);
        Assert.Equal(88, restored.Enemy.Moves[2].Definition.ProjectileSpeed);
    }

    [Fact] public void FailedConstructionLeavesPanelOpenAndCanRetryTheSameCandidate()
    {
        var lab = new Lab();
        lab.Open();
        lab.Edit(0, "180");
        Assert.Equal(Route.Apply, lab.Key(Keys.Enter));
        Assert.Null(lab.Panel.Apply((_, _, _, _) => throw new InvalidDataException()));
        Assert.True(lab.Panel.IsOpen);
        var corrected = lab.Apply();
        Assert.Equal(180, corrected.Player.Moves[1].Definition.ProjectileSpeed);
    }

    [Fact] public void ModalRoutesInputAndKeepsHeldCombatKeysBlockedUntilReleased()
    {
        var lab = new Lab();
        Assert.Equal(Route.Pass, lab.Frame());
        Assert.Equal(Route.Consumed, lab.Click(new(469, 12)));
        Assert.True(lab.Panel.IsOpen);
        lab.Key(Keys.Tab);
        lab.Key(Keys.Tab);
        var editingKeys = new[] { Keys.W, Keys.D1, Keys.Tab };
        Assert.Equal(Route.Consumed, lab.Frame(presses: editingKeys, down: editingKeys, text: "1w"));
        Assert.Equal(Route.Consumed, lab.Frame(presses: [Keys.Escape]));
        Assert.True(lab.Panel.IsOpen); // Escape cancels the speed field first.
        Assert.Equal(Route.Consumed, lab.Frame(presses: [Keys.F1], down: [Keys.W, Keys.D1, Keys.F1]));
        Assert.False(lab.Panel.IsOpen);
        Assert.Equal(Route.Pass, lab.Frame(down: [Keys.W, Keys.D1], text: "w1"));
        Assert.True(lab.Panel.Blocks(Keys.W));
        Assert.True(lab.Panel.Blocks('1'));
        lab.Panel.ReleaseKeys(new KeyboardState());
        Assert.False(lab.Panel.Blocks(Keys.W));
        Assert.False(lab.Panel.Blocks('1'));
    }

    [Fact] public void GearRequiresPressAndReleaseInsideAndCancelsClickAfterFocusLoss()
    {
        var lab = new Lab();
        var gear = new Vector2(469, 12);
        lab.Frame(new(300, 20), ButtonState.Pressed);
        lab.Frame(gear, ButtonState.Released);
        Assert.False(lab.Panel.IsOpen);
        lab.Frame(gear, ButtonState.Pressed);
        lab.Frame(gear, ButtonState.Pressed, active: false);
        lab.Frame(gear, ButtonState.Released);
        Assert.False(lab.Panel.IsOpen);
        lab.Click(gear);
        Assert.True(lab.Panel.IsOpen);
        lab.Click(gear);
        Assert.False(lab.Panel.IsOpen);
    }

    [Theory]
    [InlineData(1550, 900)]
    [InlineData(960, 540)]
    [InlineData(320, 200)]
    public void GearUsesVisibleLogicalAreaAndIgnoresWorldShake(int width, int height)
    {
        var lab = new Lab();
        var view = CombatViewport.Fit(width, height, 480, 270);
        var visible = view.VisibleArea(width, height, 480, 270);
        var icon = new Vector2(visible.Right - 13, visible.Top + 12);
        var screen = icon * view.Scale + new Vector2(view.X, view.Y);
        Assert.Equal(icon - new Vector2(3, -2), CombatViewport.ScreenToWorld(screen, width, height, 480, 270, new(3, -2)));
        var logical = view.ScreenToLogical(screen);
        lab.Panel.RouteInput(visible, logical, ButtonState.Pressed, new KeyboardState(), new HashSet<Keys>(), new Queue<char>(), true);
        lab.Panel.RouteInput(visible, logical, ButtonState.Released, new KeyboardState(), new HashSet<Keys>(), new Queue<char>(), true);
        Assert.True(lab.Panel.IsOpen);
    }

    [Fact] public void DeveloperInputIsOptInAndVisualReviewOptionsRemainAvailable()
    {
        Assert.False(GameOptions.Parse([]).DeveloperLab);
        Assert.True(GameOptions.Parse(["--developer-lab"]).DeveloperLab);
        Assert.True(GameOptions.Parse(["--movement-review"]).MovementReview);
        Assert.Throws<ArgumentException>(() => GameOptions.Parse(["--developer-lab", "--movement-review"]));
        Assert.Equal(BalanceTrial.None, GameOptions.Parse(["--developer-lab"]).BalanceTrial);
        Assert.Equal(BalanceTrial.AggressiveEffects | BalanceTrial.SaturatedRenewal,
            GameOptions.Parse(["--developer-lab", "--balance-trial", "combined"]).BalanceTrial);
        Assert.Throws<ArgumentException>(() => GameOptions.Parse(["--balance-trial", "combined"]));
    }

    [Fact] public void SectionsEditTheExistingRecordsAndRestoreOnlyTheSelectedMove()
    {
        var lab = new Lab();
        lab.Open();
        lab.EditField("tackle", section: 0, field: 0, "53");
        lab.EditField("tackle", section: 1, field: 2, "0,75");
        lab.EditField("tackle", section: 2, field: 1, "0.8"); // Dash execution is hidden, so this is recovery.
        lab.EditField("tackle", section: 3, field: 2, "110");
        lab.EditField("water-gun", section: 2, field: 1, "5.25");
        lab.EditField("growl", section: 0, field: 1, "120"); // Power is explicit; Status requires it to remain zero.
        lab.EditField("growl", section: 3, field: 1, "-2"); // Effects section replaces multiplier with a stage delta.
        var battle = lab.Apply();
        var tackle = battle.Player.Moves[0].Definition;
        var water = battle.Player.Moves[1].Definition;
        var growl = battle.Player.Moves[3].Definition;
        Assert.Equal(53, tackle.Power);
        Assert.Equal(.75f, tackle.Recovery);
        Assert.Equal(.8f, tackle.Movement!.Recovery);
        Assert.Equal(0, tackle.Movement.Execution);
        Assert.Equal(110, tackle.Impact!.FlashMs);
        Assert.Equal(5.25f, water.ProjectileRadius);
        Assert.Equal(120, growl.Range);
        Assert.Equal(-2, growl.StageDelta);
        Assert.Equal(0, growl.Power);
        Assert.Equal(lab.Original["growl"].Debuff, growl.Debuff);

        lab.Open();
        lab.Select("tackle");
        Assert.Equal(Route.Consumed, lab.Click(new(280, 163)));
        Assert.Equal(53, battle.Player.Moves[0].Definition.Power);
        var restored = lab.Apply();
        Assert.Equal(lab.Original["tackle"], restored.Player.Moves[0].Definition);
        Assert.Equal(growl, restored.Player.Moves[3].Definition);
    }

    [Theory]
    [InlineData("tackle", 0, 2, "2.5")]
    [InlineData("tackle", 1, 2, "-1")]
    [InlineData("water-gun", 2, 1, "0")]
    [InlineData("water-gun", 3, 0, "1.1")]
    [InlineData("tackle", 3, 1, "101")]
    [InlineData("growl", 3, 1, "1.4")]
    public void InvalidExpandedFieldPreventsApplication(string id, int section, int field, string text)
    {
        var lab = new Lab();
        lab.Open();
        lab.EditField(id, section, field, text);
        Assert.Equal(Route.Apply, lab.Key(Keys.Enter));
        Assert.Null(lab.Panel.Apply((_, _, _, _) => throw new InvalidOperationException("Invalid draft reached battle creation.")));
        Assert.True(lab.Panel.IsOpen);
    }

    [Fact] public void SaveAndExportUseTheCanonicalSchemaAndReloadOnlyIntoTheDraft()
    {
        var dir = Directory.CreateTempSubdirectory("battle-move-profile-");
        try
        {
            var files = new DeveloperLabFiles(dir.FullName);
            var lab = new Lab(files);
            lab.Open();
            lab.EditField("water-gun", 2, 0, "185,5");
            lab.EditField("tackle", 0, 2, "45");
            lab.Click(new(280, 177)); // Save without applying.
            lab.Click(new(280, 191));
            lab.Click(new(280, 191));
            Assert.Equal(150, lab.Original["water-gun"].ProjectileSpeed);
            var saved = files.Load();
            Assert.Equal(185.5f, saved["water-gun"].ProjectileSpeed);
            Assert.Equal(45, saved["tackle"].PP);
            var exports = Directory.GetFiles(Path.Combine(dir.FullName, "exports"), "*.json");
            Assert.Equal(2, exports.Length);
            foreach (string export in exports)
            {
                Assert.Equal(saved["water-gun"], MoveData.Load(export)["water-gun"]);
                Assert.DoesNotContain("hitstopSeconds", File.ReadAllText(export));
            }
            Assert.Empty(Directory.GetFiles(dir.FullName, "*.tmp"));

            var reopened = new Lab(files);
            var before = CreateBattle(reopened.Original);
            reopened.Open();
            reopened.Click(new(400, 177)); // Load is explicit and leaves the current battle intact.
            Assert.Equal(150, before.Player.Moves[1].Definition.ProjectileSpeed);
            var after = reopened.Apply();
            Assert.Equal(185.5f, after.Player.Moves[1].Definition.ProjectileSpeed);
            Assert.Equal(45, after.Player.Moves[0].PP);
            after.Reset();
            Assert.Equal(185.5f, after.Player.Moves[1].Definition.ProjectileSpeed);
        }
        finally { dir.Delete(recursive: true); }
    }

    [Fact] public void FailedSaveAndInvalidLoadsPreserveTheLastValidFileAndDraft()
    {
        var dir = Directory.CreateTempSubdirectory("battle-move-profile-");
        try
        {
            var files = new DeveloperLabFiles(dir.FullName);
            var lab = new Lab(files);
            files.Save(lab.Original.Values);
            byte[] saved = File.ReadAllBytes(files.ProfilePath);
            Assert.Throws<InvalidDataException>(() => files.Save(lab.Original.Values.Select(move =>
                move.Id == "water-gun" ? move with { ProjectileSpeed = 0 } : move)));
            Assert.Equal(saved, File.ReadAllBytes(files.ProfilePath));
            Assert.Empty(Directory.GetFiles(dir.FullName, "*.tmp"));

            lab.Open();
            lab.EditField("water-gun", 2, 0, "188");
            File.WriteAllText(files.ProfilePath, "[{broken");
            lab.Click(new(400, 177));
            File.Move(files.ProfilePath, Path.Combine(dir.FullName, "broken-preserved.json"));
            files.Save(lab.Original.Values.Select(move => move.Id == "water-gun" ? move with { Animation = "Other" } : move));
            lab.Click(new(400, 177));
            Assert.Throws<InvalidDataException>(() => files.Save(lab.Original.Values.Where(move => move.Id != "bubble")));
            // Simulate a foreign profile arriving externally; Save now protects the existing catalog.
            string subset = files.Export(lab.Original.Values.Where(move => move.Id != "bubble"));
            File.Copy(subset, files.ProfilePath, overwrite: true);
            lab.Click(new(400, 177));
            Assert.Equal(188, lab.Apply().Player.Moves[1].Definition.ProjectileSpeed);
        }
        finally { dir.Delete(recursive: true); }
    }

    [Fact]
    public void IndependentDamageAndPositiveAttributeChoicesApplyOnlyOnRestart()
    {
        var lab = new Lab(); lab.Open();
        lab.ChooseField("tackle", 0, 4, 1); // Physical -> Special, keeping the dash execution.
        lab.EditField("tackle", 4, 0, "7");
        lab.EditField("tackle", 4, 1, "+1");
        lab.ChooseField("tackle", 4, 2, 4); // None -> SpecialAttack.
        Assert.Equal(DamageCategory.Physical, lab.Original["tackle"].DamageCategory);
        var b = lab.Apply(); var move = b.Player.Moves[0].Definition;
        Assert.Equal(DamageCategory.Special, move.DamageCategory);
        Assert.Equal(MoveCategory.PhysicalDash, move.Category);
        Assert.Equal(AttributeKind.SpecialAttack, move.Debuff);
        Assert.Equal(1, move.StageDelta); Assert.Equal(7, move.DebuffDuration);
        Assert.Empty(b.Player.Effects); Assert.Empty(b.Enemy.Effects);
    }

    [Fact]
    public void AccuracyDraftAndEffectChanceSurviveProfileExportApplyAndRestore()
    {
        var directory = Directory.CreateTempSubdirectory("accuracy-profile-");
        try
        {
            var files = new DeveloperLabFiles(directory.FullName);
            var lab = new Lab(files);
            lab.Open();
            lab.EditField("bubble", 5, 3, "45,5");
            lab.EditField("bubble", 6, 0, "12,5");
            lab.EditField("mud-slap", 6, 1, "24");
            lab.Click(new(280, 177)); // Save as draft.
            lab.Click(new(280, 190)); // Export.
            var saved = files.LoadMoveProfile();
            Assert.Equal(new ProjectileAccuracySettings(12.5f, 24), saved.Accuracy);
            Assert.Equal(45.5f, saved.Moves["bubble"].DebuffChance);
            var exported = MoveData.LoadProfile(Assert.Single(Directory.GetFiles(Path.Combine(directory.FullName, "exports"))));
            Assert.Equal(saved.Accuracy, exported.Accuracy);
            Assert.Equal(saved.Moves["bubble"], exported.Moves["bubble"]);
            Assert.Equal(30, lab.Original["bubble"].DebuffChance);

            var reopened = new Lab(files);
            reopened.Open();
            reopened.Click(new(395, 177)); // Load.
            var battle = Assert.IsType<Battle>(reopened.Panel.Apply((moves, _, accuracy, _) =>
                new(new(new(0, 0, 600, 300)), moves, BattleSpecies.Player(), BattleSpecies.Enemy(), new(200, 150), new(250, 150),
                    accuracy: accuracy)));
            Assert.Equal(saved.Accuracy, battle.Accuracy);
            Assert.Equal(45.5f, battle.Enemy.Moves[2].Definition.DebuffChance);

            reopened.Open();
            reopened.Click(new(395, 162)); // Restore all.
            var reset = Assert.IsType<Battle>(reopened.Panel.Apply((moves, _, accuracy, _) =>
                new(new(new(0, 0, 600, 300)), moves, BattleSpecies.Player(), BattleSpecies.Enemy(), new(200, 150), new(250, 150),
                    accuracy: accuracy)));
            Assert.Equal(ProjectileAccuracySettings.Default, reset.Accuracy);
            Assert.Equal(30, reset.Enemy.Moves[2].Definition.DebuffChance);
        }
        finally { directory.Delete(recursive: true); }
    }

    [Fact]
    public void ExistingStageProfilesKeepTheirEffectsAndUseDefaultAngles()
    {
        var directory = Directory.CreateTempSubdirectory("accuracy-legacy-");
        try
        {
            var files = new DeveloperLabFiles(directory.FullName);
            var json = JsonNode.Parse(File.ReadAllText(MovePath))!.AsArray();
            foreach (var move in json) move!.AsObject().Remove("debuffChance");
            json[2]!["debuff"] = "Speed";
            json[2]!["debuffDuration"] = 3;
            json[4]!.AsObject().Remove("debuff");
            json[4]!.AsObject().Remove("debuffDuration");
            json[4]!.AsObject().Remove("stageDelta");
            File.WriteAllText(files.ProfilePath, json.ToJsonString());
            var profile = files.LoadMoveProfile();
            Assert.Equal(ProjectileAccuracySettings.Default, profile.Accuracy);
            Assert.Equal(100, profile.Moves["mud-slap"].DebuffChance);
            Assert.Equal(AttributeKind.Speed, profile.Moves["mud-slap"].Debuff);
            Assert.Null(profile.Moves["bubble"].Debuff);

            var lab = new Lab(files);
            lab.Open();
            lab.Click(new(395, 177));
            var applied = lab.Apply();
            Assert.Equal(AttributeKind.Speed, applied.Player.Moves[2].Definition.Debuff);
            Assert.Null(applied.Enemy.Moves[2].Definition.Debuff);
        }
        finally { directory.Delete(recursive: true); }
    }

    [Fact]
    public void InvalidGlobalAnglesFailBeforeCreatingBattle()
    {
        var lab = new Lab();
        lab.Open();
        lab.EditField("bubble", 6, 0, "25");
        Assert.Null(lab.Panel.Apply((_, _, _, _) => throw new InvalidOperationException("Invalid angles reached the battle factory.")));
    }

    [Theory]
    [InlineData("pound")] [InlineData("leafage")] [InlineData("quick-attack")] [InlineData("leer")]
    [InlineData("scratch")] [InlineData("ember")] [InlineData("peck")]
    public void NewMovesAreEditableThroughTheExistingCatalogWithoutRegistrationCode(string id)
    {
        var lab = new Lab(); lab.Open();
        lab.EditField(id, 0, 2, "17"); // PP, including the zero-power Status move.
        int? applied = null;
        Assert.NotNull(lab.Panel.Apply((moves, _, _, _) =>
        {
            applied = moves[id].PP;
            Assert.Equal(lab.Original[id].Presentation, moves[id].Presentation);
            return ImpactTests.Create(moves: moves);
        }));
        Assert.Equal(17, applied);
        Assert.NotEqual(17, lab.Original[id].PP);
    }

    private sealed class Lab
    {
        private static readonly Rectangle visible = new(0, 0, 480, 270);
        private int selection;
        public Dictionary<string, MoveDefinition> Original { get; } = MoveData.Load(MovePath);
        public DeveloperLabPanel Panel { get; }
        public Lab(DeveloperLabFiles? files = null) => Panel = new(Original, files);

        public Route Frame(Vector2 point = default, ButtonState button = ButtonState.Released,
            Keys[]? presses = null, Keys[]? down = null, string text = "", bool active = true) =>
            Panel.RouteInput(visible, point, button, new KeyboardState(down ?? []),
                (presses ?? []).ToHashSet(), new Queue<char>(text), active);

        public Route Key(Keys key) => Frame(presses: [key]);
        public void Open() => Assert.Equal(Route.Consumed, Key(Keys.F1));
        public Route Click(Vector2 point)
        {
            Frame(point, ButtonState.Pressed);
            return Frame(point);
        }
        public void Select(string id)
        {
            var ids = Original.Keys.ToArray();
            do
            {
                Click(new(456, 46));
                selection = (selection + 1) % ids.Length;
            }
            while (ids[selection] != id);
        }
        public void Edit(int index, string value) =>
            EditField(new[] { "water-gun", "mud-slap", "bubble" }[index], 2, 0, value);

        public void EditField(string id, int section, int field, string value)
        {
            Select(id);
            for (int i = 0; i < section; i++) Click(new(456, 77));
            for (int i = 0; i < field; i++) Click(new(456, 91));
            Click(new(350, 115));
            if (value.Length == 0) Key(Keys.Back);
            else Frame(text: value);
            Key(Keys.Enter);
        }
        public void ChooseField(string id, int section, int field, int rightSteps)
        {
            Select(id);
            for (int i = 0; i < section; i++) Click(new(456, 77));
            for (int i = 0; i < field; i++) Click(new(456, 91));
            Click(new(350, 115));
            for (int i = 0; i < rightSteps; i++) Key(Keys.Right);
            Key(Keys.Enter);
        }
        public Battle Apply()
        {
            Assert.Equal(Route.Apply, Click(new(350, 150)));
            return Assert.IsType<Battle>(Panel.Apply((moves, _, _, _) => CreateBattle(moves)));
        }
    }
}
