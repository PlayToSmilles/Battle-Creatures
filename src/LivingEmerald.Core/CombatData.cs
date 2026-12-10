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
    public float HitstopSeconds => MathF.Round(HitstopMs * .06f) / 60;
}

public static class MoveData
{
    public static Dictionary<string, MoveDefinition> Load(string path)
    {
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        options.Converters.Add(new JsonStringEnumConverter());
        var moves = JsonSerializer.Deserialize<MoveDefinition[]>(File.ReadAllText(path), options)!;
        foreach (var m in moves)
            if (m.PP <= 0 || m.Range <= 0 || m.Windup < 0 || m.Cooldown <= 0 || m.Execution <= 0 ||
                (m.Category == MoveCategory.Projectile && (m.ProjectileSpeed <= 0 || m.ProjectileRadius <= 0)) ||
                (m.Movement is { } movement && (!float.IsFinite(movement.Preparation + movement.Execution + movement.Recovery) ||
                    movement.Preparation is < 0 or > 1 || movement.Execution is < 0 or > 1 || movement.Recovery is < 0 or > 1 ||
                    (m.Category == MoveCategory.PhysicalDash && movement.Execution != 0))) ||
                (m.Impact is { } impact && (!float.IsFinite(impact.Knockback + impact.HitstopMs + impact.FlashMs + impact.Shake) ||
                    impact.Knockback is < 0 or > 24 || impact.HitstopMs is < 0 or > 100 || impact.FlashMs is < 0 or > 200 || impact.Shake is < 0 or > 3)))
                throw new InvalidDataException("Invalid move: " + m.Id);
        return moves.ToDictionary(m => m.Id);
    }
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
