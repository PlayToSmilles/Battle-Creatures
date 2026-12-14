using System.Numerics;
using LivingEmerald.Core;
using Xunit;

namespace LivingEmerald.Tests;

public sealed class MoveUtilityTests
{
    [Fact]
    public void TreeckoRecognizesLeafageAdvantageOverNormalAttacks()
    {
        var battle = Duel("0252", "0258");
        var decision = Decide(battle);
        Assert.Equal("leafage", SelectedMove(battle, decision));
        Assert.True(decision.Moves[1].Score > decision.Moves[0].Score);
    }

    [Theory]
    [InlineData("0252", true)]
    [InlineData("0007", false)]
    public void TorchicEvaluatesFireAndFlyingAgainstTheActualTarget(string target, bool fireWins)
    {
        var battle = Duel("0255", target);
        var decision = Decide(battle);
        int fire = 1, flying = 2;
        Assert.Equal(fireWins, decision.Moves[fire].Score > decision.Moves[flying].Score);
        if (!fireWins) Assert.True(decision.Moves[0].Score > decision.Moves[fire].Score);
    }

    [Fact]
    public void ImmunityRejectsDamageButLeavesOtherMovesAvailable()
    {
        var battle = Duel("0252", "0258", targetElement: Element.Ghost);
        var decision = Decide(battle);
        Assert.Equal(AiMoveReason.Immune, decision.Moves[0].Reason);
        Assert.Equal(AiMoveReason.Immune, decision.Moves[2].Reason);
        Assert.Equal("leafage", SelectedMove(battle, decision));
    }

    [Fact]
    public void MissingPPAndCooldownAreRejectedWithoutSpendingResourcesOrApplyingDamage()
    {
        var battle = Duel("0252", "0258");
        battle.Player.Moves[1].PP = 0;
        battle.Player.Moves[0].Cooldown = .6f;
        var pp = battle.Player.Moves.Select(slot => slot.PP).ToArray();
        int hp = battle.Enemy.HP;

        var decision = Decide(battle);

        Assert.Equal(AiMoveReason.NoPP, decision.Moves[1].Reason);
        Assert.Equal(AiMoveReason.Cooldown, decision.Moves[0].Reason);
        Assert.True(decision.SelectedSlot is 2 or 3);
        Assert.Equal(pp, battle.Player.Moves.Select(slot => slot.PP));
        Assert.Equal(.6f, battle.Player.Moves[0].Cooldown);
        Assert.Equal(hp, battle.Enemy.HP);
        Assert.Empty(battle.Events);
        Assert.Empty(battle.Projectiles);
        Assert.Null(battle.Player.Active);
        Assert.Null(battle.Player.PendingSlot);
    }

    [Fact]
    public void PhysicalAndSpecialUseTheirOwnEffectiveAttackAndDefenseStages()
    {
        var battle = Duel("0258", "0007");
        var actor = battle.Player;
        var target = battle.Enemy;
        var neutral = Decide(battle);

        actor.ApplyEffect(AttributeKind.Attack, -1, 6);
        target.ApplyEffect(AttributeKind.Defense, -2, 6);
        var physical = Decide(battle);
        Assert.True(physical.Moves[0].Score > neutral.Moves[0].Score);
        Assert.Equal(neutral.Moves[1].Score, physical.Moves[1].Score);

        actor.ApplyEffect(AttributeKind.SpecialAttack, -2, 6);
        target.ApplyEffect(AttributeKind.SpecialDefense, +1, 6);
        var special = Decide(battle);
        Assert.True(special.Moves[1].Score < neutral.Moves[1].Score);
        Assert.Equal(physical.Moves[0].Score, special.Moves[0].Score);
        Assert.Equal(CommitmentScore(actor, target, 0), special.Moves[0].Score);
        Assert.Equal(CommitmentScore(actor, target, 1), special.Moves[1].Score);
    }

