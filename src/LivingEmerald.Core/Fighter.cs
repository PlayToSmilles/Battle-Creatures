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
    public BehaviorProfile Profile { get; }
    internal BehaviorPreferences Preferences { get; }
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
    public Element? SecondaryElement => Species.SecondaryElement;
    public BrainState State { get; internal set; }
    public MoveSlot[] Moves { get; }
    public int? PendingSlot { get; internal set; }
    internal bool AutomaticOrder { get; set; }
    public MoveSlot? Active { get; internal set; }
    public float PhaseTime { get; internal set; }
    public float HurtTime { get; internal set; }
    public float DefeatedTime { get; internal set; }
    public float DodgeRemaining { get; internal set; }
    public float DodgeCooldown { get; private set; }
    public Vector2 DodgeDirection { get; private set; }
    public bool IsDodging => DodgeRemaining > 0;
    public float ManualDodgeRemaining => DodgeRemaining;
    public float ManualDodgeCooldown => DodgeCooldown;
    public Vector2 ManualDodgeDirection => DodgeDirection;
    public bool IsManualDodging => IsDodging;
    public float ReactionClock { get; internal set; }
    public float DecisionClock { get; internal set; } = 1.4f;
    public AiDecision? LastAiDecision { get; internal set; }
    public AiPositionDecision? LastAiPosition { get; internal set; }
    internal TacticalMove PositionPlan { get; set; }
    internal float PositionUntil { get; set; }
    internal float DefendUntil { get; set; }
    internal float BlockedTime { get; set; }
    public float EscapeTime { get; internal set; }
    internal Vector2 EscapeDirection { get; set; }
    public int NavigationRecoveries { get; internal set; }
    public Vector2 Aim { get; internal set; }
    public Vector2 IntendedAim { get; internal set; }
    public Vector2 CastOrigin { get; internal set; }
    public bool Released { get; internal set; }
    public bool Contacted { get; internal set; }
    public Dictionary<string, AnimationClip> Animations { get; }
    private readonly List<StatEffect> effects = [];
    public IReadOnlyList<StatEffect> Effects { get; }
    public bool Defeated => HP == 0;
    public float MoveSpeed => Effective(AttributeKind.Speed);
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
        CancelDodge();
        KnockbackDirection = WorldGeometry.NormalizeMovement(direction);
        knockbackDistance = Math.Clamp(distance, 0, 24);
        knockbackElapsed = 0; KnockbackRemaining = KnockbackDuration;
    }
    internal void ClearPush() { KnockbackRemaining = 0; KnockbackDirection = Vector2.Zero; }
    internal void BeginDodge(Vector2 direction)
    {
        DodgeDirection = direction;
        DodgeRemaining = ManualDodgeSettings.Duration;
        DodgeCooldown = ManualDodgeSettings.Cooldown;
        Facing = direction; Velocity = Vector2.Zero; State = BrainState.Dodging;
    }
    internal void CancelDodge()
    {
        if (!IsDodging) return;
        DodgeRemaining = 0;
        Velocity = Vector2.Zero;
        if (!Defeated) State = BrainState.Idle;
    }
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
        IReadOnlyDictionary<string, MoveDefinition> moves, Dictionary<string, AnimationClip> animations,
        BehaviorProfile profile = BehaviorProfile.Balanced, BalanceTrial balanceTrial = BalanceTrial.None)
    {
        CombatantId = combatantId; Species = species; Position = position; Facing = facing; HP = MaxHP;
        Profile = profile; Preferences = BehaviorPreferences.For(profile, balanceTrial);
        Effects = effects.AsReadOnly();
        Moves = species.MoveIds.Select(id => new MoveSlot(moves[id])).ToArray();
        if (Moves.Length != 4) throw new ArgumentException("Exactly four slots required");
        Animations = animations;
    }

    public float BaseAttribute(AttributeKind kind) => kind switch
    {
        AttributeKind.Attack => Attack, AttributeKind.Defense => Defense, AttributeKind.Speed => Speed,
        AttributeKind.SpecialAttack => SpecialAttack, AttributeKind.SpecialDefense => SpecialDefense,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
    public int Stage(AttributeKind kind) => FindEffect(kind)?.Stage ?? 0;
    public float EffectRemaining(AttributeKind kind) => FindEffect(kind)?.Remaining ?? 0;
    public float Multiplier(AttributeKind kind) => StatEffect.Factor(Stage(kind));
    public float Effective(AttributeKind kind) => EffectiveAtStage(kind, Stage(kind));
    internal float EffectiveAtStage(AttributeKind kind, int stage) => BaseAttribute(kind) * StatEffect.Factor(stage);
    private StatEffect? FindEffect(AttributeKind kind)
    {
        foreach (var effect in effects)
            if (effect.Kind == kind) return effect;
        return null;
    }
    public StatChange ApplyEffect(AttributeKind kind, int delta, float duration)
    {
        if (!StatEffect.IsValidChange(kind, delta, duration))
            throw new ArgumentOutOfRangeException(nameof(delta), "Atributo, delta e duracao invalidos.");
        int before = Stage(kind), after = StatEffect.StageAfter(before, delta);
        float remaining = StatEffect.RemainingAfter(after, EffectRemaining(kind), duration);
        effects.RemoveAll(e => e.Kind == kind);
        if (after != 0) effects.Add(new(kind, after, remaining));
        return new(kind, before, after, remaining, after == 0 ? StatChangeKind.Neutralized :
            before == after ? StatChangeKind.Renewed : StatChangeKind.Changed);
    }
    public void TakeDamage(int damage)
    {
        HP = Math.Clamp(HP - Math.Max(0, damage), 0, MaxHP);
        HurtTime = .28f;
        if (Defeated) { CancelDodge(); State = BrainState.Defeated; Active = null; PendingSlot = null; AutomaticOrder = false; Velocity = Vector2.Zero; }
    }
    internal void Tick(float dt, List<CombatEvent>? events = null)
    {
        DodgeCooldown = Math.Max(0, DodgeCooldown - dt);
        if (DodgeCooldown < 1e-6f) DodgeCooldown = 0;
        foreach (var slot in Moves) slot.Cooldown = Math.Max(0, slot.Cooldown - dt);
        for (int i = effects.Count - 1; i >= 0; i--)
        {
            effects[i] = effects[i] with { Remaining = Math.Max(0, effects[i].Remaining - dt) };
            if (effects[i].Remaining <= 1e-6f)
            {
                var expired = effects[i]; effects.RemoveAt(i);
                var change = new StatChange(expired.Kind, expired.Stage, 0, 0, StatChangeKind.Expired);
                events?.Add(new("stat", Position, Element.Normal, change.Caption, TargetId: SpeciesId,
                    SourceCombatantId: CombatantId, TargetCombatantId: CombatantId, Stat: change));
            }
        }
        HurtTime = Math.Max(0, HurtTime - dt);
        if (Defeated) DefeatedTime += dt;
        ReactionClock -= dt; DecisionClock -= dt;
    }
}

