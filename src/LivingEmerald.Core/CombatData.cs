using System.Text.Json;
using System.Text.Json.Serialization;

namespace LivingEmerald.Core;

public enum Element { Normal, Water, Ground }
public enum MoveCategory { PhysicalDash, Projectile, Attribute }
public enum AttributeKind { Attack, Defense, Speed }
public enum BrainState { Idle, Moving, Approaching, Repositioning, Preparing, Executing, Recovering, Dodging, Defeated }

public sealed record MoveDefinition(string Id, string Name, Element Element, int Power, float Range,
    float Windup, float Execution, float Recovery, float Cooldown, int PP, MoveCategory Category,
    string Animation, float ProjectileSpeed = 0, float ProjectileRadius = 0,
    AttributeKind? Debuff = null, float DebuffDuration = 0, float DebuffMultiplier = 1,
    ImpactSettings? Impact = null, MovementSettings? Movement = null);

public sealed record MovementSettings(float Preparation = 0, float Execution = 0, float Recovery = 0);

public sealed record ImpactSettings(float Knockback = 0, float HitstopMs = 0, float FlashMs = 0, float Shake = 0)
{
    // Round to the nearest 60 Hz update: 17/33/50 ms become 1/2/3 frames.
    [JsonIgnore]
    public float HitstopSeconds => MathF.Round(HitstopMs * .06f) / 60;
}

public static class MoveData
{
    public const float MaxProjectileSpeed = 720;
    internal static readonly JsonSerializerOptions CatalogJson = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    public static bool IsValidProjectileSpeed(float speed) =>
        float.IsFinite(speed) && speed > 0 && speed <= MaxProjectileSpeed;

    public static Dictionary<string, MoveDefinition> Load(string path)
    {
        var moves = JsonSerializer.Deserialize<MoveDefinition[]>(File.ReadAllText(path), CatalogJson)
            ?? throw new InvalidDataException("Missing move catalog");
        return ValidateCatalog(moves);
    }

    public static void Write(Stream destination, IEnumerable<MoveDefinition> moves) =>
        JsonSerializer.Serialize(destination, moves, CatalogJson);

    public static Dictionary<string, MoveDefinition> ValidateCatalog(IEnumerable<MoveDefinition> moves)
    {
        var catalog = new Dictionary<string, MoveDefinition>();
        foreach (var m in moves)
        {
            if (m is null || string.IsNullOrWhiteSpace(m.Id) || !catalog.TryAdd(m.Id, m))
                throw new InvalidDataException("ID de golpe ausente ou duplicado.");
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
            if (m.Debuff != null && (!Nonnegative(m.DebuffDuration) || !Positive(m.DebuffMultiplier) || m.DebuffMultiplier > 1))
                throw new InvalidDataException($"{m.Name}: duracao a partir de 0. Multiplicador acima de 0 ate 1.");
        }
        return catalog;
    }

    private static bool Positive(float value) => float.IsFinite(value) && value > 0;
    private static bool Nonnegative(float value) => float.IsFinite(value) && value >= 0;
}

public static class Damage
{
    public static int Calculate(Fighter attacker, Fighter defender, MoveDefinition move)
    {
        if (move.Power == 0) return 0;
        float attack = move.Category == MoveCategory.PhysicalDash ? attacker.Attack * attacker.Multiplier(AttributeKind.Attack) : attacker.SpecialAttack;
        float defense = move.Category == MoveCategory.PhysicalDash ? defender.Defense * defender.Multiplier(AttributeKind.Defense) : defender.SpecialDefense;
        float stab = attacker.Element == move.Element ? 1.5f : 1;
        float type = move.Element == Element.Water && defender.Element == Element.Water ? .5f : 1;
        return Math.Max(1, (int)MathF.Floor(((2 * 12 / 5f + 2) * move.Power * attack / Math.Max(1, defense) / 50 + 2) * stab * type));
    }
}