    [Fact]
    public void DistancePenalizesShortMovesAndStillAllowsAUsefulApproach()
    {
        var battle = Duel("0255", "0007");
        var close = Decide(battle);
        Assert.Equal(AiMoveReason.Ready, close.Moves[0].Reason);
        battle.Enemy.Position = battle.Player.Position + new Vector2(128, 0);
        var far = Decide(battle);
        Assert.Equal(AiMoveReason.Approach, far.Moves[0].Reason);
        Assert.True(far.Moves[0].Score < close.Moves[0].Score);
        Assert.Equal("ember", SelectedMove(battle, far));

        DisableExcept(battle.Player, 0);
        DisableExcept(battle.Enemy);
        AdvanceToDecision(battle);
        Assert.Equal(0, battle.Player.PendingSlot);
        Assert.Equal(BrainState.Approaching, battle.Player.State);
        Assert.Null(battle.Player.Active);
        for (int i = 0; i < 240 && battle.Player.Active == null; i++) battle.Update(Battle.FixedStepSeconds);
        Assert.Equal("scratch", battle.Player.Active?.Definition.Id);
    }

    [Fact]
    public void BlockedLinePenalizesAReachableMoveAndPreventsPreparationUntilClear()
    {
        const int distance = 46;
        var clear = Duel("0255", "0007", distance);
        var blocked = Duel("0255", "0007", distance, obstacles: [new(121, 110, 7, 40)]);
        var available = Decide(clear).Moves[1];
        var blockedOption = Decide(blocked).Moves[1];
        Assert.Equal(AiMoveReason.BlockedLine, blockedOption.Reason);
        Assert.InRange(blockedOption.Score, 0.01f, available.Score);
        Assert.True(blockedOption.Score < available.Score);

        DisableExcept(blocked.Player, 1);
        DisableExcept(blocked.Enemy);
        AdvanceToDecision(blocked);
        Assert.Equal(1, blocked.Player.PendingSlot);
        Assert.DoesNotContain(blocked.Events, e => e.Kind == "prepare");
        blocked.Enemy.Position = new(110, 180);
        blocked.Update(Battle.FixedStepSeconds);
        Assert.Equal("ember", blocked.Player.Active?.Definition.Id);
    }

    [Theory]
    [InlineData("preparation")]
    [InlineData("execution")]
    [InlineData("recovery")]
    [InlineData("clip")]
    public void TimeCommittedInAnyPhaseCanOutweighMoreRawDamage(string phase)
    {
        var battle = Duel("0255", "0007", changeMoves: moves =>
        {
            var scratch = moves["scratch"] with { Power = 55 };
            moves["scratch"] = phase switch
            {
                "preparation" => scratch with { Windup = 5 },
                "execution" => scratch with { Execution = 5 },
                "recovery" => scratch with { Recovery = 5 },
                _ => scratch with { Animation = "Long" }
            };
        });
        battle.Player.Animations.Add("Long", new("Long", 24, 24, [300], 0, null, null));
        DisableExcept(battle.Player, 0, 1);
        Assert.True(Damage.Calculate(battle.Player, battle.Enemy, battle.Player.Moves[0].Definition) >
            Damage.Calculate(battle.Player, battle.Enemy, battle.Player.Moves[1].Definition));
        Assert.Equal("ember", SelectedMove(battle, Decide(battle)));
    }

    [Fact]
    public void LeerNeedsAPhysicalFollowUpAndCanBeChosenWhenItImprovesTheExchange()
    {
        var battle = Duel("0252", "0258", changeMoves: moves =>
        {
            moves["pound"] = moves["pound"] with { Power = 95 };
            moves["leer"] = moves["leer"] with { Recovery = .05f };
        });
        DisableExcept(battle.Player, 0, 3);
        battle.Player.Moves[0].Cooldown = 1.5f;
        var withFollowUp = Decide(battle);
        Assert.Equal("leer", SelectedMove(battle, withFollowUp));
        Assert.True(withFollowUp.Moves[3].Score > 0);
        battle.Player.Moves[0].PP = 0;
        var withoutFollowUp = Decide(battle);
        Assert.Equal(AiMoveReason.NoBenefit, withoutFollowUp.Moves[3].Reason);
        Assert.Null(withoutFollowUp.SelectedSlot);
    }

