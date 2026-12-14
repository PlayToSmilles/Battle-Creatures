using System.Collections.Immutable;
using System.Numerics;
using System.Text.Json;
using LivingEmerald.Core;
using LivingEmerald.Game;
using Microsoft.Xna.Framework.Input;
using Xunit;
using Rectangle = Microsoft.Xna.Framework.Rectangle;
using Route = LivingEmerald.Game.DeveloperLabPanel.InputResult;

namespace LivingEmerald.Tests;

public sealed class BattleSimulationTests
{
    private static Dictionary<string, MoveDefinition> Moves() => MoveData.Load(Path.Combine(BattleSpecies.Assets, "moves.json"));
    private static SimulationArena Arena() => new(new(0, 0, 480, 270), [new(40, 180, 10, 12)], 160, 130, 210, 130);
    private static BattleSimulation Create(int battles, int seed = 258, int limit = 30, bool mirror = false) =>
        new(new(battles, seed, limit), Arena(), Moves(), BattleSpecies.Player(), mirror ? BattleSpecies.Player() : BattleSpecies.Enemy());

    [Fact]
    public void RepeatedRunsHaveIdenticalResultsAndSeedsSwapSidesInPairs()
    {
        var runner = Create(5, int.MaxValue);
        var first = runner.Run();
        var second = runner.Run();
        Assert.Equal(JsonSerializer.Serialize(first), JsonSerializer.Serialize(second));
        Assert.Equal(new[] { int.MaxValue, int.MaxValue, int.MinValue, int.MinValue, int.MinValue + 1 },
            first.Battles.Select(b => b.Seed));
        Assert.Equal(new[] { true, false, true, false, true }, first.Battles.Select(b => b.FirstOnLeft));
        Assert.All(first.Combatants, stats =>
        {
            Assert.NotEmpty(stats.Moves);
            Assert.Equal(5, stats.Wins + stats.Losses + stats.Draws);
            Assert.Equal(stats.Wins / 5d, stats.WinRate);
        });
    }

    [Fact]
    public void ReadOnlyObservationsFollowEntrantsWithoutChangingVersionSevenResults()
    {
        var runner = Create(2);
        var lastTick = new int[2];
        var countedMoves = new int[2];
        bool observedDecision = false;
        var result = runner.Run(observe: sample =>
        {
            bool swapped = sample.BattleIndex == 1;
            Assert.Equal(swapped ? "enemy" : "player", sample.First.CombatantId);
            Assert.Equal(swapped ? "player" : "enemy", sample.Second.CombatantId);
            Assert.Equal(++lastTick[sample.BattleIndex], sample.Tick);
            observedDecision |= sample.First.Decision != null || sample.Second.Decision != null;
            foreach (var e in sample.Events)
            {
                if (e.Kind != "prepare") continue;
                countedMoves[e.SourceCombatantId == sample.First.CombatantId ? 0 : 1]++;
            }
        });

        Assert.True(observedDecision);
        Assert.Equal(result.Battles.Select(battle => battle.Ticks), lastTick);
        Assert.Equal(result.Combatants.Select(entrant => entrant.Moves.Sum(move => move.Uses)), countedMoves);
        Assert.Equal(JsonSerializer.Serialize(runner.Run()), JsonSerializer.Serialize(result));
    }

    [Fact]
    public void ReportsOnlyHpActuallyLostAndRestoresEachBattlesInitialHpAndPp()
    {
        var moves = Moves();
        moves["tackle"] = moves["tackle"] with { Power = 10_000, PP = 1 };
        var first = BattleSpecies.Player();
        var second = BattleSpecies.Enemy();
        first.Species = TestSpecies(first.Species, "tackle", 4, .1f);
        second.Species = TestSpecies(second.Species, "tackle", 4, .1f);
        Assert.True(Damage.Calculate(new("first", first.Species, Vector2.Zero, Vector2.UnitX, moves, first.Animations),
            new("second", second.Species, Vector2.Zero, -Vector2.UnitX, moves, second.Animations), moves["tackle"]) > 4);
        var result = new BattleSimulation(new(4, 258, 20), Arena(), moves, first, second).Run();
        Assert.All(result.Battles, battle =>
        {
            Assert.NotEqual(SimulationWinner.Draw, battle.Winner);
            Assert.Equal(4, battle.FirstHP + battle.SecondHP);
        });
        Assert.Equal(4, result.Combatants.Sum(s => s.Wins));
        Assert.Equal(4, result.Combatants.Sum(s => s.Losses));
        Assert.Equal(16, result.Combatants.Sum(s => s.DamageDealt));
        Assert.Equal(16, result.Combatants.Sum(s => s.DamageTaken));
        var outcomes = result.Combatants.SelectMany(s => s.Moves).ToArray();
        Assert.Equal(16, outcomes.Sum(m => m.Damage));
        Assert.Equal(4, outcomes.Sum(m => m.Hits));
        Assert.All(outcomes, move => Assert.True(move.Uses >= move.Hits + move.Misses));
    }

