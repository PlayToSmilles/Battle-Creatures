using System.Numerics;
using System.Text.Json;
using LivingEmerald.Core;
using Xunit;

namespace LivingEmerald.Tests;

public sealed class BehaviorProfileTests
{
    private const float Step = Battle.FixedStepSeconds;
    private static Dictionary<string, MoveDefinition> Moves() => MoveData.Load(Path.Combine(BattleSpecies.Assets, "moves.json"));

    [Fact]
    public void BubbleUsesItsConfiguredProbabilityForTheMarginalSpeedEffect()
    {
        var battle = Duel("0007", "0258", 145);
        Only(battle.Enemy, 0);
        var bubble = battle.Player.Moves[2].Definition;

        var disabled = Value(bubble with { DebuffChance = 0 });
        var canonical = Value(bubble);
        var certain = Value(bubble with { DebuffChance = 100 });

        Assert.Equal(0, disabled.ExpectedEffect);
        Assert.True(certain.ExpectedEffect > 0);
        Assert.Equal(certain.ExpectedEffect * bubble.DebuffChance / 100, canonical.ExpectedEffect, 4);
        Assert.Equal((certain.Score - disabled.Score) * bubble.DebuffChance / 100, canonical.Score - disabled.Score, 4);
        Assert.Equal(0, battle.Enemy.Stage(AttributeKind.Speed));

        AiMoveEvaluation Value(MoveDefinition move)
        {
            battle.Player.Moves[2] = new(move);
            return Evaluate(battle, 2);
        }
    }

    [Fact]
    public void MudSlapValuesThreateningProjectilesButSkipsImmunityAndKnockouts()
    {
        var battle = Duel("0258", "0007", 95);
        Only(battle.Enemy, 1);
        Assert.True(Evaluate(battle, 2).ExpectedEffect > 0);
        Only(battle.Enemy, 0);
        Assert.Equal(0, Evaluate(battle, 2).ExpectedEffect);

        var immune = Duel("0258", "0007", 95, targetType: Element.Flying);
        Only(immune.Enemy, 1);
        var blocked = Evaluate(immune, 2);
        Assert.Equal(AiMoveReason.Immune, blocked.Reason);
        Assert.Equal(0, blocked.ExpectedEffect);

        battle.Enemy.Moves[1].PP = 1;
        battle.Enemy.TakeDamage(battle.Enemy.HP - 1);
        Assert.Equal(0, Evaluate(battle, 2).ExpectedEffect);
    }

    [Fact]
    public void OffensiveStatusTreatsSaturationAndExpiryAtProjectedContactDifferently()
    {
        var full = Duel("0258", "0007", 100);
        Only(full.Enemy, 1);
        full.Enemy.ApplyEffect(AttributeKind.Accuracy, -2, 8);
        Assert.Equal(0, Evaluate(full, 2).ExpectedEffect);

        var expiring = Duel("0258", "0007", 100);
        Only(expiring.Enemy, 1);
        expiring.Enemy.ApplyEffect(AttributeKind.Accuracy, -2, .1f);
        Assert.True(Evaluate(expiring, 2).ExpectedEffect > 0);
        Assert.Equal(-2, expiring.Enemy.Stage(AttributeKind.Accuracy));
        Assert.Equal(.1f, expiring.Enemy.EffectRemaining(AttributeKind.Accuracy));
    }

    [Fact]
    public void EffectUtilityCannotReuseTheLastPPOrIgnoreTheInitiatingSlotsCooldown()
    {
        var battle = Duel("0258", "0007", 32);
        Only(battle.Player, 0);
        var tackle = battle.Player.Moves[0].Definition with
        {
            Debuff = AttributeKind.Defense, StageDelta = -1, DebuffDuration = 6
        };
        battle.Player.Moves[0] = new(tackle) { PP = 1 };
        Assert.Equal(0, Evaluate(battle, 0).ExpectedEffect);
        battle.Player.Moves[0] = new(tackle with { Cooldown = 20 }) { PP = 3 };
        Assert.Equal(0, Evaluate(battle, 0).ExpectedEffect);
        battle.Player.Moves[0] = new(tackle) { PP = 3 };
        Assert.True(Evaluate(battle, 0).ExpectedEffect > 0);
    }