    [Fact]
    public void GrowlValuesActualPhysicalThreatAndIgnoresSpecialOnlyOpponents()
    {
        var battle = Duel("0255", "0258");
        DisableExcept(battle.Player, 3);
        DisableExcept(battle.Enemy, 0);
        var physical = Decide(battle);
        Assert.Equal("growl", SelectedMove(battle, physical));
        Assert.True(physical.Moves[3].Score > 0);
        battle.Enemy.Moves[0].PP = 0;
        battle.Enemy.Moves[1].PP = 2;
        Assert.Equal(AiMoveReason.NoBenefit, Decide(battle).Moves[3].Reason);
    }

    [Fact]
    public void StatusIgnoresThreatsThatStayInCooldownForTheEntireEffect()
    {
        var battle = Duel("0255", "0258");
        DisableExcept(battle.Player, 3);
        DisableExcept(battle.Enemy, 0);
        battle.Enemy.Moves[0].Cooldown = 20;
        Assert.Equal(AiMoveReason.NoBenefit, Decide(battle).Moves[3].Reason);
    }

    [Theory]
    [InlineData(AttributeKind.Speed, 0)]
    [InlineData(AttributeKind.Accuracy, 1)]
    public void ExperimentalStatusUsesRangeForSpeedAndProjectileSpreadForAccuracy(AttributeKind attribute, int threat)
    {
        var battle = Duel("0255", "0258", 85, changeMoves: moves =>
            moves["growl"] = moves["growl"] with { Debuff = attribute, DebuffDuration = 2.4f });
        DisableExcept(battle.Player, 3);
        DisableExcept(battle.Enemy, threat);
        Assert.True(Decide(battle).Moves[3].Score > 0);

        battle.Enemy.Position = battle.Player.Position + new Vector2(28, 0);
        Assert.Equal(AiMoveReason.NoBenefit, Decide(battle).Moves[3].Reason);
    }

    [Fact]
    public void SaturatedStatusOnlyRenewsWhenTheExtensionFitsAnotherUsefulContact()
    {
        var battle = Duel("0255", "0258");
        DisableExcept(battle.Player, 3);
        DisableExcept(battle.Enemy, 0);
        var growl = battle.Player.Moves[3].Definition;
        float duration = growl.DebuffDuration + growl.Windup + (float)battle.Player.Animations[growl.Animation].HitTime - .05f;
        battle.Enemy.ApplyEffect(AttributeKind.Attack, -2, duration);
        var saturated = Decide(battle);
        Assert.Equal(AiMoveReason.NoBenefit, saturated.Moves[3].Reason);
        Assert.Null(saturated.SelectedSlot);

        battle.Enemy.Tick(3);
        var extension = Decide(battle);
        Assert.True(extension.Moves[3].Score > 0);
        Assert.Equal("growl", SelectedMove(battle, extension));
        Assert.Equal(-2, battle.Enemy.Stage(AttributeKind.Attack));
        Assert.Equal(duration - 3, battle.Enemy.EffectRemaining(AttributeKind.Attack));
    }

    [Fact]
    public void WithNoUsefulMoveTheControllerKeepsUpdatingWithoutOrdering()
    {
        var battle = Duel("0252", "0258", targetElement: Element.Ghost);
        DisableExcept(battle.Player, 0, 2, 3);
        DisableExcept(battle.Enemy);
        AdvanceToDecision(battle);
        Assert.Null(battle.Player.LastAiDecision!.SelectedSlot);
        Assert.Null(battle.Player.PendingSlot);
        Assert.Null(battle.Player.Active);
        Assert.DoesNotContain(battle.Events, e => e.Kind == "prepare");
        Assert.InRange(battle.Player.DecisionClock, 1.05f, 1.70f);
    }

    [Fact]
    public void AnActiveMoveRetainsItsDecisionAimAndSlotThroughRecovery()
    {
        var battle = Duel("0252", "0258");
        DisableExcept(battle.Player, 1);
        DisableExcept(battle.Enemy);
        AdvanceToDecision(battle);
        var actor = battle.Player;
        var committed = actor.Active;
        var originalDecision = actor.LastAiDecision;
        var aim = actor.Aim;
        Assert.NotNull(committed);
        actor.DecisionClock = 0;
        actor.Moves[0].PP = 1;

        HashSet<BrainState> phases = [];
        for (int i = 0; i < 180 && actor.Active != null; i++)
        {
            phases.Add(actor.State);
            Assert.Same(committed, actor.Active);
            Assert.Same(originalDecision, actor.LastAiDecision);
            Assert.Equal(aim, actor.Aim);
            Assert.Equal(1, actor.Moves[0].PP);
            battle.Update(Battle.FixedStepSeconds);
        }
        Assert.Null(actor.Active);
        Assert.Contains(BrainState.Preparing, phases);
        Assert.Contains(BrainState.Executing, phases);
        Assert.Contains(BrainState.Recovering, phases);
        Assert.Single(battle.Events, e => e.Kind == "prepare");
    }

