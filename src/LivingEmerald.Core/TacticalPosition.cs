using System.Numerics;

namespace LivingEmerald.Core;

public enum AiPositionKind { Hold, Approach, Retreat, Circle, ClearLine, Detour, Dodge }
public enum AiPositionReason { Advantage, NoOpportunity, NoSpace, Order, Obstacle, Threat }
public enum AiDefenseReason { None, WalkingSuffices, Dodge, DodgeUnavailable, NoSafeDodge, ReactionMissed }

public readonly record struct AiPositionDecision(AiPositionKind Kind, AiPositionReason Reason, Vector2 Direction, Vector2 Goal,
    string? ThreatMove, float? ContactSeconds, AiDefenseReason Defense, float ExposureCost);

internal readonly record struct TacticalMove(AiPositionKind Kind, AiPositionReason Reason, Vector2 Direction, Vector2 Goal);

internal static class TacticalPosition
{
    internal const float Interval = .28f;

    internal static TacticalMove Choose(Battle battle, Fighter actor, Fighter target, bool enemy)
    {
        var origin = actor.Position;
        var toward = WorldGeometry.NormalizeMovement(target.Position - origin);
        var side = new Vector2(-toward.Y, toward.X) * (enemy ? -1 : 1);
        bool clear = battle.HasTargetLine(actor, target);
        float distance = Vector2.Distance(origin, target.Position);
        int? order = actor.PendingSlot;
        if (order != null && !actor.AutomaticOrder && clear)
            return new(AiPositionKind.Approach, AiPositionReason.Order, toward, Preview(toward));

        float offense = Offense(actor, target, distance, clear, order);
        float score = Score(offense, distance, clear);
        // Ignore small changes in exposure while holding. A pending approach is already a decision to close in.
        float best = score + (order == null ? Math.Max(.15f, offense * .06f) : 0);
        var plan = new TacticalMove(AiPositionKind.Hold, offense > 0 ? AiPositionReason.Advantage : AiPositionReason.NoOpportunity,
            Vector2.Zero, origin);
        bool canMove = false;
        Span<Vector2> directions = [toward, toward + side, toward - side, side, -side, -toward];
        foreach (var direction in directions)
        {
            var destination = Preview(direction);
            if (Vector2.DistanceSquared(destination, origin) < 1) continue;
            canMove = true;
            float newDistance = Vector2.Distance(destination, target.Position);
            bool newLine = battle.HasTargetLine(destination, target.Position);
            bool retreating = newDistance > distance + 1;
            if (order != null && retreating && (clear || !newLine)) continue;
            float newOffense = Offense(actor, target, newDistance, newLine, order);
            // Keep a credible attack opportunity when giving ground.
            if (retreating && order == null && (offense <= 0 || newOffense < offense * .9f)) continue;
            // Range and line can be restored by an explicit order even when the chosen attack has zero utility.
            float candidate = Score(newOffense, newDistance, newLine);
            if (order != null && (!clear && newLine || clear == newLine && newDistance < distance))
                candidate += .01f;
            if (candidate <= best) continue;
            best = candidate;
            var kind = !clear && newLine ? AiPositionKind.ClearLine : retreating ? AiPositionKind.Retreat :
                Vector2.Dot(WorldGeometry.NormalizeMovement(direction), toward) > .8f ? AiPositionKind.Approach : AiPositionKind.Circle;
            plan = new(kind, order != null ? AiPositionReason.Order : AiPositionReason.Advantage,
                WorldGeometry.NormalizeMovement(direction), destination);
        }

        if (plan.Direction != Vector2.Zero) return plan;
        if (order != null && toward != Vector2.Zero)
            return new(clear ? AiPositionKind.Approach : AiPositionKind.Detour,
                clear ? AiPositionReason.Order : AiPositionReason.Obstacle, toward, Preview(toward));
        return canMove ? plan : plan with { Reason = AiPositionReason.NoSpace };

        Vector2 Preview(Vector2 direction) => battle.World.PreviewMovement(actor, target, direction, actor.MoveSpeed, Interval);

        float Score(float benefit, float gap, bool line) => order != null ? benefit :
            benefit - actor.Preferences.ExposureCost * Offense(target, actor, gap, line, null, threatening: true);

        float Offense(Fighter attacker, Fighter defender, float gap, bool line, int? preferred, bool threatening = false)
        {
            if (preferred is int slot)
                return MoveUtility.Evaluate(battle.Accuracy, attacker, defender, attacker.Moves[slot], gap, line).Score;
            float value = 0;
            foreach (var move in attacker.Moves)
            {
                if (!move.Available) continue;
                if (threatening && (!line || move.Definition.Power == 0 || gap > move.Definition.Range + attacker.MoveSpeed * Interval))
                    continue;
                value = Math.Max(value, MoveUtility.Evaluate(battle.Accuracy, attacker, defender, move, gap, line,
                    threatEstimate: threatening).Score);
            }
            return value;
        }
    }
}
