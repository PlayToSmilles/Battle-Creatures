using System.Text.Json;
using System.Text.Json.Serialization;

namespace LivingEmerald.Core;

public enum Element
{
    Normal, Water, Ground, Fire, Electric, Grass, Ice, Fighting, Poison,
    Flying, Psychic, Bug, Rock, Ghost, Dragon, Dark, Steel, Fairy
}
public enum MoveCategory { PhysicalDash, Projectile, Attribute }
public enum DamageCategory { Physical, Special, Status }
public enum AttributeKind { Attack, Defense, Speed, SpecialAttack, SpecialDefense, Accuracy }
public enum BrainState { Idle, Moving, Approaching, Repositioning, Preparing, Executing, Recovering, Dodging, Defeated }

// Shared directional dodge, independent of species speed.
public static class ManualDodgeSettings
{
    public const float Distance = 22;
    public const float Duration = .16f;
    public const float Cooldown = .8f;
    public const float Speed = Distance / Duration;
}

public sealed record MoveDefinition(string Id, string Name, Element Element, int Power, float Range,
    float Windup, float Execution, float Recovery, float Cooldown, int PP, MoveCategory Category,
    string Animation, float ProjectileSpeed = 0, float ProjectileRadius = 0,
    AttributeKind? Debuff = null, float DebuffDuration = 0, int StageDelta = 0,
    ImpactSettings? Impact = null, MovementSettings? Movement = null,
    DamageCategory DamageCategory = (DamageCategory)(-1), float DebuffChance = 100, MovePresentation? Presentation = null)
{
    public float ExecutionDuration(AnimationClip clip) => Math.Max(Execution, (float)clip.Duration);
}

// Passive presentation references only. No simulation rule selects or interprets a style.
public sealed record MovePresentation(string VisualStyle, string SoundSet);

public sealed record MovementSettings(float Preparation = 0, float Execution = 0, float Recovery = 0);

public sealed record ImpactSettings(float Knockback = 0, float HitstopMs = 0, float FlashMs = 0, float Shake = 0)
{
    // Round to the nearest 60 Hz update: 17/33/50 ms become 1/2/3 frames.
    [JsonIgnore]
    public float HitstopSeconds => MathF.Round(HitstopMs * .06f) / 60;
}

public sealed record ProjectileAccuracySettings(
    [property: JsonRequired] float MinusOneDegrees, [property: JsonRequired] float MinusTwoDegrees)
{
    public static ProjectileAccuracySettings Default { get; } = new(10, 20);

    public float HalfAngleDegrees(int stage) => stage switch
    {
        -1 => MinusOneDegrees,
        -2 => MinusTwoDegrees,
        _ => 0
    };

    public float HalfAngleRadians(int stage) => HalfAngleDegrees(stage) * (MathF.PI / 180);

    public ProjectileAccuracySettings Validate()
    {
        if (!float.IsFinite(MinusOneDegrees) || !float.IsFinite(MinusTwoDegrees) ||
            MinusOneDegrees < 0 || MinusTwoDegrees < MinusOneDegrees || MinusTwoDegrees > 90)
            throw new InvalidDataException("Precisao: use 0 a 90 graus, com -2 maior ou igual a -1.");
        return this;
    }
}

public sealed record MoveProfile(Dictionary<string, MoveDefinition> Moves, ProjectileAccuracySettings Accuracy);

public static class MoveData
{
    public const float MaxProjectileSpeed = 720;
    internal static readonly JsonSerializerOptions CatalogJson = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    public static bool IsValidProjectileSpeed(float speed) =>
        float.IsFinite(speed) && speed > 0 && speed <= MaxProjectileSpeed;

    public static Dictionary<string, MoveDefinition> Load(string path) => LoadProfile(path).Moves;

