using System.Numerics;

namespace LivingEmerald.Core;

public sealed class MoveSlot(MoveDefinition definition)
{
    public MoveDefinition Definition { get; } = definition;
    public int PP { get; internal set; } = definition.PP;
    public float Cooldown { get; internal set; }
    public bool Available => PP > 0 && Cooldown <= 0;
}

public sealed class Fighter
{
    public SpeciesDefinition Species { get; }
    public string CombatantId { get; }
    public string Name => Species.Name;
    public string SpeciesId => Species.Id;
    public Vector2 Position { get; set; }
    public Vector2 Velocity { get; internal set; }
    public Vector2 Facing { get; internal set; }
    public int Direction => ((int)MathF.Round(MathF.Atan2(-Facing.Y, Facing.X) / (MathF.PI / 4)) + 10) % 8;
    public float Radius => Species.Radius;
    public int MaxHP => Species.MaxHP;
    public int HP { get; private set; }
    public float Attack => Species.Attack;
    public float Defense => Species.Defense;
    public float SpecialAttack => Species.SpecialAttack;
    public float SpecialDefense => Species.SpecialDefense;
    public float Speed => Species.Speed;
    public Element Element => Species.Element;
    public BrainState State { get; internal set; }
    public MoveSlot[] Moves { get; }
    public int? PendingSlot { get; internal set; }
    public MoveSlot? Active { get; internal set; }
    public float PhaseTime { get; internal set; }
    public float HurtTime { get; internal set; }
    public float DefeatedTime { get; internal set; }
    public float DodgeTime { get; internal set; }
    public Vector2 DodgeDirection { get; internal set; }
    public float ReactionClock { get; internal set; }
    public float DecisionClock { get; internal set; } = 1.4f;
    internal float BlockedTime { get; set; }
    public float EscapeTime { get; internal set; }
    internal Vector2 EscapeDirection { get; set; }
    public int NavigationRecoveries { get; internal set; }
    public Vector2 Aim { get; internal set; }
    public Vector2 CastOrigin { get; internal set; }
    public bool Released { get; internal set; }
    public bool Contacted { get; internal set; }
    public Dictionary<string, AnimationClip> Animations { get; }
    public List<StatEffect> Effects { get; } = [];
    public bool Defeated => HP == 0;
    public float MoveSpeed => Speed * Multiplier(AttributeKind.Speed);
    public float MovementMultiplier => Active == null ? 1 : State switch
    {
        BrainState.Preparing => Active.Definition.Movement?.Preparation ?? 0,
        BrainState.Executing => Active.Definition.Category == MoveCategory.PhysicalDash ? 0 : Active.Definition.Movement?.Execution ?? 0,
        BrainState.Recovering => Active.Definition.Movement?.Recovery ?? 0,
        _ => 0
    };
    public Vector2 KnockbackDirection { get; private set; }
    public float KnockbackRemaining { get; private set; }
    private float knockbackDistance, knockbackElapsed;
    public const float KnockbackDuration = .14f;

    internal void Push(Vector2 direction, float distance)
    {
        if (Defeated || distance <= 0) return;
        KnockbackDirection = WorldGeometry.NormalizeMovement(direction);
        knockbackDistance = Math.Clamp(distance, 0, 24);
        knockbackElapsed = 0; KnockbackRemaining = KnockbackDuration;
    }
    internal void ClearPush() { KnockbackRemaining = 0; KnockbackDirection = Vector2.Zero; }
    // Keep strafing/forward motion available; opposing voluntary motion cannot erase an impulse.
    internal Vector2 ConstrainMovement(Vector2 delta) => KnockbackRemaining > 0
        ? delta - KnockbackDirection * Math.Min(0, Vector2.Dot(delta, KnockbackDirection)) : delta;
    internal void MovePush(WorldGeometry world, Fighter other, float dt)
    {
        if (KnockbackRemaining <= 0 || Defeated) return;
        float from = knockbackElapsed / KnockbackDuration;
        knockbackElapsed = Math.Min(KnockbackDuration, knockbackElapsed + dt);
        float to = knockbackElapsed / KnockbackDuration;
        float distance = knockbackDistance * ((1 - from) * (1 - from) - (1 - to) * (1 - to));
        Position = world.Move(Position, KnockbackDirection * distance, Radius, other.Position, other.Radius);
        KnockbackRemaining = Math.Max(0, KnockbackDuration - knockbackElapsed);
    }

    public Fighter(string combatantId, SpeciesDefinition species, Vector2 position, Vector2 facing,
        IReadOnlyDictionary<string, MoveDefinition> moves, Dictionary<string, AnimationClip> animations)
    {
        CombatantId = combatantId; Species = species; Position = position; Facing = facing; HP = MaxHP;
        Moves = species.MoveIds.Select(id => new MoveSlot(moves[id])).ToArray();
        if (Moves.Length != 4) throw new ArgumentException("Exactly four slots required");
        Animations = animations;
    }

    public float Multiplier(AttributeKind kind) => Effects.Where(e => e.Kind == kind).Select(e => e.Multiplier).DefaultIfEmpty(1).Min();
    public void ApplyEffect(AttributeKind kind, float multiplier, float duration)
    {
        Effects.RemoveAll(e => e.Kind == kind);
        Effects.Add(new(kind, multiplier, duration));
    }
    public void TakeDamage(int damage)
    {
        HP = Math.Clamp(HP - Math.Max(0, damage), 0, MaxHP);
        HurtTime = .28f;
        if (Defeated) { State = BrainState.Defeated; Active = null; PendingSlot = null; Velocity = Vector2.Zero; }
    }
    internal void Tick(float dt)
    {
        foreach (var slot in Moves) slot.Cooldown = Math.Max(0, slot.Cooldown - dt);
        for (int i = Effects.Count - 1; i >= 0; i--)
        {
            Effects[i] = Effects[i] with { Remaining = Effects[i].Remaining - dt };
            if (Effects[i].Remaining <= 0) Effects.RemoveAt(i);
        }
        HurtTime = Math.Max(0, HurtTime - dt);
        if (Defeated) DefeatedTime += dt;
        ReactionClock -= dt; DecisionClock -= dt;
    }
}

public sealed record StatEffect(AttributeKind Kind, float Multiplier, float Remaining);
