using System.Numerics;
using LivingEmerald.Core;
using Xunit;

namespace LivingEmerald.Tests;

public sealed class AutonomousTacticsTests
{
    private const float Step = Battle.FixedStepSeconds;

    [Fact]
    public void ApproachesForAnOffensiveOrderAndKeepsAGoodRangeWithoutOne()
    {
        var battle = Duel();
        Only(battle.Player, 1);
        Only(battle.Enemy, 0);
        var position = battle.Player.Position;
        var hold = TacticalPosition.Choose(battle, battle.Player, battle.Enemy, false);
        Assert.Equal(AiPositionKind.Hold, hold.Kind);
        Assert.Equal(AiPositionReason.Advantage, hold.Reason);
        Assert.Equal(position, hold.Goal);

        Only(battle.Player, 0);
        battle.Player.PendingSlot = 0;
        battle.Player.AutomaticOrder = true;
        var approach = TacticalPosition.Choose(battle, battle.Player, battle.Enemy, false);
        Assert.Equal(AiPositionKind.Approach, approach.Kind);
        Assert.True(approach.Goal.X > position.X);
    }

    [Fact]
    public void RetreatsFromShortRangeThreatWhileKeepingLeafageInRange()
    {
        var battle = Duel();
        battle.Enemy.Position = battle.Player.Position + new Vector2(60, 0);
        Only(battle.Player, 1);
        Only(battle.Enemy, 0);

        var plan = TacticalPosition.Choose(battle, battle.Player, battle.Enemy, false);

        Assert.Equal(AiPositionKind.Retreat, plan.Kind);
        Assert.True(plan.Goal.X < battle.Player.Position.X);
        Assert.True(Vector2.Distance(plan.Goal, battle.Enemy.Position) <= battle.Player.Moves[1].Definition.Range);
        Assert.False(battle.World.Blocked(plan.Goal, battle.Player.Radius));
    }

    [Fact]
    public void FullyBlockedCombatantHasNoPositioningAlternative()
    {
        var world = new WorldGeometry(new(0, 0, 16, 72));
        var battle = Duel(world, new(8, 8), new(8, 24));
        Only(battle.Player, 1);
        var plan = TacticalPosition.Choose(battle, battle.Player, battle.Enemy, false);
        Assert.Equal(AiPositionKind.Hold, plan.Kind);
        Assert.Equal(AiPositionReason.NoSpace, plan.Reason);
        Assert.Equal(battle.Player.Position, plan.Goal);
    }

    [Fact]
    public void LateralMovementCanRecoverLineOfAttack()
    {
        var world = new WorldGeometry(new(0, 0, 480, 270), [new(116, 128, 4, 7)]);
        var battle = Duel(world, new(100, 130), new(160, 130));
        Only(battle.Player, 1);
        Only(battle.Enemy);
        Assert.False(battle.HasTargetLine(battle.Player, battle.Enemy));
        var plan = TacticalPosition.Choose(battle, battle.Player, battle.Enemy, false);
        Assert.Equal(AiPositionKind.ClearLine, plan.Kind);
        Assert.NotEqual(0, plan.Direction.Y);
        Assert.True(battle.HasTargetLine(plan.Goal, battle.Enemy.Position));
        Assert.False(battle.World.Blocked(plan.Goal, battle.Player.Radius));
    }

    [Fact]
    public void AutonomousOrderUsesLocalDetourAndEventuallyPrepares()
    {
        var world = new WorldGeometry(new(0, 0, 480, 270), [new(110, 115, 15, 30)]);
        var battle = Ready(world, new(101, 130), new(180, 130));
        CombatTests.FreezeEnemy(battle);
        Assert.True(battle.Order(1));
        int pp = battle.Player.Moves[1].PP;
        Assert.False(battle.HasTargetLine(battle.Player, battle.Enemy));
        for (int tick = 0; tick < 240 && battle.Player.Active == null; tick++)
        {
            Assert.Equal(pp, battle.Player.Moves[1].PP);
            battle.Update(Step);
            Assert.False(world.Blocked(battle.Player.Position, battle.Player.Radius));
        }
        Assert.Equal("leafage", battle.Player.Active?.Definition.Id);
        Assert.Equal(pp - 1, battle.Player.Moves[1].PP);
        Assert.True(battle.Player.NavigationRecoveries > 0);
    }

