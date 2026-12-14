using System.Numerics;

namespace LivingEmerald.Core;

internal readonly record struct ObservedThreat(string Move, Vector2 Start, Vector2 End, float Delay, float Travel, float Radius,
    float ContactSeconds)
{
    public float Duration => Delay + Travel;

    internal float Clearance(Vector2 origin, Vector2 destination, float moveSeconds)
    {
        var start = Start - PositionAt(Delay);
        var end = End - PositionAt(Duration);
        if (moveSeconds <= Delay || moveSeconds >= Duration)
            return WorldGeometry.DistanceSquaredToSegment(start, end, Vector2.Zero);

        var corner = Vector2.Lerp(Start, End, (moveSeconds - Delay) / Travel) - destination;
        return Math.Min(WorldGeometry.DistanceSquaredToSegment(start, corner, Vector2.Zero),
            WorldGeometry.DistanceSquaredToSegment(corner, end, Vector2.Zero));

        Vector2 PositionAt(float time) => Vector2.Lerp(origin, destination, Math.Min(1, time / moveSeconds));
    }
}

internal static class ThreatAssessment
{
    internal const float ReactionInterval = .32f;

    internal static ObservedThreat? Find(Battle battle, Fighter actor, Fighter target)
    {
        ObservedThreat? threat = null;
        foreach (var shot in battle.Projectiles)
        {
            if (shot.Expired || shot.Owner != target || shot.Direction == Vector2.Zero) continue;
            if (shot.Move.Power == 0 ? shot.Move.Debuff == null :
                ElementEffectiveness.Against(shot.Move.Element, actor.Element, actor.SecondaryElement) == 0) continue;
            float travel = Math.Min(shot.Move.Range - shot.Distance, shot.Move.ProjectileSpeed * ReactionInterval);
            if (travel <= 0) continue;
            var end = shot.Position + shot.Direction * travel;
            if (battle.FirstProjectileContact(shot, end, actor) is not { Blocked: false } contact) continue;
            end = battle.FirstProjectileContact(shot, end, null)?.Point ?? end;
            float arrival = Vector2.Distance(shot.Position, contact.Point) / shot.Move.ProjectileSpeed;
            if (threat is { } earlier && earlier.ContactSeconds <= arrival) continue;
            threat = new(shot.Move.Id, shot.Position, end, 0, Vector2.Distance(shot.Position, end) / shot.Move.ProjectileSpeed,
                actor.Radius + shot.Move.ProjectileRadius, arrival);
        }

        if (VisibleDash(battle, actor, target) is { } dash && (threat == null || dash.ContactSeconds < threat.Value.ContactSeconds))
            threat = dash;
        return threat;
    }

    private static ObservedThreat? VisibleDash(Battle battle, Fighter actor, Fighter target)
    {
        if (target.State is not (BrainState.Preparing or BrainState.Executing) || target.Contacted || target.Aim == Vector2.Zero ||
            target.Active?.Definition is not { Category: MoveCategory.PhysicalDash } move || Damage.Calculate(target, actor, move) <= 0)
            return null;
        var clip = target.Animations[move.Animation];
        var (start, end) = Battle.DashWindow(clip);
        float phase = target.State == BrainState.Executing ? target.PhaseTime : 0;
        float windup = target.State == BrainState.Preparing ? Math.Max(0, move.Windup - target.PhaseTime) : 0;
        float delay = windup + Math.Max(0, start - phase);
        float travel = Math.Min(ReactionInterval - delay, Math.Min(end, move.ExecutionDuration(clip)) - Math.Max(start, phase));
        if (travel <= 0 || windup + (float)clip.HitTime - phase > ReactionInterval) return null;

        var destination = target.Position + target.Aim * (Battle.DashSpeed * travel);
        float radius = target.Radius + actor.Radius + Battle.DashContactTolerance;
        if (!WorldGeometry.SegmentHitsCircle(target.Position, destination, actor.Position, radius)) return null;
        float distance = Math.Max(0, Vector2.Dot(actor.Position - target.Position, target.Aim) - radius);
        if (!battle.World.ClearLine(target.Position, target.Position + target.Aim * distance, target.Radius)) return null;
        float arrival = Math.Max(delay + distance / Battle.DashSpeed, windup + (float)clip.HitTime - phase);
        return new(move.Id, target.Position, destination, delay, travel, radius, arrival);
    }

    internal static (TacticalMove Move, bool Safe) Evade(Battle battle, Fighter actor, Fighter target,
        ObservedThreat threat, float speed, float seconds, bool enemy)
    {
        var forward = WorldGeometry.NormalizeMovement(threat.End - threat.Start);
        var side = new Vector2(-forward.Y, forward.X) * (enemy ? -1 : 1);
        var away = WorldGeometry.NormalizeMovement(actor.Position - target.Position);
        var origin = actor.Position;
        float best = threat.Clearance(origin, origin, seconds);
        var plan = new TacticalMove(AiPositionKind.Hold, AiPositionReason.Threat, Vector2.Zero, origin);
        Span<Vector2> directions = [side, -side, forward + side, forward - side, away, forward];
        foreach (var option in directions)
        {
            var direction = WorldGeometry.NormalizeMovement(option);
            var destination = battle.World.PreviewMovement(actor, target, direction, speed, seconds);
            if (Vector2.DistanceSquared(origin, destination) < 1) continue;
            float clearance = threat.Clearance(origin, destination, seconds);
            if (clearance <= best + .001f) continue;
            best = clearance;
            plan = new(Vector2.Dot(direction, away) > .7f ? AiPositionKind.Retreat : AiPositionKind.Circle,
                AiPositionReason.Threat, direction, destination);
        }
        return (plan, best > threat.Radius * threat.Radius);
    }
}
