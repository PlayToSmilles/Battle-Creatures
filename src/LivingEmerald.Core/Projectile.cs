using System.Numerics;

namespace LivingEmerald.Core;

public sealed class Projectile(Fighter owner, MoveDefinition move, Vector2 origin, Vector2 direction, Vector2? intendedDirection = null)
{
    public Fighter Owner { get; } = owner;
    public MoveDefinition Move { get; } = move;
    public Vector2 Position { get; internal set; } = origin;
    public Vector2 Direction { get; } = WorldGeometry.NormalizeMovement(direction);
    public Vector2 IntendedDirection { get; } = WorldGeometry.NormalizeMovement(intendedDirection ?? direction);
    public float Distance { get; internal set; }
    public bool Expired { get; internal set; }
}

// Optional presentation metadata; no consumer is required for the simulation to run.
public sealed record CombatEvent(string Kind, Vector2 Position, Element Element, string Text = "",
    string MoveId = "", string SourceId = "", Vector2 Direction = default, string Outcome = "", Projectile? Shot = null,
    int? HpLost = null, string TargetId = "", ImpactSettings? Feedback = null,
    string SourceCombatantId = "", string TargetCombatantId = "", StatChange? Stat = null, float? Effectiveness = null,
    MovePresentation? Presentation = null);