    [Fact]
    public void ActualLeerCreatesAnOpeningForLeafageAndExpiryRemovesIt()
    {
        var battle = Duel("0252", "0258", 40, actorProfile: BehaviorProfile.Strategic);
        Only(battle.Player, 1, 3);
        CombatTests.FreezeEnemy(battle);
        for (int i = 0; i < 50; i++) battle.Update(Step);
        battle.Player.Moves[1].Cooldown = 1.5f;
        battle.Player.DecisionClock = 0;
        battle.Update(Step);
        Assert.Equal("leer", battle.Player.Active?.Definition.Id);
        for (int i = 0; i < 140 && battle.Player.Active != null; i++) battle.Update(Step);
        Assert.Contains(battle.Events, e => e.MoveId == "leer" && e.Stat?.Attribute == AttributeKind.Defense);
        battle.Player.Moves[1].Cooldown = 0;
        Assert.Equal(1, MoveUtility.Select(battle, battle.Player, battle.Enemy));
        var exploited = battle.Player.LastAiDecision!.Moves[1];
        Assert.Equal(AttributeKind.Defense, exploited.ExploitedDefense);
        var leafage = battle.Player.Moves[1].Definition;
        int neutralDamage = Damage.Calculate(battle.Player, battle.Enemy, leafage, out _, (battle.Enemy, AttributeKind.Defense, 0));
        battle.Player.DecisionClock = 0;
        for (int i = 0; i < 140 && !battle.Events.Any(e => e.Kind == "hit" && e.MoveId == "leafage"); i++) battle.Update(Step);
        var hit = Assert.Single(battle.Events, e => e.Kind == "hit" && e.MoveId == "leafage");
        Assert.True(hit.HpLost > neutralDamage);

        battle.Enemy.Tick(battle.Enemy.EffectRemaining(AttributeKind.Defense));
        battle.Player.Moves[1].Cooldown = 0;
        var expired = Evaluate(battle, 1, describe: true);
        Assert.Null(expired.ExploitedDefense);
        Assert.True(exploited.Score > expired.Score);
    }

    [Fact]
    public void LateContactDoesNotCountAnOpeningThatWillExpireFirst()
    {
        var battle = Duel("0252", "0258", 62);
        float neutral = Evaluate(battle, 1).Score;
        battle.Enemy.ApplyEffect(AttributeKind.Defense, -1, .1f);
        Assert.Equal(neutral, Evaluate(battle, 1, describe: true).Score);
        Assert.Null(Evaluate(battle, 1, describe: true).ExploitedDefense);
        battle.Enemy.ApplyEffect(AttributeKind.Defense, -1, 5);
        Assert.True(Evaluate(battle, 1, describe: true).Score > neutral);
    }

    [Fact]
    public void AFormerlyUnavailableAlternativeCanReplaceAnAutomaticOrderBeforeCommitment()
    {
        var battle = Duel("0252", "0258", 40);
        Only(battle.Player, 0, 1);
        CombatTests.FreezeEnemy(battle);
        for (int i = 0; i < 50; i++) battle.Update(Step);
        var actor = battle.Player;
        actor.Moves[1].Cooldown = .3f;
        actor.PendingSlot = MoveUtility.Select(battle, actor, battle.Enemy);
        Assert.Equal(0, actor.PendingSlot);
        actor.AutomaticOrder = true;
        actor.DecisionClock = 1;
        actor.Moves[1].Cooldown = 0;
        int pp = actor.Moves[0].PP;

        battle.Update(Step);

        Assert.Equal("leafage", actor.Active?.Definition.Id);
        Assert.Equal(pp, actor.Moves[0].PP);
        Assert.Null(actor.PendingSlot);
    }

