using System.Numerics;

namespace LivingEmerald.Core;

public enum AiMoveReason { Ready, Approach, BlockedLine, NoPP, Cooldown, Immune, NoBenefit }

public readonly record struct AiMoveEvaluation(float Score, AiMoveReason Reason, float ExpectedEffect = 0,
    AttributeKind? ExploitedDefense = null);

public sealed record AiDecision(float Time, int? SelectedSlot, IReadOnlyList<AiMoveEvaluation> Moves, bool Retained,
    float EffectWeight, float ApproachCost);

internal static class MoveUtility
{
    internal static int? Select(Battle battle, Fighter actor, Fighter target, int? retain = null)
    {
        float distance = Vector2.Distance(actor.Position, target.Position);
        bool clearLine = battle.HasTargetLine(actor, target);
        var evaluations = battle.CaptureAiDecisions ? new AiMoveEvaluation[actor.Moves.Length] : null;
        float best = 0;
        float retainedScore = 0;
        int? selected = null;
        for (int i = 0; i < actor.Moves.Length; i++)
        {
            var candidate = Evaluate(battle.Accuracy, actor, target, actor.Moves[i], distance, clearLine, describe: evaluations != null);
            if (i == retain) retainedScore = candidate.Score;
            if (evaluations != null) evaluations[i] = candidate;
            if (candidate.Score <= best) continue;
            best = candidate.Score;
            selected = i;
        }
        // Once an automatic approach is in progress, require a clear improvement to switch its goal.
        bool retained = selected != retain && retainedScore > 0 && best < retainedScore * 1.25f;
        if (retained) selected = retain;
        if (evaluations != null) actor.LastAiDecision = new(battle.Time, selected, Array.AsReadOnly(evaluations), retained,
            actor.Preferences.EffectValue, actor.Preferences.ApproachCost);
        return selected;
    }

    internal static AiMoveEvaluation Evaluate(ProjectileAccuracySettings accuracy, Fighter actor, Fighter target, MoveSlot slot,
        float distance, bool clearLine, bool describe = false, bool threatEstimate = false)
    {
        if (slot.PP <= 0) return new(0, AiMoveReason.NoPP);
        if (!slot.Available) return new(0, AiMoveReason.Cooldown);

        var move = slot.Definition;
        float approach = ApproachSeconds(distance, move, actor.MoveSpeed, clearLine);
        var clip = actor.Animations[move.Animation];
        float commitment = Commitment(move, clip);
        float firingDistance = Math.Min(distance, move.Range);
        float contact = approach + ContactDelay(move, clip) + ProjectileTravel(actor, target, move, firingDistance);
        int damage = Damage.Calculate(actor, target, move, out float? effectiveness, afterSeconds: contact);
        if (effectiveness == 0) return new(0, AiMoveReason.Immune);

        int accuracyStage = actor.EffectRemaining(AttributeKind.Accuracy) > approach ? actor.Stage(AttributeKind.Accuracy) : 0;
        float accuracyFactor = ContactFraction(accuracy, accuracyStage, target, move, firingDistance);
        var preferences = threatEstimate ? BehaviorPreferences.For(BehaviorProfile.Balanced) : actor.Preferences;
        float effect = !threatEstimate && move.DebuffChance > 0 && damage < target.HP && move.Debuff != null
            ? accuracyFactor * (move.DebuffChance / 100) * EffectBenefit(accuracy, actor, target, slot, damage,
                distance, clearLine, contact, approach, commitment)
            : 0;
        float value = Math.Min(target.HP, damage) * accuracyFactor + effect * preferences.EffectValue;
        if (value <= 0) return new(0, AiMoveReason.NoBenefit);

        var reason = !clearLine ? AiMoveReason.BlockedLine : approach > 0 ? AiMoveReason.Approach : AiMoveReason.Ready;
        AttributeKind? opportunity = null;
        if (describe && damage > 0)
        {
            var defense = Damage.DefenseAttribute(move);
            if (target.Stage(defense) < 0 && target.EffectRemaining(defense) > contact &&
                damage > Damage.Calculate(actor, target, move, out _, (target, defense, 0), contact)) opportunity = defense;
        }
        return new(value / (approach * preferences.ApproachCost + commitment), reason, effect, opportunity);
    }