public sealed record StatEffect(AttributeKind Kind, int Stage, float Remaining)
{
    public const int MinStage = -2, MaxStage = 2;
    internal static int StageAfter(int before, int delta) => Math.Clamp(before + delta, MinStage, MaxStage);
    internal static float RemainingAfter(int stage, float remaining, float duration) => stage == 0 ? 0 : Math.Max(remaining, duration);
    public static bool IsValidChange(AttributeKind kind, int delta, float duration) => Enum.IsDefined(kind) &&
        delta != 0 && delta >= MinStage && delta <= MaxStage && float.IsFinite(duration) && duration > 0;
    public static float Factor(int stage) => stage switch
    {
        -2 => .5f, -1 => 2f / 3, 0 => 1, 1 => 1.5f, 2 => 2,
        _ => throw new ArgumentOutOfRangeException(nameof(stage))
    };
    public static string Label(AttributeKind kind) => kind switch
    {
        AttributeKind.Attack => "ATK", AttributeKind.Defense => "DEF", AttributeKind.Speed => "SPD",
        AttributeKind.SpecialAttack => "SPA", AttributeKind.SpecialDefense => "SDF", AttributeKind.Accuracy => "ACC",
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
}
public enum StatChangeKind { Changed, Renewed, Neutralized, Expired }
public sealed record StatChange(AttributeKind Attribute, int Before, int Stage, float Remaining, StatChangeKind Kind)
{
    public string Caption => StatEffect.Label(Attribute) + (Kind switch
    {
        StatChangeKind.Expired => " FIM", StatChangeKind.Neutralized => " 0",
        _ => (Stage > 0 ? "+" : "") + Stage + (Kind == StatChangeKind.Renewed ? " RENOVA" : "")
    });
}