    [Fact]
    public void ForecastingWithCaptureLeavesTheNextRealAimAndSecondaryRollIntact()
    {
        var clean = Duel("0007", "0258", 50, mode: PlayerControlMode.Manual);
        var observed = Duel("0007", "0258", 50, actorProfile: BehaviorProfile.Strategic, mode: PlayerControlMode.Manual);
        foreach (var battle in new[] { clean, observed })
        {
            CombatTests.FreezeEnemy(battle);
            battle.Player.ApplyEffect(AttributeKind.Accuracy, -1, 6);
            battle.Order(2);
        }
        for (int i = 0; i < 150; i++)
        {
            MoveUtility.Select(observed, observed.Player, observed.Enemy);
            clean.Update(Step);
            observed.Update(Step);
            Assert.Equal(clean.Player.Aim, observed.Player.Aim);
            Assert.Equal(clean.Enemy.HP, observed.Enemy.HP);
            Assert.Equal(clean.Enemy.Effects, observed.Enemy.Effects);
            Assert.Equal(clean.Events.Select(ReadEvent), observed.Events.Select(ReadEvent));
            clean.Events.Clear(); observed.Events.Clear();
        }
        Assert.True(clean.Hits > 0);

        static object ReadEvent(CombatEvent e) => (e.Kind, e.MoveId, e.Direction, e.HpLost, e.Stat);
    }

    [Fact]
    public void ProfileIsValidatedAndResetKeepsIndependentCombatants()
    {
        var battle = Duel("0007", "0007", 40, BehaviorProfile.Aggressive, BehaviorProfile.Strategic);
        Assert.Equal(battle.Player.Species, battle.Enemy.Species);
        Assert.Equal(BehaviorProfile.Aggressive, battle.Player.Profile);
        Assert.Equal(BehaviorProfile.Strategic, battle.Enemy.Profile);
        Assert.NotSame(battle.Player.Moves[0], battle.Enemy.Moves[0]);
        var actor = battle.Player;
        battle.Reset();
        Assert.NotSame(actor, battle.Player);
        Assert.Equal(BehaviorProfile.Aggressive, battle.Player.Profile);
        Assert.Equal(BehaviorProfile.Strategic, battle.Enemy.Profile);
        Assert.Throws<InvalidDataException>(() => Duel("0007", "0007", 40, (BehaviorProfile)99));
        Assert.Throws<InvalidDataException>(() => new SimulationSettings(2, 258, 40, SecondProfile: (BehaviorProfile)99).Validate());
    }

    [Fact]
    public void ProfilesChooseDifferentActionsWithTheSameStatsAndSlots()
    {
        var aggressive = Duel("0007", "0258", 40, BehaviorProfile.Aggressive);
        var strategic = Duel("0007", "0258", 40, BehaviorProfile.Strategic);
        foreach (var battle in new[] { aggressive, strategic })
        {
            Only(battle.Player, 0, 3);
            Only(battle.Enemy, 0);
            MoveUtility.Select(battle, battle.Player, battle.Enemy);
        }
        Assert.Equal(0, aggressive.Player.LastAiDecision!.SelectedSlot);
        Assert.Equal(3, strategic.Player.LastAiDecision!.SelectedSlot);
        Assert.Equal(aggressive.Player.LastAiDecision.Moves[0], strategic.Player.LastAiDecision.Moves[0]);
        Assert.True(strategic.Player.LastAiDecision.Moves[3].Score > aggressive.Player.LastAiDecision.Moves[3].Score);
    }

    [Fact]
    public void CautiousAndBalancedMirrorsChooseDifferentPositionsAtTheSameRange()
    {
        var balanced = Duel("0007", "0007", 62);
        var cautious = Duel("0007", "0007", 62, BehaviorProfile.Cautious);
        var hold = TacticalPosition.Choose(balanced, balanced.Player, balanced.Enemy, false);
        var retreat = TacticalPosition.Choose(cautious, cautious.Player, cautious.Enemy, false);
        Assert.Equal(AiPositionKind.Hold, hold.Kind);
        Assert.Equal(AiPositionKind.Retreat, retreat.Kind);
        Assert.True(retreat.Goal.X < hold.Goal.X);
        Assert.Equal(balanced.Player.MoveSpeed, cautious.Player.MoveSpeed);
        Assert.Equal(balanced.Player.HP, cautious.Player.HP);
    }