    public static MoveProfile LoadProfile(string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var entries = document.RootElement;
        var accuracy = ProjectileAccuracySettings.Default;
        if (entries.ValueKind == JsonValueKind.Object)
        {
            var profile = entries.Deserialize<SerializedMoveProfile>(CatalogJson)
                ?? throw new InvalidDataException("Perfil de golpes vazio.");
            accuracy = profile.Accuracy?.Validate() ?? throw new InvalidDataException("Perfil sem os angulos de precisao.");
            entries = profile.Moves;
        }
        if (entries.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("Use um catalogo de golpes em lista.");
        foreach (var entry in entries.EnumerateArray())
            if (entry.ValueKind == JsonValueKind.Object && entry.EnumerateObject().Any(p =>
                p.Name.Equals("debuffMultiplier", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("Perfil antigo com multiplicador. Preserve o arquivo e exporte um novo.");
        var moves = entries.Deserialize<MoveDefinition[]>(CatalogJson)
            ?? throw new InvalidDataException("Missing move catalog");
        return new(ValidateCatalog(moves), accuracy);
    }

    private sealed record SerializedMoveProfile(ProjectileAccuracySettings? Accuracy, JsonElement Moves);

    public static void Write(Stream destination, IEnumerable<MoveDefinition> moves) =>
        JsonSerializer.Serialize(destination, moves, CatalogJson);

    public static void WriteProfile(Stream destination, IEnumerable<MoveDefinition> moves, ProjectileAccuracySettings accuracy) =>
        JsonSerializer.Serialize(destination, new { Accuracy = accuracy, Moves = moves }, CatalogJson);

    public static Dictionary<string, MoveDefinition> ValidateCatalog(IEnumerable<MoveDefinition> moves)
    {
        var catalog = new Dictionary<string, MoveDefinition>();
        foreach (var m in moves)
        {
            if (m is null || string.IsNullOrWhiteSpace(m.Id) || !catalog.TryAdd(m.Id, m))
                throw new InvalidDataException("ID de golpe ausente ou duplicado.");
            if (!Enum.IsDefined(m.DamageCategory))
                throw new InvalidDataException("Categoria de dano ausente/invalida. Atualize o perfil antigo.");
            if (m.Presentation is not { } presentation || string.IsNullOrWhiteSpace(presentation.VisualStyle) ||
                string.IsNullOrWhiteSpace(presentation.SoundSet))
                throw new InvalidDataException("Perfil sem associacao audiovisual. Preserve o arquivo antigo e exporte um novo catalogo.");
            if (!Enum.IsDefined(m.Category) || !Enum.IsDefined(m.Element))
                throw new InvalidDataException($"{m.Name}: tipo, execucao ou atributo invalido.");
            if (m.DamageCategory == DamageCategory.Status && m.Power != 0 ||
                m.DamageCategory != DamageCategory.Status && (m.Power == 0 || m.Category == MoveCategory.Attribute))
                throw new InvalidDataException($"{m.Name}: Status tem potencia 0; dano exige potencia e execucao ofensiva.");
            if (m.Category == MoveCategory.Projectile && !IsValidProjectileSpeed(m.ProjectileSpeed))
                throw new InvalidDataException($"{m.Name}: velocidade acima de 0 ate {MaxProjectileSpeed}.");
            if (m.Power is < 0 or > 10_000 || m.PP <= 0 || !Positive(m.Range) || !Positive(m.Cooldown))
                throw new InvalidDataException($"{m.Name}: potencia de 0 a 10000. Alcance, PP e recarga positivos.");
            if (!Nonnegative(m.Windup) || !Positive(m.Execution) || !Nonnegative(m.Recovery))
                throw new InvalidDataException($"{m.Name}: preparo e recuperacao a partir de 0. Execucao positiva.");
            if (m.Category == MoveCategory.Projectile && !Positive(m.ProjectileRadius))
                throw new InvalidDataException($"{m.Name}: raio do projetil deve ser positivo.");
            if (m.Movement is { } movement && (!float.IsFinite(movement.Preparation + movement.Execution + movement.Recovery) ||
                    movement.Preparation is < 0 or > 1 || movement.Execution is < 0 or > 1 || movement.Recovery is < 0 or > 1 ||
                    (m.Category == MoveCategory.PhysicalDash && movement.Execution != 0)))
                throw new InvalidDataException($"{m.Name}: movimento de 0 a 1, execucao da investida em 0.");
            if (m.Impact is { } impact && (!float.IsFinite(impact.Knockback + impact.HitstopMs + impact.FlashMs + impact.Shake) ||
                    impact.Knockback is < 0 or > 24 || impact.HitstopMs is < 0 or > 100 || impact.FlashMs is < 0 or > 200 || impact.Shake is < 0 or > 3))
                throw new InvalidDataException($"{m.Name}: impacto fora dos limites 24 / 100 / 200 / 3.");
            if (m.Debuff is {} attribute ? !StatEffect.IsValidChange(attribute, m.StageDelta, m.DebuffDuration) :
                m.StageDelta != 0 || m.DebuffDuration != 0)
                throw new InvalidDataException($"{m.Name}: efeito exige atributo, delta -2/-1/+1/+2 e duracao positiva.");
            if (!float.IsFinite(m.DebuffChance) || m.DebuffChance is < 0 or > 100)
                throw new InvalidDataException($"{m.Name}: chance de efeito de 0 a 100.");
            if ((m.Debuff == null || m.DamageCategory == DamageCategory.Status) && m.DebuffChance != 100)
                throw new InvalidDataException($"{m.Name}: chance variavel exige efeito de golpe ofensivo.");
        }
        return catalog;
    }

    private static bool Positive(float value) => float.IsFinite(value) && value > 0;
    private static bool Nonnegative(float value) => float.IsFinite(value) && value >= 0;
}

public static class Damage
{
    public static int Calculate(Fighter attacker, Fighter defender, MoveDefinition move) =>
        Calculate(attacker, defender, move, out _);

    internal static int Calculate(Fighter attacker, Fighter defender, MoveDefinition move, out float? effectiveness,
        (Fighter Fighter, AttributeKind Attribute, int Stage)? preview = null, float afterSeconds = 0)
    {
        effectiveness = null;
        if (move.Power == 0 || move.DamageCategory == DamageCategory.Status) return 0;
        float type = ElementEffectiveness.Against(move.Element, defender.Element, defender.SecondaryElement);
        effectiveness = type;
        if (type == 0) return 0;

        float attack = Effective(attacker, move.DamageCategory == DamageCategory.Physical ? AttributeKind.Attack : AttributeKind.SpecialAttack);
        float defense = Effective(defender, DefenseAttribute(move));
        float stab = attacker.Element == move.Element || attacker.SecondaryElement == move.Element ? 1.5f : 1;
        return Math.Max(1, (int)MathF.Floor(((2 * 12 / 5f + 2) * move.Power * attack / Math.Max(1, defense) / 50 + 2) * stab * type));

        float Effective(Fighter fighter, AttributeKind attribute)
        {
            if (preview is { } change && change.Fighter == fighter && change.Attribute == attribute)
                return fighter.EffectiveAtStage(attribute, change.Stage);
            return afterSeconds <= 0 || fighter.EffectRemaining(attribute) > afterSeconds
                ? fighter.Effective(attribute) : fighter.BaseAttribute(attribute);
        }
    }

    internal static AttributeKind DefenseAttribute(MoveDefinition move) =>
        move.DamageCategory == DamageCategory.Physical ? AttributeKind.Defense : AttributeKind.SpecialDefense;
}
