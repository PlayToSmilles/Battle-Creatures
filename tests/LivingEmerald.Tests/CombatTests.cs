using System.Numerics;
using LivingEmerald.Core;
using Xunit;
using Xunit.Abstractions;

namespace LivingEmerald.Tests;

public sealed class CombatTests(ITestOutputHelper output)
{
    private static readonly string Assets = Path.Combine(AppContext.BaseDirectory, "assets");
    private static Battle Create(float distance = 80, int? historicalHp = null)
    {
        var moves = MoveData.Load(Path.Combine(Assets, "moves.json"));
        return new(new WorldGeometry(new(0, 0, 600, 300)), moves,
            BattleSpecies.Player(historicalHp), BattleSpecies.Enemy(historicalHp), new(200, 150), new(200 + distance, 150),
            initialControl: PlayerControlMode.Autonomous);
    }
    internal static void FreezeEnemy(Battle b, float phaseTime = -1000)
    {
        // Stationary target fixture, now explicit in the same movement data used by the game.
        b.Enemy.Moves[0] = new(b.Enemy.Moves[0].Definition with { Movement = new() });
        b.Enemy.Active = b.Enemy.Moves[0]; b.Enemy.State = BrainState.Recovering; b.Enemy.PhaseTime = phaseTime;
    }
    private static void Advance(Battle b, float seconds)
    { for (int i = 0; i < (int)(seconds * 60); i++) b.Update(1f / 60); }