    [Fact]
    public void TimeLimitAndNonDamagingEffectsHaveSeparateDenominators()
    {
        var moves = Moves();
        var first = BattleSpecies.Player();
        first.Species = TestSpecies(first.Species, "growl", 160, .1f);
        var second = BattleSpecies.Enemy();
        second.Species = TestSpecies(second.Species, "tackle", 160, .1f);
        moves["tackle"] = moves["tackle"] with { Power = 20 };
        var result = new BattleSimulation(new(2, 100, 8), Arena(), moves, first, second).Run();
        Assert.Equal(2, result.TimeLimits);
        Assert.Equal(2, result.Draws);
        Assert.Equal(8, result.AverageSeconds);
        Assert.All(result.Battles, battle =>
        {
            Assert.Equal(8 * Battle.UpdatesPerSecond, battle.Ticks);
            Assert.Equal(SimulationWinner.Draw, battle.Winner);
            Assert.Equal(160, battle.SecondHP);
        });
        var effect = Assert.Single(result.Combatants[0].Moves);
        Assert.Equal("growl", effect.MoveId);
        Assert.True(effect.Hits > 0);
        Assert.False(effect.Offensive);
        Assert.Null(effect.HitRate);
        Assert.Equal(0, result.Combatants[0].DamageDealt);
        Assert.NotNull(Assert.Single(result.Combatants[1].Moves).HitRate);
        Assert.Equal(2, result.Species.Single(s => s.Id == second.Species.Id).Draws);
    }

    [Fact]
    public void SnapshotProtectsTheRunAndTheVisibleBattleFromEachOther()
    {
        var moves = Moves();
        var first = BattleSpecies.Player();
        var second = BattleSpecies.Enemy();
        var arena = Arena();
        var visible = new Battle(new(arena.Bounds, arena.Obstacles), moves, first, second, arena.Left, arena.Right);
        visible.Player.TakeDamage(7);
        visible.Order(1);
        visible.Update(Battle.FixedStepSeconds);
        float time = visible.Time;
        int hp = visible.Player.HP;
        var position = visible.Player.Position;
        int pp = visible.Player.Moves[1].PP;
        var events = visible.Events.ToArray();
        var runner = new BattleSimulation(new(2, 258, 30), arena, moves, first, second);
        var expected = JsonSerializer.Serialize(runner.Run());
        moves["water-gun"] = moves["water-gun"] with { ProjectileSpeed = 500 };
        first.Animations["Shoot"].Ticks[0]++;
        arena.Obstacles[0] = new Box(300, 200, 12, 12);
        var result = runner.Run();
        Assert.Equal(expected, JsonSerializer.Serialize(result));
        Assert.Equal(time, visible.Time);
        Assert.Equal(hp, visible.Player.HP);
        Assert.Equal(position, visible.Player.Position);
        Assert.Equal(pp, visible.Player.Moves[1].PP);
        Assert.Equal(events, visible.Events);
    }

    [Fact]
    public void CancellationKeepsOnlyCompletedBattlesAndTheirStatistics()
    {
        using var cancellation = new CancellationTokenSource();
        var runner = Create(8);
        var cancelled = runner.Run(cancellation.Token, n => { if (n == 2) cancellation.Cancel(); });
        Assert.True(cancelled.Cancelled);
        Assert.Equal(Create(2).Run().Battles, cancelled.Battles);
        Assert.All(cancelled.Combatants, s => Assert.Equal(2, s.Battles));
        var empty = runner.Run(cancellation.Token);
        Assert.True(empty.Cancelled);
        Assert.Empty(empty.Battles);
        Assert.Null(empty.AverageSeconds);
        Assert.All(empty.Combatants, s => Assert.Null(s.WinRate));
    }

