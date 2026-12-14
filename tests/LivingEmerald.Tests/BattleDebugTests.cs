using System.Numerics;
using LivingEmerald.Core;
using LivingEmerald.Game;
using LivingEmerald.Game.VisualEffects;
using Microsoft.Xna.Framework.Input;
using Xunit;
using Rectangle = Microsoft.Xna.Framework.Rectangle;
using Route = LivingEmerald.Game.DeveloperLabPanel.InputResult;

namespace LivingEmerald.Tests;

public sealed class BattleDebugTests
{
    private static Dictionary<string, MoveDefinition> Moves() => MoveData.Load(Path.Combine(BattleSpecies.Assets, "moves.json"));

    [Fact]
    public void LayersToggleIndependentlyAndSurviveClosingUntilCleared()
    {
        var lab = new DeveloperLabPanel(Moves(), species: BattleSpecies.Catalog);
        var view = CombatViewport.Fit(1020, 600, 480, 270);
        var visible = view.VisibleArea(1020, 600, 480, 270);
        Route Frame(int x, int y, bool down = false, params Keys[] keys) =>
            lab.RouteInput(visible, view.ScreenToLogical(new(x * view.Scale + view.X, y * view.Scale + view.Y)),
                down ? ButtonState.Pressed : ButtonState.Released, new KeyboardState(), keys.ToHashSet(), new(), true);

        Route Click(int x, int y)
        {
            Frame(x, y, true);
            return Frame(x, y);
        }

        Assert.Equal(DebugLayer.None, lab.Layers);
        Assert.Equal(Route.Pass, Click(320, 29));
        Assert.Equal(Route.Consumed, Frame(0, 0, false, Keys.F1));
        Click(320, 29);
        DebugLayer enabled = DebugLayer.None;
        for (int i = 0; i < BattleDebugView.Options.Length; i++)
        {
            Assert.Equal(Route.Consumed, Click(250, 42 + i * 10));
            enabled |= BattleDebugView.Options[i].Layer;
            Assert.Equal(enabled, lab.Layers);
        }
        Click(250, 42);
        enabled &= ~DebugLayer.Fighters;
        Assert.Equal(enabled, lab.Layers);
        Frame(0, 0, false, Keys.Enter);
        enabled |= DebugLayer.Fighters;
        Assert.Equal(enabled, lab.Layers);

        Click(456, 174);
        Assert.Equal(1, lab.DebugSlot);
        Click(225, 174);
        Assert.Equal(0, lab.DebugSlot);
        Assert.Equal(Route.Consumed, Frame(0, 0, false, Keys.Tab, Keys.D1, Keys.W));
        Assert.Equal(Route.Consumed, Frame(0, 0, false, Keys.Escape));
        Assert.False(lab.IsOpen);
        Assert.Equal(Route.Pass, Frame(0, 0));
        Assert.Equal(enabled, lab.Layers);

        Frame(0, 0, false, Keys.F1);
        Click(275, 190);
        Assert.Equal(DebugLayer.None, lab.Layers);
    }