    [Fact]
    public void MirrorUsesIndependentSlotsAndStableTies()
    {
        var battle = Duel("0252", "0252", changeMoves: moves =>
            moves["quick-attack"] = moves["pound"] with { Id = "quick-attack" });
        DisableExcept(battle.Player, 0, 2);
        DisableExcept(battle.Enemy, 0, 2);
        var left = Decide(battle);
        Assert.Equal(0, left.SelectedSlot);
        Assert.Equal(left.Moves[0], left.Moves[2]);

        battle.Enemy.Moves[0].PP = 0;
        Assert.Equal(2, MoveUtility.Select(battle, battle.Enemy, battle.Player));
        Assert.Same(left, battle.Player.LastAiDecision);
        Assert.NotSame(left, battle.Enemy.LastAiDecision);
        Assert.True(battle.Player.Moves[0].PP > 0);
    }

    [Fact]
    public void ManualOrderAndCommittedAimAreIndependentOfUtility()
    {
        var battle = Duel("0252", "0258", mode: PlayerControlMode.Manual, targetElement: Element.Ghost);
        battle.SetManualAim(-Vector2.UnitY);
        Assert.True(battle.Order(0));
        battle.SetManualAim(Vector2.UnitY);
        battle.Update(Battle.FixedStepSeconds);
        Assert.Equal(PlayerControlMode.Manual, battle.ControlMode);
        Assert.Equal("pound", battle.Player.Active?.Definition.Id);
        Assert.Equal(-Vector2.UnitY, battle.Player.IntendedAim);
        Assert.Null(battle.Player.LastAiDecision);
    }

    private static void AdvanceToDecision(Battle battle)
    {
        for (int i = 0; i < 48; i++) battle.Update(Battle.FixedStepSeconds);
        battle.Player.DecisionClock = 0;
        battle.Update(Battle.FixedStepSeconds);
    }

    private static AiDecision Decide(Battle battle)
    {
        int? slot = MoveUtility.Select(battle, battle.Player, battle.Enemy);
        var decision = Assert.IsType<AiDecision>(battle.Player.LastAiDecision);
        Assert.Equal(slot, decision.SelectedSlot);
        return decision;
    }

    private static string? SelectedMove(Battle battle, AiDecision decision) =>
        decision.SelectedSlot is int slot ? battle.Player.Moves[slot].Definition.Id : null;

    private static float CommitmentScore(Fighter actor, Fighter target, int slot)
    {
        var move = actor.Moves[slot].Definition;
        return Math.Min(target.HP, Damage.Calculate(actor, target, move)) /
            (move.Windup + move.ExecutionDuration(actor.Animations[move.Animation]) + move.Recovery);
    }

    private static void DisableExcept(Fighter actor, params int[] usable)
    {
        for (int i = 0; i < actor.Moves.Length; i++)
            if (!usable.Contains(i)) actor.Moves[i].PP = 0;
    }

    private static Battle Duel(string first, string second, float distance = 40, Box[]? obstacles = null,
        Action<Dictionary<string, MoveDefinition>>? changeMoves = null, Element? targetElement = null,
        PlayerControlMode mode = PlayerControlMode.Autonomous)
    {
        var moves = MoveData.Load(Path.Combine(BattleSpecies.Assets, "moves.json"));
        changeMoves?.Invoke(moves);
        var actor = BattleSpecies.Participant(first);
        var target = BattleSpecies.Participant(second);
        if (targetElement is { } element) target.Species = target.Species with { Element = element };
        return new Battle(new(new(0, 0, 600, 300), obstacles), moves, actor, target,
            new(100, 130), new(100 + distance, 130), initialControl: mode, autoSelectPlayer: true)
        { CaptureAiDecisions = true };
    }
}
