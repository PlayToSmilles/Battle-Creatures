using System.Numerics;

namespace LivingEmerald.Core;

internal static class AutonomousController
{
    internal const float EscapeDuration = .65f;

    public static void Think(Battle battle, Fighter actor, Fighter target, bool enemy, bool autoSelect, float dt, Random random)
    {
        actor.Velocity = Vector2.Zero;
        if (actor.Defeated || target.Defeated) return;
        if (actor.IsDodging) { battle.AdvanceDodge(actor, target, dt); return; }
        if (actor.Active != null)
        {
            if (actor.MovementMultiplier > 0 && battle.Time < actor.PositionUntil && actor.PositionPlan.Direction != Vector2.Zero)
                Move(battle, actor, target, actor.PositionPlan.Direction, actor.MoveSpeed, dt);
            return;
        }
        if (battle.Time < .8f) { actor.State = BrainState.Idle; return; }

        bool observedThreat = false;
        if (actor.ReactionClock <= 0)
        {
            actor.ReactionClock = ThreatAssessment.ReactionInterval;
            if (ThreatAssessment.Find(battle, actor, target) is { } threat)
            {
                observedThreat = true;
                var (walk, safeWalk) = ThreatAssessment.Evade(battle, actor, target, threat, actor.MoveSpeed, threat.Duration, enemy);
                var reason = AiDefenseReason.WalkingSuffices;
                if (!safeWalk)
                {
                    if (!battle.CanDodge(actor, autonomous: true)) reason = AiDefenseReason.DodgeUnavailable;
                    else
                    {
                        var (dodge, safeDodge) = ThreatAssessment.Evade(battle, actor, target, threat, ManualDodgeSettings.Speed,
                            ManualDodgeSettings.Duration, enemy);
                        if (!safeDodge) reason = AiDefenseReason.NoSafeDodge;
                        else if (random.NextDouble() >= .38) reason = AiDefenseReason.ReactionMissed;
                        else if (battle.TryDodge(actor, dodge.Direction, autonomous: true))
                        {
                            actor.PositionUntil = actor.DefendUntil = 0;
                            actor.EscapeTime = actor.BlockedTime = 0;
                            Capture(battle, actor, dodge with { Kind = AiPositionKind.Dodge }, threat, AiDefenseReason.Dodge);
                            battle.AdvanceDodge(actor, target, dt);
                            return;
                        }
                    }
                }
                if (walk.Direction != Vector2.Zero)
                {
                    actor.PositionPlan = walk;
                    actor.DefendUntil = battle.Time + threat.Duration;
                    actor.PositionUntil = 0;
                    actor.EscapeTime = actor.BlockedTime = 0;
                }
                Capture(battle, actor, walk, threat, reason);
            }
        }
        if (battle.Time < actor.DefendUntil)
        {
            actor.State = BrainState.Repositioning;
            battle.World.MoveFighter(actor, target, actor.PositionPlan.Direction, actor.MoveSpeed, dt);
            return;
        }
        if (actor.DefendUntil > 0)
        {
            actor.DefendUntil = 0;
            actor.PositionPlan = default;
        }

        bool selectedNow = autoSelect && (actor.PendingSlot == null || actor.AutomaticOrder) && actor.DecisionClock <= 0;
        if (selectedNow)
        {
            actor.DecisionClock = 1.05f + (float)random.NextDouble() * .65f;
            SelectOrder(battle, actor, target);
        }
        if (actor.PendingSlot is int slot)
        {
            var move = actor.Moves[slot].Definition;
            if (Battle.InRange(actor, target, move) && battle.HasTargetLine(actor, target))
            {
                // Refresh an automatic order at the transition from approach to commitment.
                if (!selectedNow && actor.AutomaticOrder) SelectOrder(battle, actor, target);
                if (actor.PendingSlot is int ready && Battle.InRange(actor, target, actor.Moves[ready].Definition))
                { battle.TryStart(actor, target); return; }
            }
        }
        if (battle.Time >= actor.PositionUntil)
        {
            actor.PositionPlan = TacticalPosition.Choose(battle, actor, target, enemy);
            actor.PositionUntil = battle.Time + TacticalPosition.Interval;
            if (!observedThreat) Capture(battle, actor, actor.PositionPlan);
        }
        if (actor.PositionPlan.Direction == Vector2.Zero)
        {
            actor.State = BrainState.Idle;
            actor.EscapeTime = actor.BlockedTime = 0;
            actor.Facing = WorldGeometry.NormalizeMovement(target.Position - actor.Position);
            return;
        }
        actor.State = actor.PendingSlot.HasValue ? BrainState.Approaching :
            actor.PositionPlan.Kind == AiPositionKind.Approach ? BrainState.Moving : BrainState.Repositioning;
        Move(battle, actor, target, actor.PositionPlan.Direction, actor.MoveSpeed, dt);
    }