    [Fact]
    public void ProjectionUsesRemainingRangeAndStopsAtTheSameGeometryAsTheLiveShot()
    {
        var moves = Moves();
        var world = new WorldGeometry(new(0, 0, 480, 270), [new(152, 120, 18, 20)]);
        var battle = new Battle(world, moves, BattleSpecies.Player(), BattleSpecies.Enemy(), new(100, 130), new(205, 130));
        var move = moves["water-gun"];
        var shot = new Projectile(battle.Player, move, new(120, 130), Vector2.UnitX);
        var endAtRock = battle.ProjectProjectilePath(shot);
        Assert.True(world.Blocked(endAtRock, move.ProjectileRadius));
        Assert.True(endAtRock.X < world.Obstacles[0].X);

        battle.Projectiles.Add(shot);
        for (int i = 0; i < 20 && !shot.Expired; i++) battle.Update(1f / 60);
        var impact = Assert.Single(battle.Events, e => e.Kind == "miss");
        Assert.Equal("obstacle", impact.Outcome);
        Assert.InRange(Math.Abs(impact.Position.X - endAtRock.X), 0, 1.5f);

        var shortShot = new Projectile(battle.Player, move, new(120, 130), Vector2.UnitX)
        {
            Distance = move.Range - 10
        };
        Assert.Equal(new Vector2(130, 130), battle.ProjectProjectilePath(shortShot));
        Assert.Equal(new Vector2(120, 130), shortShot.Position);
        Assert.False(shortShot.Expired);

        var clear = new Battle(new(new(0, 0, 480, 270)), moves, BattleSpecies.Player(), BattleSpecies.Player(), new(100, 130), new(160, 130));
        var mirrorShot = new Projectile(clear.Player, move, new(120, 130), Vector2.UnitX);
        var endAtFighter = clear.ProjectProjectilePath(mirrorShot);
        Assert.True(WorldGeometry.SegmentHitsCircle(mirrorShot.Position, endAtFighter, clear.Enemy.Position,
            clear.Enemy.Radius + move.ProjectileRadius));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ProjectionAndAiReadoutsDoNotChangeBattleResults(bool mirror)
    {
        var moves = Moves();
        var world = new WorldGeometry(new(24, 82, 432, 118), [new(78, 100, 18, 13)]);
        Battle Create() => new(world, moves, BattleSpecies.Player(), mirror ? BattleSpecies.Player() : BattleSpecies.Enemy(),
            new(165, 140), new(290, 140));
        var control = Create();
        var observed = Create();
        int projected = 0;
        int decisions = 0;
        for (int i = 0; i < 600; i++)
        {
            observed.CaptureAiDecisions = (i / 90) % 2 == 0;
            if (i % 100 == 0)
            {
                control.SetManualAim(control.Enemy.Position - control.Player.Position);
                observed.SetManualAim(observed.Enemy.Position - observed.Player.Position);
                Assert.Equal(control.Order(1), observed.Order(1));
            }
            control.Update(1f / 60);
            observed.Update(1f / 60);
            Assert.Null(control.Enemy.LastAiDecision);
            Assert.Null(control.Enemy.LastAiPosition);
            if (observed.Enemy.LastAiDecision != null) decisions++;
            if (!observed.CaptureAiDecisions)
            {
                Assert.Null(observed.Enemy.LastAiDecision);
                Assert.Null(observed.Enemy.LastAiPosition);
            }
            // Alternate rendering with the layers enabled and disabled during ongoing combat.
            if ((i / 10) % 2 == 0)
                foreach (var shot in observed.Projectiles)
                {
                    observed.ProjectProjectilePath(shot);
                    projected++;
                }
            Assert.Equal(Actor(control.Player), Actor(observed.Player));
            Assert.Equal(Actor(control.Enemy), Actor(observed.Enemy));
            Assert.Equal(control.Projectiles.Select(Shot), observed.Projectiles.Select(Shot));
            Assert.Equal(control.Events.Select(Event), observed.Events.Select(Event));
            Assert.Equal(control.HitstopRemaining, observed.HitstopRemaining);
            Assert.Equal(control.Hits, observed.Hits);
            Assert.Equal(control.Misses, observed.Misses);
            control.Events.Clear();
            observed.Events.Clear();
        }
        Assert.True(projected > 0);
        Assert.True(decisions > 0);
        Assert.True(control.Hits > 0);
    }

    private static object Actor(Fighter fighter) =>
        (fighter.CombatantId, fighter.HP, fighter.Position, fighter.Velocity, fighter.Aim, fighter.State, fighter.PhaseTime,
            fighter.Active?.Definition.Id, fighter.PendingSlot, fighter.Moves[1].PP, fighter.Moves[1].Cooldown, fighter.EscapeTime,
            fighter.DodgeRemaining, fighter.DodgeCooldown, fighter.DodgeDirection);

    private static object Shot(Projectile shot) => (shot.Owner.CombatantId, shot.Move.Id, shot.Position, shot.Distance, shot.Direction);

    private static object Event(CombatEvent e) =>
        (e.Kind, e.SourceCombatantId, e.TargetCombatantId, e.Position, e.MoveId, e.Outcome, e.HpLost);
}