    [Fact]
    public async Task PanelUsesAppliedCatalogsAndPublishesReproducibleJson()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"living-emerald-simulation-{Guid.NewGuid():N}");
        try
        {
            var files = new DeveloperLabFiles(folder);
            var moves = Moves();
            var species = BattleSpecies.Catalog;
            var lab = new DeveloperLabPanel(moves, files, species);
            var experimental = Moves();
            experimental["water-gun"] = experimental["water-gun"] with { ProjectileSpeed = 211 };
            experimental["bubble"] = experimental["bubble"] with { DebuffChance = 42 };
            var edited = species with { Species = species.Species.Select(s => s.Id == species.PlayerId ? s with { MaxHP = 171 } : s)
                .ToImmutableArray() };
            var customAccuracy = new ProjectileAccuracySettings(12, 26);
            files.Save(experimental.Values, customAccuracy);
            files.SaveSpecies(edited, experimental);

            Route Frame(int x = 0, int y = 0, bool down = false, Keys[]? presses = null) =>
                lab.RouteInput(new Rectangle(0, 0, 480, 270), new Vector2(x, y), down ? ButtonState.Pressed : ButtonState.Released,
                    new KeyboardState(), (presses ?? []).ToHashSet(), new Queue<char>(), true);
            Route Click(int x, int y)
            {
                Frame(x, y, true);
                return Frame(x, y);
            }

            Frame(presses: [Keys.F1]);
            Click(400, 177); // Load move draft.
            Click(446, 31);
            Click(400, 177); // Load species draft.
            Click(285, 30); // Simulation.
            Assert.Equal(Route.RunSimulation, Click(350, 164));
            // Loading profiles leaves the active catalog unchanged until Apply.
            lab.StartSimulation((_, active, a, _, accuracy) =>
            {
                Assert.Equal(150, active["water-gun"].ProjectileSpeed);
                Assert.Equal(100, a.MaxHP);
                Assert.Equal(ProjectileAccuracySettings.Default, accuracy);
                throw new InvalidDataException("test");
            });

            Click(446, 31);
            Assert.Equal(Route.Apply, Click(350, 150));
            var visible = lab.Apply((active, catalog, _, _) => new(new(Arena().Bounds), active,
                (catalog!.Species[0], BattleSpecies.Player().Animations), (catalog.Species[1], BattleSpecies.Enemy().Animations),
                Arena().Left, Arena().Right))!;
            Assert.Equal(171, visible.Player.HP);
            Frame(presses: [Keys.F1]);
            Click(285, 30);
            Click(225, 77); // Wrap to profile of the second combatant.
            Click(431, 115); // Strategic.
            Click(225, 77); // Profile of the first combatant.
            Click(455, 115); // Aggressive.
            Assert.Equal(Route.RunSimulation, Click(350, 164));
            lab.StartSimulation((settings, active, a, b, accuracy) => new(settings with { Battles = 2, InitialSeed = 37, LimitSeconds = 2 },
                Arena(), active, (a, BattleSpecies.Player().Animations), (b, BattleSpecies.Enemy().Animations), accuracy));
            string exports = Path.Combine(folder, "exports");
            for (int i = 0; i < 200 && !Directory.Exists(exports); i++)
            {
                lab.PollSimulation();
                Click(260, 191);
                await Task.Delay(10);
            }

            using var data = JsonDocument.Parse(File.ReadAllText(Assert.Single(Directory.GetFiles(exports))));
            var report = data.RootElement;
            Assert.Equal(7, report.GetProperty("formatVersion").GetInt32());
            Assert.Equal("Aggressive", report.GetProperty("settings").GetProperty("firstProfile").GetString());
            Assert.Equal("Strategic", report.GetProperty("settings").GetProperty("secondProfile").GetString());
            Assert.Equal(171, report.GetProperty("first").GetProperty("species").GetProperty("maxHP").GetInt32());
            Assert.Equal(211, report.GetProperty("moves").EnumerateArray()
                .Single(m => m.GetProperty("id").GetString() == "water-gun").GetProperty("projectileSpeed").GetInt32());
            Assert.Equal(37, report.GetProperty("battles")[0].GetProperty("seed").GetInt32());
            Assert.Equal(customAccuracy.MinusTwoDegrees, report.GetProperty("accuracy").GetProperty("minusTwoDegrees").GetSingle());
            Assert.Equal(42, report.GetProperty("moves").EnumerateArray()
                .Single(m => m.GetProperty("id").GetString() == "bubble").GetProperty("debuffChance").GetSingle());
            Assert.Equal(171, visible.Player.HP);
            Assert.Equal(0, visible.Time);
        }
        finally
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        }
    }

    private static SpeciesDefinition TestSpecies(SpeciesDefinition species, string move, int hp, float speed) =>
        species with { MoveIds = [move, move, move, move], MaxHP = hp, Speed = speed };
}
