namespace LivingEmerald.Core;

public enum BehaviorProfile { Balanced, Aggressive, Cautious, Strategic }

// Preferences used only to rank decisions. The combat executor never reads them.
internal readonly record struct BehaviorPreferences(float ApproachCost, float ExposureCost, float EffectValue)
{
    internal static BehaviorPreferences For(BehaviorProfile profile) => profile switch
    {
        BehaviorProfile.Balanced => new(1, .65f, 1),
        BehaviorProfile.Aggressive => new(.65f, .30f, .80f),
        BehaviorProfile.Cautious => new(1.30f, 1.05f, 1),
        BehaviorProfile.Strategic => new(1, .65f, 1.65f),
        _ => throw new InvalidDataException("Perfil de comportamento invalido.")
    };
}