    [Theory]
    [InlineData("contact", true)]
    [InlineData("moving away", false)]
    [InlineData("parallel", false)]
    [InlineData("expired", false)]
    [InlineData("cover", false)]
    [InlineData("almost exhausted", false)]
    [InlineData("friendly", false)]
    public void ProjectileRiskRespectsDirectionRangeCoverAndOwnership(string setup, bool expected)
    {
        var battle = Duel(setup == "cover" ? new(new(0, 0, 480, 270), [new(75, 115, 6, 30)]) : null);
        var origin = new Vector2(62, setup == "parallel" ? 152 : 130);
        var owner = setup == "friendly" ? battle.Player : battle.Enemy;
        var shot = new Projectile(owner, battle.Enemy.Moves[1].Definition, origin,
            setup == "moving away" ? -Vector2.UnitX : Vector2.UnitX);
        if (setup == "expired") shot.Expired = true;
        if (setup == "almost exhausted") shot.Distance = shot.Move.Range - 5;
        battle.Projectiles.Add(shot);

        var threat = ThreatAssessment.Find(battle, battle.Player, battle.Enemy);

        Assert.Equal(expected, threat.HasValue);
        if (threat is { } found) Assert.InRange(found.ContactSeconds, .1f, ThreatAssessment.ReactionInterval);
        Assert.Equal(origin, shot.Position);
    }

    [Fact]
    public void OnlyCommittedDashAimCanCreateAnObservableThreat()
    {
        var battle = Duel(enemy: new(150, 130));
        var enemy = battle.Enemy;
        enemy.PendingSlot = 0;
        enemy.Aim = -Vector2.UnitX;
        Assert.Null(ThreatAssessment.Find(battle, battle.Player, enemy));
        enemy.Active = enemy.Moves[0];
        enemy.State = BrainState.Preparing;
        enemy.PhaseTime = enemy.Active.Definition.Windup;
        Assert.NotNull(ThreatAssessment.Find(battle, battle.Player, enemy));
        enemy.Aim = Vector2.UnitX;
        Assert.Null(ThreatAssessment.Find(battle, battle.Player, enemy));
    }

    [Fact]
    public void WalksLaterallyWhenThereIsTimeAndKeepsSharedDodgeAvailable()
    {
        var battle = Ready();
        Launch(battle, 40);
        Think(battle);
        Assert.Equal(AiDefenseReason.WalkingSuffices, battle.Player.LastAiPosition?.Defense);
        Assert.NotEqual(0, battle.Player.Velocity.Y);
        Assert.Equal(0, battle.Player.DodgeCooldown);
        Assert.DoesNotContain(battle.Events, e => e.Kind == "dodge");
    }

    [Fact]
    public void ChoosesAnOpenDodgeAndUsesTheSharedDistanceTimeAndCooldown()
    {
        var battle = Ready(player: new(100, 8), enemy: new(190, 25));
        Launch(battle, 21);
        var start = battle.Player.Position;
        Think(battle);
        Assert.Equal(AiDefenseReason.Dodge, battle.Player.LastAiPosition?.Defense);
        Assert.True(battle.Player.DodgeDirection.Y > 0);
        Assert.True(battle.Player.IsDodging);
        Assert.Equal(ManualDodgeSettings.Cooldown, battle.Player.DodgeCooldown);
        Assert.Equal(0, battle.Enemy.DodgeCooldown);

        int ticks = 1;
        while (battle.Player.IsDodging && ticks < 30)
        {
            Assert.False(battle.World.Blocked(battle.Player.Position, battle.Player.Radius));
            battle.AdvanceDodge(battle.Player, battle.Enemy, Step);
            ticks++;
        }
        Assert.Equal(10, ticks);
        Assert.Equal(ManualDodgeSettings.Distance, Vector2.Distance(start, battle.Player.Position), 3);
        Assert.Single(battle.Events, e => e.Kind == "dodge");
        Assert.False(battle.TryDodge(battle.Player, Vector2.UnitY, autonomous: true));
    }

    [Fact]
    public void UnavailableDodgeFallsBackToMovementAndDoesNotOverrideExplicitOrder()
    {
        var battle = Ready();
        Assert.True(battle.Order(0));
        Launch(battle, 21);
        Think(battle);

        Assert.Equal(AiDefenseReason.DodgeUnavailable, battle.Player.LastAiPosition?.Defense);
        Assert.False(battle.Player.IsDodging);
        Assert.Equal(0, battle.Player.PendingSlot);
        Assert.DoesNotContain(battle.Events, e => e.Kind == "dodge");
    }

