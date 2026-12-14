using System.Numerics;

namespace LivingEmerald.Core;

public readonly record struct Box(float X, float Y, float Width, float Height)
{
    public float Right => X + Width;
    public float Bottom => Y + Height;
    public bool IntersectsCircle(Vector2 p, float radius) => Vector2.DistanceSquared(p, Vector2.Clamp(p, new(X, Y), new(Right, Bottom))) < radius * radius;
}

// Geometry is supplied by the world; combat has no arena or tile dependencies.
public sealed class WorldGeometry(Box bounds, IEnumerable<Box>? obstacles = null)
{
    public Box Bounds { get; } = bounds;
    public Box[] Obstacles { get; } = obstacles?.ToArray() ?? [];
    public bool Blocked(Vector2 p, float radius)
    {
        if (p.X - radius < Bounds.X || p.Y - radius < Bounds.Y || p.X + radius > Bounds.Right || p.Y + radius > Bounds.Bottom)
            return true;
        foreach (var obstacle in Obstacles)
            if (obstacle.IntersectsCircle(p, radius)) return true;
        return false;
    }

    public static Vector2 NormalizeMovement(Vector2 direction) => direction.LengthSquared() > 1e-6f ? Vector2.Normalize(direction) : Vector2.Zero;
    public void MoveFighter(Fighter actor, Fighter other, Vector2 direction, float speed, float dt)
    {
        var previous = actor.Position;
        actor.Position = PreviewMovement(actor, other, direction, speed, dt);
        actor.Velocity = (actor.Position - previous) / dt;
        if (actor.Active == null && actor.Velocity.LengthSquared() > 1) actor.Facing = NormalizeMovement(actor.Velocity);
    }

    internal Vector2 PreviewMovement(Fighter actor, Fighter other, Vector2 direction, float speed, float seconds) =>
        Move(actor.Position, actor.ConstrainMovement(NormalizeMovement(direction) * speed * actor.MovementMultiplier * seconds),
            actor.Radius, other.Position, other.Radius);

    public float Clearance(Vector2 p, float radius)
    {
        float space = Math.Min(Math.Min(p.X - Bounds.X, Bounds.Right - p.X), Math.Min(p.Y - Bounds.Y, Bounds.Bottom - p.Y)) - radius;
        foreach (var box in Obstacles)
            space = Math.Min(space, Vector2.Distance(p, Vector2.Clamp(p, new(box.X, box.Y), new(box.Right, box.Bottom))) - radius);
        return space;
    }
    public Vector2 Move(Vector2 position, Vector2 delta, float radius, Vector2 other, float otherRadius)
    {
        // Small steps prevent tunnelling even for dashes. Slide separately along each axis.
        int steps = Math.Max(1, (int)MathF.Ceiling(delta.Length() / 2));
        var step = delta / steps;
        for (int i = 0; i < steps; i++)
        {
            var x = position + new Vector2(step.X, 0);
            if (!Blocked(x, radius) && Vector2.DistanceSquared(x, other) >= MathF.Pow(radius + otherRadius, 2) - .001f) position = x;
            var y = position + new Vector2(0, step.Y);
            if (!Blocked(y, radius) && Vector2.DistanceSquared(y, other) >= MathF.Pow(radius + otherRadius, 2) - .001f) position = y;
        }
        return position;
    }

    public bool ClearLine(Vector2 a, Vector2 b, float radius)
    {
        int steps = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(a, b) / 2));
        for (int i = 0; i <= steps; i++) if (Blocked(Vector2.Lerp(a, b, i / (float)steps), radius)) return false;
        return true;
    }

    public static bool SegmentHitsCircle(Vector2 a, Vector2 b, Vector2 center, float radius) =>
        DistanceSquaredToSegment(a, b, center) <= radius * radius;

    internal static float DistanceSquaredToSegment(Vector2 a, Vector2 b, Vector2 point)
    {
        var delta = b - a;
        float t = delta.LengthSquared() < 1e-8f ? 0 : Math.Clamp(Vector2.Dot(point - a, delta) / delta.LengthSquared(), 0, 1);
        return Vector2.DistanceSquared(a + delta * t, point);
    }
}