    [Fact] public void DiagonalSpeedEqualsCardinalSpeed()
    {
        Assert.Equal(1f, WorldGeometry.NormalizeMovement(new(1, 1)).Length(), 5);
        Assert.Equal(Vector2.Zero, WorldGeometry.NormalizeMovement(Vector2.Zero));
        Assert.Equal(WorldGeometry.NormalizeMovement(new(0, 1)).Length(), WorldGeometry.NormalizeMovement(new(1, 1)).Length(), 5);
    }
    [Fact] public void DamageUsesDefenseCategoryStabAndResistance()
    {
        var b = Create();
        Assert.Equal(5, Damage.Calculate(b.Player, b.Enemy, b.Player.Moves[1].Definition));
        int normal = Damage.Calculate(b.Player, b.Enemy, b.Player.Moves[0].Definition);
        Assert.Equal(8, normal);
        b.Enemy.ApplyEffect(AttributeKind.Defense, -2, 4);
        Assert.True(Damage.Calculate(b.Player, b.Enemy, b.Player.Moves[0].Definition) > normal);
        Assert.Equal(5, Damage.Calculate(b.Player, b.Enemy, b.Player.Moves[1].Definition));
        b.Player.ApplyEffect(AttributeKind.Attack, -2, 4);
        Assert.Equal(normal, Damage.Calculate(b.Player, b.Enemy, b.Player.Moves[0].Definition));
    }
    [Fact] public void OrderDoesNotDealInstantDamageOrConsumePp()
    {
        var b = Create(); FreezeEnemy(b);
        Assert.True(b.Order(1));
        Assert.Equal(b.Enemy.MaxHP, b.Enemy.HP); Assert.Equal(25, b.Player.Moves[1].PP);
        Advance(b, .9f);
        Assert.Equal(b.Enemy.MaxHP, b.Enemy.HP); Assert.Equal(24, b.Player.Moves[1].PP);
        Advance(b, 1.4f);
        Assert.True(b.Enemy.HP < b.Enemy.MaxHP);
    }
    [Fact] public void RepeatedOrderWhileBusyCannotSpendPpTwice()
    {
        var b = Create(); FreezeEnemy(b); b.Order(1); Advance(b, .9f);
        Assert.False(b.Order(1)); Assert.Equal(24, b.Player.Moves[1].PP);
    }
    [Fact] public void CooldownRejectsThenAllowsTheNextOrder()
    {
        var b = Create(); FreezeEnemy(b); b.Order(1); Advance(b, 2.2f);
        Assert.Null(b.Player.Active); Assert.False(b.Order(1));
        Advance(b, 1.5f); Assert.True(b.Order(1));
    }
    [Fact] public void ZeroPpRejectsOrder()
    {
        var b = Create(); b.Player.Moves[0].PP = 0;
        Assert.False(b.Order(0)); Assert.Null(b.Player.PendingSlot);
    }
    [Fact] public void OutOfRangeOrderApproachesBeforeConsumingPp()
    {
        var b = Create(220); FreezeEnemy(b); b.Order(0); Advance(b, 1.2f);
        Assert.Equal(35, b.Player.Moves[0].PP); Assert.Equal(b.Enemy.MaxHP, b.Enemy.HP);
        Assert.True(b.Player.Position.X > 200); Assert.Equal(BrainState.Approaching, b.Player.State);
        Advance(b, 5); Assert.Equal(34, b.Player.Moves[0].PP); Assert.True(b.Enemy.HP < b.Enemy.MaxHP);
    }
    [Fact] public void PendingOrderIsReplacedInsteadOfQueued()
    {
        var b = Create(220); FreezeEnemy(b);
        b.Order(0); b.Order(1); b.Order(2);
        Assert.Equal(2, b.Player.PendingSlot);
        Assert.All(b.Player.Moves, m => Assert.Equal(m.Definition.PP, m.PP));
    }
    [Fact] public void RangeBoundaryIsInclusive()
    {
        var b = Create(54); var move = b.Player.Moves[0].Definition;
        Assert.True(Battle.InRange(b.Player, b.Enemy, move));
        b.Enemy.Position += new Vector2(.01f, 0); Assert.False(Battle.InRange(b.Player, b.Enemy, move));
    }
    [Fact] public void PhysicalDashRequiresContact()
    {
        var b = Create(50); FreezeEnemy(b); b.Order(0); Advance(b, .9f);
        Assert.Equal(b.Enemy.MaxHP, b.Enemy.HP);
        b.Enemy.Position = new(400, 70); Advance(b, 2);
        Assert.Equal(b.Enemy.MaxHP, b.Enemy.HP); Assert.True(b.Misses > 0);
    }
    [Fact] public void ProjectileCanMissAfterAimIsLocked()
    {
        var b = Create(); FreezeEnemy(b); b.Order(1); Advance(b, 1.25f);
        b.Enemy.Position = new(280, 230); Advance(b, 3);
        Assert.Equal(b.Enemy.MaxHP, b.Enemy.HP); Assert.True(b.Misses > 0); Assert.Empty(b.Projectiles);
    }
    [Fact] public void SweptHitTestDetectsFastShotsAndRejectsNearMisses()
    {
        Assert.True(WorldGeometry.SegmentHitsCircle(new(0, 0), new(100, 0), new(50, 2), 3));
        Assert.False(WorldGeometry.SegmentHitsCircle(new(0, 0), new(100, 0), new(50, 4), 3));
    }
    [Fact] public void ObstaclesStopProjectiles()
    {
        var b = Create(); FreezeEnemy(b); b.Order(1); Advance(b, 1.5f);
        Assert.NotEmpty(b.Projectiles);
        // An already launched shot must collide with a supplied world obstacle.
        var world = new WorldGeometry(new(0, 0, 600, 300), new[] { new Box(240, 130, 5, 40) });
        Assert.False(world.ClearLine(new(220, 150), new(280, 150), 3));
        var moves = MoveData.Load(Path.Combine(Assets, "moves.json"));
        var blocked = new Battle(world, moves, (b.Player.Species, b.Player.Animations), (b.Enemy.Species, b.Enemy.Animations), new(200, 150), new(280, 150),
            initialControl: PlayerControlMode.Autonomous);
        FreezeEnemy(blocked);
        blocked.Projectiles.Add(new(blocked.Player, moves["water-gun"], new(220, 150), Vector2.UnitX));
        Advance(blocked, .5f);
        Assert.Equal(blocked.Enemy.MaxHP, blocked.Enemy.HP); Assert.Empty(blocked.Projectiles); Assert.Equal(1, blocked.Misses);
    }
    [Fact] public void TemporaryAttributeStagesAccumulateAndExpire()
    {
        var b = Create();
        b.Player.ApplyEffect(AttributeKind.Attack, -1, 1);
        b.Player.ApplyEffect(AttributeKind.Attack, -1, 1);
        Assert.Single(b.Player.Effects); Assert.Equal(.5f, b.Player.Multiplier(AttributeKind.Attack));
        Advance(b, 1.2f); Assert.Equal(1, b.Player.Multiplier(AttributeKind.Attack));
    }
    [Fact] public void GrowlAndTailWhipTargetCorrespondingAttributes()
    {
        var b = Create(70); FreezeEnemy(b); b.Order(3); Advance(b, 2);
        Assert.Equal(2f / 3, b.Enemy.Multiplier(AttributeKind.Attack));
        Assert.Equal(1, b.Enemy.Multiplier(AttributeKind.Defense)); Assert.Equal(b.Enemy.MaxHP, b.Enemy.HP);
        var whip = b.Enemy.Moves[3].Definition;
        Assert.Equal(AttributeKind.Defense, whip.Debuff);
    }
    [Fact] public void ZeroHpEndsBattleAndClearsOrders()
    {
        var b = Create(); b.Enemy.TakeDamage(10000); b.Update(1f / 60);
        Assert.True(b.Finished); Assert.Equal(0, b.Enemy.HP); Assert.Equal(BrainState.Defeated, b.Enemy.State);
        Assert.False(b.Order(1)); Assert.Empty(b.Projectiles);
    }
    [Fact] public void ResetRestoresEntireBattle()
    {
        var b = Create(); b.Player.TakeDamage(40); b.Player.ApplyEffect(AttributeKind.Speed, -2, 4);
        b.Player.Moves[0].PP = 1; b.Player.Moves[0].Cooldown = 5;
        b.Player.Position = new(40, 40); b.Enemy.TakeDamage(10000); b.Reset();
        Assert.False(b.Finished); Assert.Equal(b.Player.MaxHP, b.Player.HP); Assert.Equal(b.Enemy.MaxHP, b.Enemy.HP);
        Assert.Equal(new Vector2(200, 150), b.Player.Position); Assert.Empty(b.Player.Effects);
        Assert.Equal(35, b.Player.Moves[0].PP); Assert.Equal(0, b.Player.Moves[0].Cooldown);
        Assert.Equal(0, b.Time); Assert.Equal(0, b.Hits); Assert.Empty(b.Events); Assert.Null(b.Player.PendingSlot);
    }
    [Fact] public void MovementCannotTunnelThroughWallsOrOverlapOtherCreature()
    {
        var world = new WorldGeometry(new(0, 0, 300, 200), new[] { new Box(100, 0, 20, 200) });
        var p = world.Move(new(50, 60), new(200, 0), 8, new(200, 60), 8);
        Assert.True(p.X <= 92); Assert.False(world.Blocked(p, 8));
        var open = new WorldGeometry(new(0, 0, 300, 200));
        p = open.Move(new(50, 60), new(200, 0), 8, new(100, 60), 8);
        Assert.True(Vector2.Distance(p, new(100, 60)) >= 16 - .001f); Assert.True(p.X < 100);
    }
    [Fact] public void LongBattleHasAutonomousMovementNoOverlapAndNoUnorderedPlayerAttacks()
    {
        var b = Create(180); var first = b.Player.Position; var enemyFirst = b.Enemy.Position;
        for (int i = 0; i < 60 * 90; i++)
        {
            b.Update(1f / 60);
            Assert.True(Vector2.Distance(b.Player.Position, b.Enemy.Position) >= b.Player.Radius + b.Enemy.Radius - .01f);
            Assert.False(b.World.Blocked(b.Player.Position, b.Player.Radius));
            Assert.False(b.World.Blocked(b.Enemy.Position, b.Enemy.Radius));
        }
        Assert.NotEqual(first, b.Player.Position); Assert.NotEqual(enemyFirst, b.Enemy.Position);
        Assert.All(b.Player.Moves, slot => Assert.Equal(slot.Definition.PP, slot.PP));
        Assert.Contains(b.Enemy.Moves, m => m.PP < m.Definition.PP);
        Assert.True(b.Player.HP < b.Player.MaxHP);
    }