    [Fact]
    public void DoesNotSpendDodgeInACorridorWithNoSafeDirection()
    {
        var battle = Ready(new(new(0, 0, 480, 16)), new(100, 8), new(190, 8));
        Launch(battle, 21);
        Think(battle);
        Assert.Equal(AiDefenseReason.NoSafeDodge, battle.Player.LastAiPosition?.Defense);
        Assert.Equal(0, battle.Player.DodgeCooldown);
        Assert.False(battle.World.Blocked(battle.Player.Position, battle.Player.Radius));
    }

    [Theory]
    [InlineData(BrainState.Preparing)]
    [InlineData(BrainState.Executing)]
    [InlineData(BrainState.Recovering)]
    public void ThreatDoesNotCancelACommittedPhase(BrainState state)
    {
        var battle = Ready();
        Launch(battle, 21);
        var actor = battle.Player;
        actor.Active = actor.Moves[1];
        actor.Aim = -Vector2.UnitY;
        actor.State = state;
        Think(battle);
        Assert.Same(actor.Moves[1], actor.Active);
        Assert.Equal(-Vector2.UnitY, actor.Aim);
        Assert.Equal(state, actor.State);
        Assert.False(actor.IsDodging);
    }

    [Fact]
    public void ReconsidersOnlyAutomaticOrdersOnTheDecisionClock()
    {
        var battle = Ready(actor: "0255");
        battle.Enemy.Position = battle.Player.Position + new Vector2(130, 0);
        Only(battle.Player, 0, 1);
        battle.Player.PendingSlot = 0;
        battle.Player.AutomaticOrder = true;
        battle.Player.DecisionClock = .2f;
        int pp = battle.Player.Moves[0].PP;
        Think(battle);
        Assert.Equal(0, battle.Player.PendingSlot);
        Assert.Null(battle.Player.Active);
        var plan = battle.Player.PositionPlan;
        var end = battle.Player.PositionUntil;
        Think(battle);
        Assert.Equal(plan, battle.Player.PositionPlan);
        Assert.Equal(end, battle.Player.PositionUntil);

        battle.Player.DecisionClock = 0;
        Think(battle);
        Assert.Equal("ember", battle.Player.Active?.Definition.Id);
        Assert.Equal(pp, battle.Player.Moves[0].PP);
    }

    private static void Launch(Battle battle, float distance) =>
        battle.Projectiles.Add(new(battle.Enemy, battle.Enemy.Moves[1].Definition,
            battle.Player.Position - new Vector2(distance, 0), Vector2.UnitX));

    private static void Think(Battle battle) =>
        AutonomousController.Think(battle, battle.Player, battle.Enemy, false, true, Step, new ImmediateReaction());

    private static void Only(Fighter fighter, params int[] slots)
    {
        for (int slot = 0; slot < fighter.Moves.Length; slot++)
            if (!slots.Contains(slot)) fighter.Moves[slot].PP = 0;
    }

    private static Battle Ready(WorldGeometry? world = null, Vector2? player = null, Vector2? enemy = null, string actor = "0252")
    {
        var battle = Duel(world, player, enemy, actor);
        for (int i = 0; i < 50; i++) battle.Update(Step);
        battle.Player.Position = player ?? new(100, 130);
        battle.Enemy.Position = enemy ?? new(190, 130);
        battle.Player.ReactionClock = 0;
        battle.Player.PositionUntil = 0;
        battle.Events.Clear();
        return battle;
    }

    private static Battle Duel(WorldGeometry? world = null, Vector2? player = null, Vector2? enemy = null, string actor = "0252") =>
        new(world ?? new(new(0, 0, 480, 270)), MoveData.Load(Path.Combine(BattleSpecies.Assets, "moves.json")),
            BattleSpecies.Participant(actor), BattleSpecies.Enemy(), player ?? new(100, 130), enemy ?? new(190, 130),
            initialControl: PlayerControlMode.Autonomous, autoSelectPlayer: true) { CaptureAiDecisions = true };

    private sealed class ImmediateReaction : Random
    {
        public override double NextDouble() => 0;
    }
}