    private static void SelectOrder(Battle battle, Fighter actor, Fighter target)
    {
        int? previous = actor.PendingSlot;
        actor.PendingSlot = MoveUtility.Select(battle, actor, target, previous);
        actor.AutomaticOrder = actor.PendingSlot.HasValue;
        if (actor.PendingSlot != previous) actor.PositionUntil = 0;
    }

    private static void Capture(Battle battle, Fighter actor, TacticalMove move, ObservedThreat? threat = null,
        AiDefenseReason defense = AiDefenseReason.None)
    {
        if (battle.CaptureAiDecisions)
            actor.LastAiPosition = new(move.Kind, move.Reason, move.Direction, move.Goal, threat?.Move, threat?.ContactSeconds, defense,
                actor.Preferences.ExposureCost);
    }

    private static void CaptureDetour(Battle battle, Fighter actor, Fighter target, Vector2 direction, float speed)
    {
        if (battle.CaptureAiDecisions && actor.Active == null)
        {
            var goal = battle.World.PreviewMovement(actor, target, direction, speed, actor.EscapeTime);
            Capture(battle, actor, new(AiPositionKind.Detour, AiPositionReason.Obstacle, direction, goal));
        }
    }

    internal static void Move(Battle battle, Fighter actor, Fighter target, Vector2 direction, float speed, float dt)
    {
        direction = WorldGeometry.NormalizeMovement(direction);
        if (actor.EscapeTime > 0)
        {
            actor.EscapeTime = Math.Max(0, actor.EscapeTime - dt);
            direction = actor.EscapeDirection;
        }
        else
        {
            const float lookAhead = 18;
            var probe = battle.World.Move(actor.Position, direction * lookAhead, actor.Radius, target.Position, target.Radius);
            float progress = Vector2.Dot(probe - actor.Position, direction);
            actor.BlockedTime = progress < lookAhead * .65f ? actor.BlockedTime + dt : Math.Max(0, actor.BlockedTime - dt * 2);
            if (actor.BlockedTime >= .18f)
            {
                direction = FindSpace(battle, actor, target, direction);
                actor.EscapeDirection = direction; actor.EscapeTime = EscapeDuration; actor.BlockedTime = 0;
                actor.NavigationRecoveries++;
                CaptureDetour(battle, actor, target, direction, speed);
            }
            else if (progress < lookAhead * .3f)
            {
                // Slide locally while waiting to establish a persistent blockage.
                float best = -1;
                var desired = direction;
                ReadOnlySpan<float> angles = [0f, .7854f, -.7854f, 1.5708f, -1.5708f];
                foreach (float angle in angles)
                {
                    var candidateDirection = Vector2.Transform(desired, Matrix3x2.CreateRotation(angle));
                    var end = battle.World.Move(actor.Position, candidateDirection * speed * dt, actor.Radius, target.Position, target.Radius);
                    float score = Vector2.DistanceSquared(end, actor.Position);
                    if (score > best) { best = score; direction = candidateDirection; }
                }
            }
        }
        battle.World.MoveFighter(actor, target, direction, speed, dt);
    }

    private static Vector2 FindSpace(Battle battle, Fighter actor, Fighter target, Vector2 desired)
    {
        var result = desired;
        float best = float.NegativeInfinity;
        for (int i = 0; i < 8; i++)
        {
            var direction = new Vector2(MathF.Cos(i * MathF.PI / 4), MathF.Sin(i * MathF.PI / 4));
            var end = battle.World.Move(actor.Position, direction * 32, actor.Radius, target.Position, target.Radius);
            float distance = Vector2.Distance(actor.Position, end);
            float clearance = Math.Min(battle.World.Clearance(end, actor.Radius), Vector2.Distance(end, target.Position) - actor.Radius - target.Radius);
            float score = distance + Math.Min(24, clearance) * 1.5f + Vector2.Dot(direction, desired) * 4;
            if (score > best) { best = score; result = direction; }
        }
        return result;
    }
}