    [Fact] public void PlayerCanWinThroughOrdinaryOrdersWithoutChangingStats()
    {
        var b = Create(100, historicalHp: 160);
        for (int i = 0; i < 60 * 150 && !b.Finished; i++)
        {
            if (b.Player.Active == null && b.Player.PendingSlot == null)
            {
                // Growl reduces the rival's physical pressure before the offensive orders.
                foreach (int slot in new[] { 3, 0, 1, 2 })
                    if (b.Player.Moves[slot].Available) { b.Order(slot); break; }
            }
            b.Update(1f / 60);
        }
        Assert.True(b.Enemy.Defeated, $"Player HP={b.Player.HP}, enemy HP={b.Enemy.HP}");
        Assert.True(b.Player.HP > 0);
    }

    [Fact] public void ActualPrototypeMapAllowsVictoryWithOrdinaryOrders()
    {
        var results = new List<string>();
        bool won = false;
        foreach (var priority in new[] { new[] { 1, 0, 2 }, new[] { 0, 1, 2 }, new[] { 3, 0, 1, 2 }, new[] { 2, 0, 1 }, new[] { 3, 1, 0, 2 } })
        {
            var template = Create();
            var b = new Battle(new WorldGeometry(new(24, 82, 432, 118),
                new[] { new Box(78, 100, 18, 13), new Box(382, 159, 20, 13) }),
                MoveData.Load(Path.Combine(Assets, "moves.json")), (template.Player.Species, template.Player.Animations), (template.Enemy.Species, template.Enemy.Animations),
                new(163.2f, 143.1f), new(316.8f, 124.2f), initialControl: PlayerControlMode.Autonomous);
            for (int i = 0; i < 60 * 150 && !b.Finished; i++)
            {
                if (b.Player.Active == null && b.Player.PendingSlot == null)
                    foreach (int slot in priority) if (b.Player.Moves[slot].Available) { b.Order(slot); break; }
                b.Update(1f / 60);
            }
            results.Add(string.Join(',', priority) + $": {b.Player.HP}/{b.Enemy.HP}");
            won |= b.Enemy.Defeated && !b.Player.Defeated;
        }
        Assert.True(won, string.Join("; ", results));
        output.WriteLine(string.Join("; ", results));
    }
}
