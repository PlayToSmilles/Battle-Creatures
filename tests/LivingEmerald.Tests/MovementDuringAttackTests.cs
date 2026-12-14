using System.Numerics;
using System.Text.Json.Nodes;
using LivingEmerald.Core;
using LivingEmerald.Game;
using Xunit;

namespace LivingEmerald.Tests;

public sealed class MovementDuringAttackTests
{
    private const float Dt = 1f / 60;
    private static readonly string Assets = Path.Combine(AppContext.BaseDirectory, "assets");
    private static Dictionary<string, MoveDefinition> Moves() => MoveData.Load(Path.Combine(Assets, "moves.json"));
    private static Battle Create(WorldGeometry? world = null, PlayerControlMode mode = PlayerControlMode.Manual)
    {
        var b = new Battle(world ?? new(new(0, 0, 600, 300)), Moves(),
            BattleSpecies.Player(), BattleSpecies.Enemy(), new(200, 150), new(450, 150), initialControl: mode);
        CombatTests.FreezeEnemy(b); return b;
    }
    private static void Commit(Battle b, Fighter actor, int slot, BrainState phase)
    {
        actor.Active = null; actor.PendingSlot = slot;
        b.TryStart(actor, actor == b.Player ? b.Enemy : b.Player, Vector2.UnitX);
        actor.State = phase; actor.PhaseTime = 0;
    }
    public static IEnumerable<object[]> Profiles()
    {
        (string Id, float P, float E, float R)[] rows = [("tackle",0,0,.5f),("water-gun",.5f,.35f,1),("mud-slap",.6f,.5f,1),
            ("growl",1,1,1),("bubble",.5f,.35f,1),("tail-whip",.75f,.5f,1)];
        foreach (var row in rows)
        {
            yield return [row.Id, BrainState.Preparing, row.P]; yield return [row.Id, BrainState.Executing, row.E];
            yield return [row.Id, BrainState.Recovering, row.R];
        }
    }
    [Theory] [MemberData(nameof(Profiles))]
    public void DataProfilesApplyExactlyOnceToVoluntaryMovement(string id, BrainState phase, float factor)
    {
        var b = Create(); b.Player.Moves[0] = new(Moves()[id]); Commit(b, b.Player, 0, phase);
        var start = b.Player.Position; b.World.MoveFighter(b.Player, b.Enemy, Vector2.UnitY, b.Player.MoveSpeed, Dt);
        Assert.Equal(factor, b.Player.MovementMultiplier); Assert.Equal(start.Y + 44 * factor / 60, b.Player.Position.Y, 4);
        Assert.Equal(Vector2.UnitX, b.Player.Facing); Assert.Equal(phase, b.Player.State);
    }
    [Theory] [InlineData("preparation", -.01)] [InlineData("preparation", 1.01)] [InlineData("preparation", 1e100)]
    [InlineData("execution", -.01)] [InlineData("execution", 1.01)] [InlineData("execution", 1e100)]
    [InlineData("recovery", -.01)] [InlineData("recovery", 1.01)] [InlineData("recovery", 1e100)]
    public void InvalidMovementDataIsRejected(string phase, double value)
    {
        var json = JsonNode.Parse(File.ReadAllText(Path.Combine(Assets, "moves.json")))!;
        json[1]!["movement"]![phase] = value;
        string path = Path.GetTempFileName();
        try { File.WriteAllText(path, json.ToJsonString()); Assert.Throws<InvalidDataException>(() => MoveData.Load(path)); }
        finally { File.Delete(path); }
    }
    [Fact] public void DashCannotConfigureAdditionalVoluntaryExecutionMovement()
    {
        var json = JsonNode.Parse(File.ReadAllText(Path.Combine(Assets, "moves.json")))!; json[0]!["movement"]!["execution"] = .1;
        string path = Path.GetTempFileName();
        try { File.WriteAllText(path, json.ToJsonString()); Assert.Throws<InvalidDataException>(() => MoveData.Load(path)); }
        finally { File.Delete(path); }
    }
    [Fact] public void SlowAndDiagonalMovementCombineWithoutDoubleReduction()
    {
        var cardinal = Create(); var diagonal = Create(); var start = cardinal.Player.Position;
        foreach (var b in new[] { cardinal, diagonal }) { Commit(b, b.Player, 1, BrainState.Executing); b.Player.ApplyEffect(AttributeKind.Speed, -1, 3); }
        cardinal.SetManualMovement(Vector2.UnitX); diagonal.SetManualMovement(new(1, -1));
        for (int i = 0; i < 20; i++) { cardinal.Update(Dt); diagonal.Update(Dt); }
        float expected = 44 * (2f / 3) * .35f * 20 / 60;
        Assert.InRange(Math.Abs(Vector2.Distance(start, cardinal.Player.Position) - expected), 0, .001f);
        Assert.InRange(Math.Abs(Vector2.Distance(start, diagonal.Player.Position) - expected), 0, .001f);
        Assert.Equal(Vector2.UnitX, diagonal.Player.Aim); Assert.Equal(Vector2.UnitX, diagonal.Player.Facing);
    }
    [Theory] [InlineData(0)] [InlineData(1)] [InlineData(2)]
    public void ExecutionUsesExistingObstacleBoundaryAndBodyCollision(int obstacle)
    {
        var world = new WorldGeometry(new(0, 0, 300, 200), obstacle == 0 ? [new(218, 100, 20, 60)] : []);
        var b = Create(world); b.Player.Position = new(obstacle == 0 ? 209 : obstacle == 1 ? 291 : 200, 150);
        b.Enemy.Position = new(obstacle == 2 ? 216.1f : 100, obstacle == 2 ? 150 : 180);
        Commit(b, b.Player, 1, BrainState.Executing); b.SetManualMovement(Vector2.UnitX);
        for (int i = 0; i < 8; i++) // Reach contact before the real projectile release can push the target away.
        {
            b.Update(Dt); Assert.False(world.Blocked(b.Player.Position, 8));
            Assert.True(Vector2.Distance(b.Player.Position, b.Enemy.Position) >= 15.999f);
        }
        Assert.True(b.Player.Position.X <= (obstacle == 0 ? 210 : obstacle == 1 ? 292 : 200.1f) + .001f);
    }
    [Fact] public void RetreatingShooterLaunchesFromCurrentPositionAndShotNeverFollowsEmitter()
    {
        var b = Create(); b.SetManualAim(Vector2.UnitX); b.SetManualMovement(-Vector2.UnitX); b.Order(1);
        CombatEvent? launch = null;
        for (int i = 0; i < 80 && launch == null; i++) { b.Update(Dt); launch = b.Events.FirstOrDefault(e => e.Kind == "launch"); }
        Assert.NotNull(launch); Assert.True(launch.Position.X < 200); Assert.Equal(b.Player.Position, launch.Position);
        var shot = Assert.Single(b.Projectiles); var expected = launch.Position + Vector2.UnitX * (8 + 3 + 1 + 150 * Dt);
        Assert.InRange(Vector2.Distance(expected, shot.Position), 0, .001f);
        var before = shot.Position; b.SetManualMovement(-Vector2.UnitY); b.SetManualAim(-Vector2.UnitX); b.Update(Dt);
        Assert.InRange(Vector2.Distance(before + Vector2.UnitX * 150 * Dt, shot.Position), 0, .001f);
        Assert.Equal(Vector2.UnitX, shot.Direction); Assert.Equal(Vector2.UnitX, b.Player.Aim); Assert.Equal(Vector2.UnitX, b.Player.Facing);
        Assert.Equal("Shoot", SpriteSet.Animation(b.Player));
    }
    [Fact] public void TackleKeepsExactImposedDashRegardlessOfVoluntaryInput()
    {
        var idle = Create(); var input = Create(); idle.Order(0); input.Order(0); input.SetManualMovement(-Vector2.UnitY);
        for (int i = 0; i < 100; i++)
        {
            idle.Update(Dt); input.Update(Dt);
            Assert.Equal(idle.Player.Position, input.Player.Position); Assert.Equal(idle.Player.Aim, input.Player.Aim);
            Assert.Equal(idle.Hits, input.Hits); Assert.Equal(idle.Misses, input.Misses);
            if (idle.Player.State == BrainState.Recovering) break;
        }
        Assert.True(idle.Player.Position.X > 200); Assert.Equal(150, input.Player.Position.Y);
        var before = input.Player.Position; input.Update(Dt);
        Assert.Equal(before.Y - 44 * .5f / 60, input.Player.Position.Y, 4);
    }
    [Theory] [InlineData(BrainState.Preparing)] [InlineData(BrainState.Executing)] [InlineData(BrainState.Recovering)]
    public void ManualAndAutonomousUseSamePhaseFactorForSameIntention(BrainState phase)
    {
        var manual = Create(); var auto = Create(mode: PlayerControlMode.Autonomous);
        Commit(manual, manual.Player, 1, phase); Commit(auto, auto.Player, 1, phase);
        auto.Player.PositionPlan = new(AiPositionKind.Approach, AiPositionReason.Order, Vector2.UnitX, auto.Player.Position + new Vector2(10, 0));
        auto.Player.PositionUntil = TacticalPosition.Interval;
        manual.SetManualMovement(Vector2.UnitX); manual.Update(Dt); auto.Update(Dt);
        Assert.Equal(manual.Player.Position, auto.Player.Position); Assert.Equal(manual.Player.State, auto.Player.State);
        Assert.Equal(Vector2.UnitX, auto.Player.Facing); Assert.Equal(Vector2.UnitX, auto.Player.Aim);
    }
    [Theory] [InlineData(BrainState.Preparing, .5f)] [InlineData(BrainState.Executing, .35f)] [InlineData(BrainState.Recovering, 1f)]
    public void EnemyUsesSameProfileWithoutChangingCommittedState(BrainState phase, float factor)
    {
        var b = Create(); Commit(b, b.Enemy, 1, phase); var start = b.Enemy.Position;
        b.Enemy.PositionPlan = new(AiPositionKind.Approach, AiPositionReason.Order, -Vector2.UnitX, start - new Vector2(10, 0));
        b.Enemy.PositionUntil = TacticalPosition.Interval;
        b.Update(Dt);
        Assert.Equal(start.X - 44 * factor / 60, b.Enemy.Position.X, 4);
        Assert.Equal(phase, b.Enemy.State); Assert.Equal(Vector2.UnitX, b.Enemy.Aim); Assert.Equal(Vector2.UnitX, b.Enemy.Facing);
    }
    [Fact] public void MovingGrowlChecksRangeAtApplicationRatherThanAtOrder()
    {
        var away = Create(); away.Enemy.Position = new(280, 150); away.SetManualMovement(-Vector2.UnitX); away.Order(3);
        for (int i = 0; i < 35; i++) away.Update(Dt);
        Assert.Contains(away.Events, e => e.Kind == "miss" && e.MoveId == "growl" && e.Outcome == "range");
        Assert.Empty(away.Enemy.Effects);
        var toward = Create(); toward.Enemy.Position = new(310, 150); toward.SetManualMovement(Vector2.UnitX); toward.Order(3);
        for (int i = 0; i < 35; i++) toward.Update(Dt);
        Assert.Contains(toward.Events, e => e.Kind == "hit" && e.MoveId == "growl" && e.HpLost == 0);
        Assert.True(toward.Enemy.Multiplier(AttributeKind.Attack) < 1);
    }
    [Fact] public void PhaseFactorDoesNotReduceKnockbackAndOpposingInputCannotCancelIt()
    {
        var b = Create(); Commit(b, b.Player, 1, BrainState.Preparing); b.Player.Push(Vector2.UnitX, 12);
        b.SetManualMovement(-Vector2.UnitX); var start = b.Player.Position;
        for (int i = 0; i < 9; i++) b.Update(Dt);
        Assert.InRange(b.Player.Position.X - start.X, 11.999f, 12.001f); Assert.Equal(0, b.Player.KnockbackRemaining);
        Assert.Equal(BrainState.Preparing, b.Player.State);
    }
    [Fact] public void HitstopFreezesMovingActionThenResumesWithSamePhaseFactor()
    {
        var b = Create(); Commit(b, b.Player, 1, BrainState.Executing); b.SetManualMovement(Vector2.UnitX);
        var shot = new Projectile(b.Enemy, b.Enemy.Moves[1].Definition, b.Player.Position + Vector2.UnitX * 12, -Vector2.UnitX);
        b.Projectiles.Add(shot); b.Update(Dt); Assert.True(b.HitstopRemaining > 0);
        var position = b.Player.Position; var phase = b.Player.PhaseTime; var cooldown = b.Player.Moves[1].Cooldown;
        b.Update(Dt); Assert.True(b.PausedThisUpdate); Assert.Equal(position, b.Player.Position);
        Assert.Equal(phase, b.Player.PhaseTime); Assert.Equal(cooldown, b.Player.Moves[1].Cooldown);
        b.Update(Dt); Assert.False(b.PausedThisUpdate); Assert.NotEqual(position, b.Player.Position);
        Assert.Equal(.35f, b.Player.MovementMultiplier); Assert.Equal("Shoot", SpriteSet.Animation(b.Player));
    }
    [Fact] public void CompletionRestoresFullSpeedAndMovementFacingWithoutChangingAimMidAction()
    {
        var b = Create(); b.SetManualAim(Vector2.UnitX); b.SetManualMovement(-Vector2.UnitY); b.Order(1); b.Update(Dt);
        for (int i = 0; i < 180 && b.Player.Active != null; i++)
        {
            Assert.Equal(Vector2.UnitX, b.Player.Facing); Assert.Equal(Vector2.UnitX, b.Player.Aim);
            Assert.NotEqual("Walk", SpriteSet.Animation(b.Player)); b.Update(Dt);
        }
        Assert.Null(b.Player.Active); var before = b.Player.Position; b.Update(Dt);
        Assert.Equal(1, b.Player.MovementMultiplier); Assert.Equal(before.Y - 44f / 60, b.Player.Position.Y, 4);
        Assert.Equal(-Vector2.UnitY, b.Player.Facing); Assert.Equal("Walk", SpriteSet.Animation(b.Player));
    }
    [Fact] public void ResetDuringMovingActionClearsInputActionProjectilesAndImpulse()
    {
        var b = Create(); b.SetManualMovement(Vector2.UnitY); b.Order(1);
        for (int i = 0; i < 45; i++) b.Update(Dt);
        Assert.NotEmpty(b.Projectiles); Assert.NotNull(b.Player.Active); b.Player.Push(Vector2.UnitX, 5); b.Reset(); b.Update(Dt);
        Assert.Null(b.Player.Active); Assert.Empty(b.Projectiles); Assert.Equal(new(200,150), b.Player.Position);
        Assert.Equal(1, b.Player.MovementMultiplier); Assert.Equal(0, b.Player.KnockbackRemaining); Assert.Equal(0, b.HitstopRemaining);
    }
}