    private static float EffectBenefit(ProjectileAccuracySettings accuracy, Fighter actor, Fighter target, MoveSlot initial,
        int initialDamage, float distance, bool clearLine, float contact, float approach, float commitment)
    {
        var move = initial.Definition;
        if (move.Debuff is not { } attribute) return 0;

        float remaining = Math.Max(0, target.EffectRemaining(attribute) - contact);
        int before = remaining > 0 ? target.Stage(attribute) : 0;
        int after = StatEffect.StageAfter(before, move.StageDelta);

        // At the cap, only the extension can change a future exchange. Neutralization helps only until the old timer would expire.
        float extensionStarts = before == after ? remaining : 0;
        float newRemaining = StatEffect.RemainingAfter(after, remaining, move.DebuffDuration);
        float window = (after == 0 ? remaining : newRemaining) - extensionStarts;
        if (window <= 0) return 0;
        float oldEffectShare = Math.Min(1, (remaining - extensionStarts) / window);

        float windowStarts = contact + extensionStarts;
        float benefit = Math.Max(BestChange(actor, target, Math.Max(0, approach + commitment - windowStarts), defending: false),
            BestChange(target, actor, 0, defending: true));
        return before == after ? benefit * actor.Preferences.SaturatedRenewalValue : benefit;

        float BestChange(Fighter attacker, Fighter defender, float busy, bool defending)
        {
            float best = 0;
            foreach (var followUp in attacker.Moves)
            {
                bool spent = ReferenceEquals(followUp, initial);
                int remainingPP = followUp.PP - (spent ? 1 : 0);
                if (remainingPP <= 0 || followUp.Definition.Power == 0) continue;
                var next = followUp.Definition;
                var clip = attacker.Animations[next.Animation];
                float cooldown = spent ? approach + next.Cooldown : followUp.Cooldown;
                float wait = Math.Max(busy, cooldown - windowStarts);
                float oldValue = oldEffectShare == 0 ? Opportunity(0) : Opportunity(before);
                if (oldEffectShare is > 0 and < 1)
                    oldValue = oldValue * oldEffectShare + Opportunity(0) * (1 - oldEffectShare);
                float newValue = Opportunity(after);
                best = Math.Max(best, defending ? oldValue - newValue : newValue - oldValue);

                float Opportunity(int stage)
                {
                    float speed = defending && attribute == AttributeKind.Speed
                        ? attacker.EffectiveAtStage(attribute, stage) : attacker.MoveSpeed;
                    float nextApproach = ApproachSeconds(distance, next, speed, clearLine);
                    float firstContact = Math.Max(wait, nextApproach) + ContactDelay(next, clip);
                    if (firstContact >= window) return 0;

                    int damage = Damage.Calculate(attacker, defender, next, out _, (target, attribute, stage));
                    float cycle = Math.Max(next.Cooldown, Commitment(next, clip));
                    // Estimate at most two contacts, with a fractional second opportunity for shorter windows.
                    float contacts = Math.Min(Math.Min(remainingPP, 2), 1 + (window - firstContact) / cycle);
                    int nextAccuracy = defending && attribute == AttributeKind.Accuracy ? stage : attacker.Stage(AttributeKind.Accuracy);
                    float chance = ContactFraction(accuracy, nextAccuracy, defender, next, Math.Min(distance, next.Range));
                    int health = defending ? defender.HP : defender.HP - initialDamage;
                    return Math.Min(health, damage * contacts * chance);
                }
            }
            return best;
        }
    }

    private static float ContactFraction(ProjectileAccuracySettings accuracy, int stage, Fighter defender, MoveDefinition move, float distance)
    {
        if (move.Category != MoveCategory.Projectile) return 1;
        float spread = accuracy.HalfAngleRadians(stage);
        if (spread <= 0) return 1;
        float angle = MathF.Asin(Math.Min(1, (defender.Radius + move.ProjectileRadius) / distance));
        return Math.Min(1, angle / spread);
    }

    private static float ProjectileTravel(Fighter actor, Fighter target, MoveDefinition move, float distance) =>
        move.Category == MoveCategory.Projectile
            ? Math.Max(0, distance - actor.Radius - target.Radius - 2 * move.ProjectileRadius - 1) / move.ProjectileSpeed : 0;

    // Use one local escape interval as a detour estimate. The controller still moves through WorldGeometry.
    private static float ApproachSeconds(float distance, MoveDefinition move, float speed, bool clearLine) =>
        Math.Max(0, distance - move.Range) / speed + (clearLine ? 0 : AutonomousController.EscapeDuration);

    private static float ContactDelay(MoveDefinition move, AnimationClip clip) => move.Windup + (float)clip.HitTime;

    private static float Commitment(MoveDefinition move, AnimationClip clip) =>
        move.Windup + move.ExecutionDuration(clip) + move.Recovery;
}