    [Fact]
    public void TrialsKeepWeightsScopedToTheConfiguredProfileAndBattle()
    {
        var reference = Duel("0007", "0007", 40, BehaviorProfile.Aggressive, BehaviorProfile.Strategic);
        var experimental = Duel("0007", "0007", 40, BehaviorProfile.Aggressive, BehaviorProfile.Strategic,
            trial: BalanceTrial.AggressiveEffects | BalanceTrial.SaturatedRenewal);
        Assert.Equal(new BehaviorPreferences(.65f, .30f, .65f), reference.Player.Preferences);
        Assert.Equal(new BehaviorPreferences(.65f, .30f, .80f), experimental.Player.Preferences);
        Assert.Equal(new BehaviorPreferences(1, .65f, 1.65f), reference.Enemy.Preferences);
        Assert.Equal(new BehaviorPreferences(1, .65f, 1.65f, .75f), experimental.Enemy.Preferences);
        experimental.Reset();
        Assert.Equal(.80f, experimental.Player.Preferences.EffectValue);
        Assert.Equal(.75f, experimental.Enemy.Preferences.SaturatedRenewalValue);
        Assert.Equal(reference.Player.Species, experimental.Player.Species);
        Assert.Equal(reference.Player.Moves.Select(x => x.Definition), experimental.Player.Moves.Select(x => x.Definition));
        Assert.Throws<InvalidDataException>(() => new SimulationSettings(2, 258, 40, BalanceTrial: (BalanceTrial)4).Validate());
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-1, 2)]
    [InlineData(-2, .1f)]
    [InlineData(-2, 2)]
    public void StrategicTrialDiscountsOnlyUsefulSaturatedExtensions(int stage, float remaining)
    {
        var reference = Duel("0258", "0007", 40, BehaviorProfile.Strategic);
        var experimental = Duel("0258", "0007", 40, BehaviorProfile.Strategic, trial: BalanceTrial.SaturatedRenewal);
        foreach (var battle in new[] { reference, experimental })
        {
            Only(battle.Enemy, 0);
            if (stage != 0) battle.Enemy.ApplyEffect(AttributeKind.Attack, stage, remaining);
        }
        float expected = Evaluate(reference, 3).ExpectedEffect;
        Assert.True(expected > 0);
        float factor = stage == -2 && remaining > 1 ? .75f : 1;
        Assert.Equal(expected * factor, Evaluate(experimental, 3).ExpectedEffect, 4);
        Assert.Equal(reference.Enemy.Effects, experimental.Enemy.Effects);
        Assert.Equal(reference.Player.Moves[3].Definition, experimental.Player.Moves[3].Definition);
    }

    [Theory]
    [InlineData(54, 50, false, true, true)]
    [InlineData(54, 54, false, true, false)]
    [InlineData(54, 58, false, false, false)]
    [InlineData(58, 58, false, true, false)]
    [InlineData(58, 58, true, true, true)]
    [InlineData(58, 59, false, false, false)]
    public void ScratchTrialUsesItsNormalDashAndContactRules(float range, float distance, bool diagonal, bool starts, bool hits)
    {
        var moves = Moves();
        Assert.Equal(54, moves["scratch"].Range);
        moves["scratch"] = moves["scratch"] with { Range = range };
        var origin = new Vector2(180, 140);
        var direction = diagonal ? Vector2.Normalize(Vector2.One) : Vector2.UnitX;
        var battle = new Battle(new(new(0, 0, 600, 300)), moves, BattleSpecies.Participant("0255"), BattleSpecies.Participant("0007"),
            origin, origin + direction * distance);
        var slot = Assert.Single(battle.Player.Moves, m => m.Definition.Id == "scratch");
        int pp = slot.PP;
        battle.Player.PendingSlot = Array.IndexOf(battle.Player.Moves, slot);
        battle.TryStart(battle.Player, battle.Enemy);
        Assert.Equal(starts, battle.Player.Active != null);
        battle.Player.PendingSlot = null;
        Assert.Equal(starts ? pp - 1 : pp, slot.PP);
        for (int i = 0; i < 47; i++) battle.Update(Step);
        Assert.Equal(hits, battle.Events.Any(e => e.MoveId == "scratch" && e.HpLost > 0));
    }

    [Theory]
    [InlineData(BalanceTrial.None)]
    [InlineData(BalanceTrial.AggressiveEffects | BalanceTrial.SaturatedRenewal)]
    public void MirrorSimulationSwapsProfilesWithParticipantsAndAggregatesRealEffects(BalanceTrial trial)
    {
        var mirror = BattleSpecies.Enemy();
        var arena = new SimulationArena(new(24, 82, 432, 118), [], 163.2f, 143.1f, 316.8f, 124.2f);
        var settings = new SimulationSettings(2, 258, 40, BehaviorProfile.Aggressive, BehaviorProfile.Strategic, trial);
        var sim = new BattleSimulation(settings, arena, Moves(), mirror, mirror);
        var a = sim.Run();
        var b = new BattleSimulation(settings with { FirstProfile = settings.SecondProfile, SecondProfile = settings.FirstProfile },
            arena, Moves(), mirror, mirror).Run();
        Assert.Equal(7, a.FormatVersion);
        Assert.Equal(settings, a.Settings);
        Assert.Equal(JsonSerializer.Serialize(a), JsonSerializer.Serialize(sim.Run()));
        int observed = 0;
        var instrumented = sim.Run(observe: _ => observed++);
        Assert.True(observed > 0);
        Assert.Equal(JsonSerializer.Serialize(a), JsonSerializer.Serialize(instrumented));
        Assert.Equal(a.Battles[0].Ticks, b.Battles[1].Ticks);
        Assert.Equal(a.Battles[0].FirstHP, b.Battles[1].SecondHP);
        Assert.Equal(a.Battles[0].SecondHP, b.Battles[1].FirstHP);
        Assert.Equal(a.Combatants[0].Moves, b.Combatants[1].Moves);
        Assert.Equal(a.Combatants[1].Moves, b.Combatants[0].Moves);
        Assert.Contains(a.Combatants[1].Moves, m => m.MoveId == "tail-whip" && m.EffectsApplied > 0);
    }

    private static Battle Duel(string first, string second, float distance, BehaviorProfile actorProfile = BehaviorProfile.Balanced,
        BehaviorProfile targetProfile = BehaviorProfile.Balanced, Element? targetType = null,
        PlayerControlMode mode = PlayerControlMode.Autonomous, BalanceTrial trial = BalanceTrial.None)
    {
        var a = BattleSpecies.Participant(first);
        var b = BattleSpecies.Participant(second);
        if (targetType is { } element) b.Species = b.Species with { SecondaryElement = element };
        return new Battle(new(new(0, 0, 600, 300)), Moves(), a, b, new(100, 130), new(100 + distance, 130),
            initialControl: mode, autoSelectPlayer: true, playerProfile: actorProfile, enemyProfile: targetProfile, balanceTrial: trial)
        { CaptureAiDecisions = true };
    }

    private static AiMoveEvaluation Evaluate(Battle battle, int slot, bool describe = false) =>
        MoveUtility.Evaluate(battle.Accuracy, battle.Player, battle.Enemy, battle.Player.Moves[slot],
            Vector2.Distance(battle.Player.Position, battle.Enemy.Position), battle.HasTargetLine(battle.Player, battle.Enemy), describe);

    private static void Only(Fighter fighter, params int[] usable)
    {
        for (int i = 0; i < fighter.Moves.Length; i++)
            if (!usable.Contains(i)) fighter.Moves[i].PP = 0;
    }
}
