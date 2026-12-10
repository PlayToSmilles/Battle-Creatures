using System.Numerics;
using LivingEmerald.Core;
using Xunit;

namespace LivingEmerald.Tests;

public sealed class ManualControlTests
{
    private static Battle Create(WorldGeometry? world = null)
    {
        string assets = Path.Combine(AppContext.BaseDirectory, "assets");
        var battle = new Battle(world ?? new WorldGeometry(new(0, 0, 600, 300)),
            MoveData.Load(Path.Combine(assets, "moves.json")),
            AnimationClip.Load(Path.Combine(assets, "sprites/0258/AnimData.xml")),
            AnimationClip.Load(Path.Combine(assets, "sprites/0007/AnimData.xml")), new(200, 150), new(450, 150));
        // Stationary target fixture: the player still uses the complete combat/movement rules.
        CombatTests.FreezeEnemy(battle);
        return battle;
    }
    private static void Advance(Battle b, float seconds, int hz = 60)
    { for (int i = 0; i < (int)(seconds * hz); i++) b.Update(1f / hz); }

    [Fact] public void DefaultManualWaitsForMovementAndRetainsFacing()
    {
        var b = Create(); var position = b.Player.Position; var facing = b.Player.Facing;
        Advance(b, 2);
        Assert.Equal(PlayerControlMode.Manual, b.ControlMode);
        Assert.Equal(position, b.Player.Position); Assert.Equal(facing, b.Player.Facing);
        Assert.Equal(BrainState.Idle, b.Player.State);
    }

    [Fact] public void ManualMovementUsesSpeedAndPreservesLastDirectionAfterStopping()
    {
        var b = Create(); b.SetManualMovement(-Vector2.UnitY); Advance(b, 1);
        Assert.Equal(106, b.Player.Position.Y, 2); Assert.Equal(4, b.Player.Direction);
        Assert.Equal(BrainState.Moving, b.Player.State);
        var p = b.Player.Position; b.SetManualMovement(Vector2.Zero); Advance(b, 1);
        Assert.Equal(p, b.Player.Position); Assert.Equal(-Vector2.UnitY, b.Player.Facing);
        Assert.Equal(4, b.Player.Direction); Assert.Equal(BrainState.Idle, b.Player.State);
    }

    [Fact] public void ManualDiagonalSpeedMatchesCardinalSpeed()
    {
        var cardinal = Create(); var diagonal = Create(); var start = cardinal.Player.Position;
        cardinal.SetManualMovement(Vector2.UnitX); diagonal.SetManualMovement(new(1, -1));
        Advance(cardinal, 1); Advance(diagonal, 1);
        Assert.Equal(Vector2.Distance(start, cardinal.Player.Position), Vector2.Distance(start, diagonal.Player.Position), 2);
        Assert.Equal(3, diagonal.Player.Direction);
    }

    [Fact] public void ManualMovementIsIndependentOfUpdateFrequency()
    {
        var slow = Create(); var fast = Create(); slow.SetManualMovement(Vector2.UnitX); fast.SetManualMovement(Vector2.UnitX);
        Advance(slow, 2, 30); Advance(fast, 2, 120);
        Assert.InRange(Vector2.Distance(slow.Player.Position, fast.Player.Position), 0, .01f);
        Assert.Equal(288, fast.Player.Position.X, 2);
    }

