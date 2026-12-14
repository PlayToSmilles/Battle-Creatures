using System.Numerics;
using LivingEmerald.Core;
using LivingEmerald.Game;
using Microsoft.Xna.Framework.Input;
using Xunit;
using Rectangle = Microsoft.Xna.Framework.Rectangle;

namespace LivingEmerald.Tests;

public sealed class ManualDodgeTests
{
    private const float Dt = Battle.FixedStepSeconds;
    private static Battle Create(WorldGeometry? world = null, Vector2? player = null, Vector2? enemy = null) =>
        ImpactTests.Create(player: player, enemy: enemy ?? new(450, 150), world: world);

    private static void FinishDodge(Battle battle, float dt = Dt)
    {
        for (int i = 0; i < 100 && battle.Player.IsManualDodging; i++) battle.Update(dt);
        Assert.False(battle.Player.IsManualDodging);
    }

    [Theory]
    [InlineData(1, 0)] [InlineData(-1, 0)] [InlineData(0, 1)] [InlineData(0, -1)]
    [InlineData(1, 1)] [InlineData(1, -1)] [InlineData(-1, 1)] [InlineData(-1, -1)]
    public void EightDirectionsAreNormalizedLockedAndNeverUseMouse(float x, float y)
    {
        var b = Create();
        var start = b.Player.Position;
        var direction = Vector2.Normalize(new(x, y));
        b.SetManualMovement(new(x * 4, y * 4));
        b.SetManualAim(-direction);
        Assert.True(b.TryManualDodge());
        Assert.Equal(BrainState.Dodging, b.Player.State);
        b.SetManualMovement(-direction); b.SetManualAim(-direction);
        FinishDodge(b);
        Assert.InRange(Vector2.Distance(start + direction * 22, b.Player.Position), 0, .001f);
        Assert.Equal(direction, b.Player.Facing);
        Assert.Equal(direction, b.Player.ManualDodgeDirection);
        Assert.Equal(b.Enemy.MaxHP, b.Enemy.HP);
        Assert.Equal(new[] { 35, 25, 10, 40 }, b.Player.Moves.Select(m => m.PP));
        Assert.DoesNotContain(b.Events, e => e.Kind is "prepare" or "hit");
    }

    [Fact]
    public void NoMovementUsesCurrentFacingRatherThanPreviousMovementOrAim()
    {
        var b = Create();
        b.SetManualMovement(-Vector2.UnitY); b.Update(Dt);
        b.SetManualMovement(Vector2.Zero); b.SetManualAim(Vector2.UnitX);
        var start = b.Player.Position;
        Assert.True(b.TryManualDodge()); FinishDodge(b);
        Assert.Equal(-Vector2.UnitY, b.Player.ManualDodgeDirection);
        Assert.InRange(Vector2.Distance(start - Vector2.UnitY * 22, b.Player.Position), 0, .001f);
    }

    [Theory]
    [InlineData(30)] [InlineData(60)] [InlineData(120)]
    public void DurationClipsFinalStepAndCooldownStartsOnActivation(int hz)
    {
        var b = Create(); var start = b.Player.Position;
        // Deliberately face right without keeping voluntary movement held after the dodge.
        Assert.True(b.TryManualDodge());
        Assert.Equal(.8f, b.Player.ManualDodgeCooldown);
        float dt = 1f / hz;
        int ticks = (int)MathF.Ceiling(.16f / dt);
        for (int i = 0; i < ticks - 1; i++) { b.Update(dt); Assert.True(b.Player.IsManualDodging); }
        b.Update(dt);
        Assert.False(b.Player.IsManualDodging);
        Assert.InRange(Vector2.Distance(start, b.Player.Position), 21.999f, 22.001f);
        var end = b.Player.Position;
        Assert.False(b.TryManualDodge());
        for (int i = ticks; i < (int)MathF.Round(.8f / dt) - 1; i++) b.Update(dt);
        Assert.False(b.CanManualDodge);
        b.Update(dt);
        Assert.True(b.CanManualDodge);
        Assert.Equal(0, b.Player.ManualDodgeCooldown);
        Assert.Equal(end, b.Player.Position);
        Assert.True(b.TryManualDodge());
    }

