using System.Numerics;

namespace LivingEmerald.Core;

internal static class AutonomousController
{
    public static void Think(Battle battle, Fighter actor, Fighter target, bool enemy, bool autoSelect, float dt, Random random)
    {
        actor.Velocity = Vector2.Zero;
        if (actor.Defeated || target.Defeated) return;
        if (actor.Active != null)
        {
            if (actor.MovementMultiplier > 0) Reposition(battle, actor, target, enemy, dt);
            return; // No new decisions, dodge or order while committed.
        }
        if (battle.Time < .8f) { actor.State = BrainState.Idle; return; }

        // React only to already visible projectiles, periodically and with imperfect probability.
        // Neither controller reads the other fighter's pending order, move selection or future aim.
        if (actor.ReactionClock <= 0)
        {
            actor.ReactionClock = .32f;
            var threat = battle.Projectiles.FirstOrDefault(p => p.Owner != actor &&
                Vector2.Distance(p.Position, actor.Position) < 64 &&
                WorldGeometry.SegmentHitsCircle(p.Position, p.Position + p.Direction * 55, actor.Position, actor.Radius + p.Move.ProjectileRadius + 3));
            if (threat != null && random.NextDouble() < .38)
            {
                actor.DodgeTime = .28f;
                actor.DodgeDirection = new(-threat.Direction.Y, threat.Direction.X);
                if (random.Next(2) == 0) actor.DodgeDirection *= -1;
            }
        }
        if (actor.DodgeTime > 0)
        {
            actor.DodgeTime -= dt; actor.State = BrainState.Dodging;
            Move(battle, actor, target, actor.DodgeDirection, actor.MoveSpeed * 1.65f, dt); return;
        }

        if (autoSelect && actor.PendingSlot == null && actor.DecisionClock <= 0)
        {
            actor.DecisionClock = 1.05f + (float)random.NextDouble() * .65f;
            var available = Enumerable.Range(0, 4).Where(i => actor.Moves[i].Available).ToArray();
            if (available.Length > 0)
            {
                // Mix ranges and categories; no knowledge of the player's command.
                int chosen = available[random.Next(available.Length)];
                actor.PendingSlot = chosen;
            }
        }
        if (actor.PendingSlot is int slot)
        {
            var move = actor.Moves[slot].Definition;
            if (Battle.InRange(actor, target, move) && battle.World.ClearLine(actor.Position, target.Position, 3))
            { battle.TryStart(actor, target); return; }
            actor.State = BrainState.Approaching;
            Move(battle, actor, target, WorldGeometry.NormalizeMovement(target.Position - actor.Position), actor.MoveSpeed, dt); return;
        }
        Reposition(battle, actor, target, enemy, dt);
    }

    private static void Reposition(Battle battle, Fighter actor, Fighter target, bool enemy, float dt)
    {
        var delta = target.Position - actor.Position;
        float distance = delta.Length();
        var toward = WorldGeometry.NormalizeMovement(delta);
        bool committed = actor.Active != null;
        if (distance > 125)
        {
            if (!committed) actor.State = BrainState.Moving;
            Move(battle, actor, target, toward, actor.MoveSpeed, dt); return;
        }
        // Orbit and maintain space; brief pauses communicate that these are autonomous creatures.
        if (((int)(battle.Time * 1.6f) + (enemy ? 1 : 0)) % 6 == 0)
        { if (!committed) { actor.State = BrainState.Idle; actor.Facing = toward; } return; }
        if (!committed) actor.State = BrainState.Repositioning;
        float sign = enemy ? -1 : 1;
        var tangent = new Vector2(-toward.Y, toward.X) * sign;
        var direction = tangent * .7f + toward * Math.Clamp((distance - 78) / 36, -1.3f, 1.3f);
        Move(battle, actor, target, direction, actor.MoveSpeed * .78f, dt);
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
                actor.EscapeDirection = direction; actor.EscapeTime = .65f; actor.BlockedTime = 0;
                actor.NavigationRecoveries++;
            }
            else if (progress < lookAhead * .3f)
            {
                // Slide locally while waiting to establish a persistent blockage.
                float best = -1;
                var desired = direction;
                foreach (float angle in new[] { 0f, .7854f, -.7854f, 1.5708f, -1.5708f })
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