    [Fact] public void ManualCollisionStopsAtObstaclesAndOtherFighter()
    {
        var world = new WorldGeometry(new(0, 0, 600, 300), new[] { new Box(230, 100, 20, 100) });
        var b = Create(world); b.SetManualMovement(Vector2.UnitX); Advance(b, 3);
        Assert.True(b.Player.Position.X <= 222); Assert.False(world.Blocked(b.Player.Position, b.Player.Radius));
        b = Create(); b.Enemy.Position = new(240, 150); b.SetManualMovement(Vector2.UnitX); Advance(b, 3);
        Assert.True(Vector2.Distance(b.Player.Position, b.Enemy.Position) >= 16 - .001f);
        Assert.True(b.Player.Position.X < b.Enemy.Position.X);
    }

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)]
    public void ManualOrdersNeverApproachOrAutoAimAtDistantEnemy(int slot)
    {
        var b = Create(); b.SetManualMovement(-Vector2.UnitY); Assert.True(b.Order(slot)); b.Update(1f / 60);
        Assert.Equal(BrainState.Preparing, b.Player.State); Assert.Null(b.Player.PendingSlot);
        Assert.Equal(-Vector2.UnitY, b.Player.Aim);
        Assert.Equal(b.Player.Moves[slot].Definition.PP - 1, b.Player.Moves[slot].PP);
        b.SetManualMovement(Vector2.Zero); Advance(b, 2);
        Assert.Equal(200, b.Player.Position.X, 3); Assert.Equal(160, b.Enemy.HP);
        if (slot != 0) Assert.Equal(150, b.Player.Position.Y, 3);
    }

    [Theory]
    [InlineData(1, 213.64f)] [InlineData(2, 217.0867f)]
    public void ManualProjectilesKeepFacingAtCommitAndCanMiss(int slot, float expectedX)
    {
        var b = Create(); b.SetManualMovement(-Vector2.UnitY); b.Order(slot); b.Update(1f / 60);
        b.SetManualMovement(Vector2.UnitX); Advance(b, .7f);
        var p = Assert.Single(b.Projectiles); Assert.Equal(-Vector2.UnitY, p.Direction);
        Assert.Equal(-Vector2.UnitY, b.Player.Facing); Assert.Equal(expectedX, b.Player.Position.X, 3); Assert.Equal(150, b.Player.Position.Y);
        b.SetManualMovement(Vector2.Zero); Advance(b, 3);
        Assert.Equal(160, b.Enemy.HP); Assert.True(b.Misses > 0);
    }

    [Fact] public void ManualTackleContinuesCommittedDashAndUsesContact()
    {
        var b = Create(); b.Enemy.Position = new(238, 150); b.Order(0); b.Update(1f / 60);
        b.ToggleControl(); b.SetManualMovement(-Vector2.UnitY);
        Advance(b, .7f);
        Assert.True(b.Player.Position.X > 200); Assert.Equal(150, b.Player.Position.Y, 3);
        Assert.Equal(Vector2.UnitX, b.Player.Aim); Assert.Equal(PlayerControlMode.Manual, b.ControlMode);
        Assert.True(b.Enemy.HP < 160); Assert.True(Vector2.Distance(b.Player.Position, b.Enemy.Position) >= 16 - .001f);
    }

    [Theory]
    [InlineData(BrainState.Preparing, .5f)] [InlineData(BrainState.Executing, .35f)] [InlineData(BrainState.Recovering, 1f)]
    public void ToggleAndMovementCannotCancelCommittedPhase(BrainState state, float factor)
    {
        var b = Create(); b.Order(1);
        for (int i = 0; i < 150 && b.Player.State != state; i++) b.Update(1f / 60);
        Assert.Equal(state, b.Player.State);
        var active = b.Player.Active; var phaseTime = b.Player.PhaseTime; var p = b.Player.Position;
        b.ToggleControl(); b.SetManualMovement(Vector2.UnitX);
        Assert.Equal(phaseTime, b.Player.PhaseTime); Assert.Same(active, b.Player.Active);
        Assert.Equal(PlayerControlMode.Autonomous, b.PendingControlMode);
        Assert.False(b.Order(2)); b.Update(1f / 60);
        Assert.Same(active, b.Player.Active); Assert.Equal(p.X + 44 * factor / 60, b.Player.Position.X, 4); Assert.Equal(p.Y, b.Player.Position.Y);
        Assert.Equal(PlayerControlMode.Manual, b.ControlMode); Assert.Equal(24, b.Player.Moves[1].PP);
    }

    [Fact] public void DeferredTogglePreservesPpCooldownAndFullRecovery()
    {
        var b = Create(); b.Order(1); b.Update(1f / 60);
        float cooldown = b.Player.Moves[1].Cooldown; int frames = 0;
        b.ToggleControl();
        while (b.Player.Active != null && frames < 200) { b.Update(1f / 60); frames++; }
        Assert.InRange(frames, 65, 100); Assert.Equal(PlayerControlMode.Autonomous, b.ControlMode);
        Assert.Null(b.PendingControlMode); Assert.Equal(24, b.Player.Moves[1].PP);
        Assert.Equal(cooldown - frames / 60f, b.Player.Moves[1].Cooldown, 3);
        cooldown = b.Player.Moves[1].Cooldown; b.ToggleControl();
        Assert.Equal(PlayerControlMode.Manual, b.ControlMode); Assert.Equal(cooldown, b.Player.Moves[1].Cooldown);
        Assert.Equal(24, b.Player.Moves[1].PP);
    }

    [Fact] public void SecondToggleCancelsOnlyRequestedModeChange()
    {
        var b = Create(); b.Order(0); b.Update(1f / 60);
        var active = b.Player.Active; b.ToggleControl(); b.ToggleControl();
        Assert.Null(b.PendingControlMode); Assert.Same(active, b.Player.Active); Assert.Equal(34, b.Player.Moves[0].PP);
        Advance(b, 2); Assert.Equal(PlayerControlMode.Manual, b.ControlMode);
    }

    [Fact] public void AutonomousApproachReturnsAndUnstartedOrderIsDiscardedOnManualSwitch()
    {
        var b = Create(); b.ToggleControl(); b.Order(0); Advance(b, 1.3f);
        Assert.Equal(PlayerControlMode.Autonomous, b.ControlMode); Assert.Equal(BrainState.Approaching, b.Player.State);
        Assert.True(b.Player.Position.X > 200); Assert.Equal(35, b.Player.Moves[0].PP);
        b.ToggleControl(); var p = b.Player.Position; Advance(b, 1);
        Assert.Null(b.Player.PendingSlot); Assert.Equal(p, b.Player.Position); Assert.Equal(35, b.Player.Moves[0].PP);
    }

    [Fact] public void ResetRestoresDefaultManualAndClearsDeferredModeAndMovement()
    {
        var b = Create(); b.Order(0); b.Update(1f / 60); b.ToggleControl(); b.SetManualMovement(Vector2.UnitX); b.Reset();
        Assert.Equal(PlayerControlMode.Manual, b.ControlMode); Assert.Null(b.PendingControlMode);
        Advance(b, .5f); Assert.Equal(new Vector2(200, 150), b.Player.Position);
    }

    [Theory]
    [InlineData(8, 8, -1, -1)] [InlineData(192, 8, 1, -1)]
    [InlineData(8, 192, -1, 1)] [InlineData(192, 192, 1, 1)]
    public void AutonomousNavigationFindsSpaceInsteadOfPressingCorner(float x, float y, float dx, float dy)
    {
        var b = Create(new(new(0, 0, 200, 200))); b.Player.Position = new(100, 100); b.Enemy.Position = new(x, y);
        b.Enemy.Active = null; b.Enemy.State = BrainState.Idle; // This fixture tests free navigation, not a zero-movement committed action.
        for (int i = 0; i < 40; i++)
        {
            AutonomousController.Move(b, b.Enemy, b.Player, new(dx, dy), b.Enemy.Speed, 1f / 60);
            Assert.False(b.World.Blocked(b.Enemy.Position, b.Enemy.Radius));
            Assert.True(Vector2.Distance(b.Player.Position, b.Enemy.Position) >= 16 - .001f);
        }
        Assert.True(b.Enemy.NavigationRecoveries > 0);
        Assert.True(b.World.Clearance(b.Enemy.Position, b.Enemy.Radius) > 8);
    }

    [Fact] public void AutonomousNavigationEscapesBlockedObstacle()
    {
        var b = Create(new(new(0, 0, 300, 200), new[] { new Box(100, 70, 10, 70) }));
        b.Player.Position = new(200, 100); b.Enemy.Position = new(92, 100);
        b.Enemy.Active = null; b.Enemy.State = BrainState.Idle;
        for (int i = 0; i < 40; i++) AutonomousController.Move(b, b.Enemy, b.Player, Vector2.UnitX, b.Enemy.Speed, 1f / 60);
        Assert.True(b.Enemy.NavigationRecoveries > 0);
        Assert.True(b.World.Clearance(b.Enemy.Position, 8) > 8);
        Assert.False(b.World.Blocked(b.Enemy.Position, 8));
    }

    [Theory]
    [InlineData(0, 200f)] [InlineData(1, 213.64f)] [InlineData(2, 217.0867f)]
    public void MouseAimIsCapturedAtOrderAndIndependentOfMovement(int slot, float expectedX)
    {
        var b = Create(); b.SetManualMovement(Vector2.UnitX); b.SetManualAim(-Vector2.UnitY);
        Assert.Equal(Vector2.UnitX, b.Player.Facing);
        b.Order(slot);
        // Moving the cursor even before the next simulation tick cannot redirect this order.
        b.SetManualAim(Vector2.UnitY); b.Update(1f / 60);
        Assert.Equal(-Vector2.UnitY, b.Player.Aim); Assert.Equal(-Vector2.UnitY, b.Player.Facing);
        b.SetManualAim(-Vector2.UnitX); Advance(b, .7f);
        Assert.Equal(-Vector2.UnitY, b.Player.Aim); Assert.Equal(-Vector2.UnitY, b.Player.Facing);
        Assert.Equal(expectedX, b.Player.Position.X, 3);
        if (slot != 0) Assert.Equal(-Vector2.UnitY, Assert.Single(b.Projectiles).Direction);
    }

    [Fact] public void MovementFacesTravelAndOnlyAttackTurnsTowardMouse()
    {
        var b = Create(); b.SetManualAim(-Vector2.UnitY); b.SetManualMovement(Vector2.UnitX); Advance(b, 1);
        Assert.True(b.Player.Position.X > 240); Assert.Equal(150, b.Player.Position.Y);
        Assert.Equal(Vector2.UnitX, b.Player.Facing); Assert.Equal(2, b.Player.Direction);
        b.SetManualMovement(Vector2.Zero); b.SetManualAim(Vector2.UnitY); Advance(b, .2f);
        Assert.Equal(Vector2.UnitX, b.Player.Facing);
        b.Order(1); b.Update(1f / 60);
        Assert.Equal(Vector2.UnitY, b.Player.Facing); Assert.Equal(Vector2.UnitY, b.Player.Aim);
        b.SetManualAim(-Vector2.UnitX); Advance(b, 2);
        Assert.Equal(Vector2.UnitY, b.Player.Facing);
        b.SetManualMovement(-Vector2.UnitY); Advance(b, .2f);
        Assert.Equal(-Vector2.UnitY, b.Player.Facing); Assert.Equal(4, b.Player.Direction);
    }

    [Fact] public void MouseDoesNotControlAutonomousAim()
    {
        var b = Create(); b.ToggleControl(); b.SetManualAim(-Vector2.UnitX); b.Order(1);
        for (int i = 0; i < 400 && b.Player.Active == null; i++) b.Update(1f / 60);
        Assert.NotNull(b.Player.Active);
        Assert.True(b.Player.Aim.X > .9f); Assert.True(Math.Abs(b.Player.Aim.Y) < .1f);
    }
}