    [Fact]
    public void DodgeReplacesVoluntarySpeedEvenWithSpeciesSpeedOrDebuff()
    {
        var b = Create(); var start = b.Player.Position;
        b.Player.ApplyEffect(AttributeKind.Speed, -1, 10);
        b.SetManualMovement(Vector2.UnitX); Assert.True(b.TryManualDodge());
        FinishDodge(b);
        Assert.InRange(Vector2.Distance(start, b.Player.Position), 21.999f, 22.001f);
        var end = b.Player.Position;
        b.Update(Dt);
        Assert.InRange(b.Player.Position.X - end.X, b.Player.MoveSpeed * Dt - .001f, b.Player.MoveSpeed * Dt + .001f);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void ObstaclesAndArenaBoundsLimitDistanceWithoutExtendingDuration(bool wall)
    {
        var world = wall ? new WorldGeometry(new(0, 0, 600, 300), [new(216, 0, 10, 300)])
            : new WorldGeometry(new(0, 0, 216, 300));
        var b = Create(world, enemy: new(50, 50)); var start = b.Player.Position;
        b.SetManualMovement(Vector2.UnitX); Assert.True(b.TryManualDodge());
        for (int i = 0; i < 10; i++) { b.Update(Dt); Assert.False(world.Blocked(b.Player.Position, b.Player.Radius)); }
        Assert.False(b.Player.IsManualDodging);
        Assert.InRange(b.Player.Position.X - start.X, 0, 8.001f);
        var end = b.Player.Position;
        b.SetManualMovement(Vector2.Zero);
        for (int i = 0; i < 30; i++) b.Update(Dt);
        Assert.Equal(end, b.Player.Position);
    }

    [Fact]
    public void CombatantCollisionDoesNotBecomeATackleOrDealContactDamage()
    {
        var b = Create(enemy: new(222, 150));
        Assert.True(b.TryManualDodge()); FinishDodge(b);
        Assert.True(Vector2.Distance(b.Player.Position, b.Enemy.Position) >= b.Player.Radius + b.Enemy.Radius - .001f);
        Assert.Equal(b.Enemy.MaxHP, b.Enemy.HP); Assert.Equal(0, b.Hits);
    }

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)]
    public void CannotDodgeDuringAnyAttackPhaseAndAttackParametersArePreserved(int slot)
    {
        var b = Create(); b.Order(slot); Assert.False(b.TryManualDodge());
        var phases = new HashSet<BrainState>();
        for (int i = 0; i < 240; i++)
        {
            b.Update(Dt);
            if (b.Player.Active == null) break;
            phases.Add(b.Player.State);
            Assert.False(b.TryManualDodge());
            Assert.Equal(0, b.Player.ManualDodgeCooldown);
        }
        Assert.Contains(BrainState.Preparing, phases);
        Assert.Contains(BrainState.Executing, phases);
        Assert.Contains(BrainState.Recovering, phases);
        Assert.Equal(b.Player.Moves[slot].Definition.PP - 1, b.Player.Moves[slot].PP);
        Assert.True(b.CanManualDodge);
    }

    [Fact]
    public void OrdersDuringDodgeAreRejectedRatherThanQueued()
    {
        var b = Create(); Assert.True(b.TryManualDodge());
        for (int i = 0; i < 9; i++)
        {
            Assert.False(b.Order(i % 4)); b.Update(Dt);
            Assert.Null(b.Player.PendingSlot); Assert.Null(b.Player.Active);
        }
        FinishDodge(b); Assert.True(b.Order(1)); b.Update(Dt);
        Assert.Equal(24, b.Player.Moves[1].PP);
    }

    [Theory]
    [InlineData(0)] [InlineData(6)]
    public void RealProjectileDealsNormalDamageAndOnlyKnockbackInterrupts(float knockback)
    {
        var b = Create();
        var move = b.Enemy.Moves[1].Definition with { Impact = new(knockback, 33, 80, 0) };
        Assert.True(b.TryManualDodge());
        // Spawn in front of the post-dodge-step position, on its ordinary collision path.
        b.Projectiles.Add(new(b.Enemy, move, b.Player.Position + new Vector2(14, 0), -Vector2.UnitX));
        b.Update(Dt);
        Assert.Equal(b.Player.MaxHP - 5, b.Player.HP);
        Assert.Equal(knockback == 0, b.Player.IsManualDodging);
        Assert.Equal(knockback > 0, b.Player.KnockbackRemaining > 0);
        Assert.False(b.TryManualDodge());
        float cooldown = b.Player.ManualDodgeCooldown, remaining = b.Player.ManualDodgeRemaining;
        var position = b.Player.Position;
        b.Update(Dt);
        Assert.True(b.PausedThisUpdate);
        Assert.Equal(position, b.Player.Position);
        Assert.Equal(cooldown, b.Player.ManualDodgeCooldown);
        Assert.Equal(remaining, b.Player.ManualDodgeRemaining);
        b.Update(Dt); b.Update(Dt);
        Assert.True(b.Time > Dt);
        if (knockback > 0) Assert.False(b.Player.IsManualDodging);
    }

    [Fact]
    public void ActiveKnockbackAndHitstopBlockActivationWithoutSpendingCooldown()
    {
        var b = Create(); b.Player.Push(Vector2.UnitX, 6);
        Assert.False(b.TryManualDodge()); Assert.Equal(0, b.Player.ManualDodgeCooldown);
        for (int i = 0; i < 10; i++) b.Update(Dt);
        var move = b.Enemy.Moves[1].Definition with { Impact = new(0, 33) };
        b.Projectiles.Add(new(b.Enemy, move, b.Player.Position + new Vector2(12, 0), -Vector2.UnitX)); b.Update(Dt);
        Assert.True(b.HitstopRemaining > 0);
        Assert.False(b.TryManualDodge()); Assert.Equal(0, b.Player.ManualDodgeCooldown);
    }

    [Fact]
    public void ResetDefeatAndDeferredModeChangeCannotLeaveADodgeRunning()
    {
        var b = Create(); var start = b.Player.Position;
        Assert.True(b.TryManualDodge()); b.Update(Dt); b.ToggleControl();
        Assert.Equal(PlayerControlMode.Manual, b.ControlMode);
        Assert.Equal(PlayerControlMode.Autonomous, b.PendingControlMode);
        FinishDodge(b); Assert.Equal(PlayerControlMode.Autonomous, b.ControlMode);
        Assert.False(b.TryManualDodge()); b.Reset();
        Assert.Equal(start, b.Player.Position); Assert.True(b.CanManualDodge);
        Assert.Equal(Vector2.Zero, b.Player.ManualDodgeDirection);
        Assert.Null(b.PendingControlMode);
        Assert.True(b.TryManualDodge()); b.Player.TakeDamage(b.Player.MaxHP);
        Assert.False(b.Player.IsManualDodging); Assert.False(b.TryManualDodge());
        Assert.Equal(BrainState.Defeated, b.Player.State);
    }

    [Theory]
    [InlineData(0)] [InlineData(3)] [InlineData(20)]
    public void RestartClearsDodgeAndCooldownAtEveryStage(int elapsedTicks)
    {
        var b = Create(); var start = b.Player.Position;
        b.SetManualMovement(Vector2.UnitY); Assert.True(b.TryManualDodge());
        for (int i = 0; i < elapsedTicks; i++) b.Update(Dt);
        b.Reset();
        Assert.False(b.Player.IsManualDodging);
        Assert.Equal(0, b.Player.ManualDodgeCooldown);
        Assert.Equal(Vector2.Zero, b.Player.ManualDodgeDirection);
        Assert.Equal(start, b.Player.Position);
        Assert.True(b.CanManualDodge);
        b.Update(Dt); Assert.Equal(start, b.Player.Position);
    }

    [Fact]
    public void LabPausesDodgeAndHeldSpaceIsBlockedUntilReleased()
    {
        var b = Create(); Assert.True(b.TryManualDodge()); b.Update(Dt);
        var lab = new DeveloperLabPanel(b.Player.Moves.ToDictionary(m => m.Definition.Id, m => m.Definition));
        var visible = new Rectangle(0, 0, 480, 270);
        var held = new KeyboardState(Keys.Space);
        var before = (b.Player.Position, b.Player.ManualDodgeRemaining, b.Player.ManualDodgeCooldown);
        for (int i = 0; i < 60; i++)
        {
            var input = lab.RouteInput(visible, Vector2.Zero, ButtonState.Released, held,
                i == 0 ? new HashSet<Keys> { Keys.F1 } : new HashSet<Keys>(), new(), true);
            // This is the same pause contract used by PrototypeGame: consumed frames never update Core.
            if (input == DeveloperLabPanel.InputResult.Pass) b.Update(Dt);
        }
        Assert.Equal(before, (b.Player.Position, b.Player.ManualDodgeRemaining, b.Player.ManualDodgeCooldown));
        Assert.True(lab.Blocks(Keys.Space));
        lab.RouteInput(visible, Vector2.Zero, ButtonState.Released, held, new HashSet<Keys> { Keys.F1 }, new(), true);
        Assert.False(lab.IsOpen); Assert.True(lab.Blocks(Keys.Space));
        lab.ReleaseKeys(new KeyboardState()); Assert.False(lab.Blocks(Keys.Space));
        b.Update(Dt); Assert.True(b.Player.ManualDodgeRemaining < before.ManualDodgeRemaining);
    }

    [Fact]
    public void AutonomousReplayCannotActivateManualDodgeOrChangeItsResults()
    {
        var expected = VisualRegressionTests.ReplayDigest();
        var actual = VisualRegressionTests.ReplayDigest(b =>
        {
            if (b.ControlMode != PlayerControlMode.Autonomous) return;
            var state = (b.Player.DodgeRemaining, b.Player.DodgeCooldown, b.Player.DodgeDirection);
            Assert.False(b.TryManualDodge());
            Assert.Equal(state, (b.Player.DodgeRemaining, b.Player.DodgeCooldown, b.Player.DodgeDirection));
        });
        Assert.Equal(expected, actual);
    }
}
