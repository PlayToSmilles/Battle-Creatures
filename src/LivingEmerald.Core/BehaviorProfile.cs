namespace LivingEmerald.Core;

public enum BehaviorProfile { Balanced, Aggressive, Cautious, Strategic }

[Flags]
public enum BalanceTrial { None = 0, AggressiveEffects = 1, SaturatedRenewal = 2 }

// Preferences used only to rank decisions. The combat executor never reads them.
internal readonly record struct BehaviorPreferences(float ApproachCost, float ExposureCost, float EffectValue,
    float SaturatedRenewalValue = 1)
{
    internal static BehaviorPreferences For(BehaviorProfile profile, BalanceTrial trial = BalanceTrial.None)
    {
        if ((trial & ~(BalanceTrial.AggressiveEffects | BalanceTrial.SaturatedRenewal)) != BalanceTrial.None)
            throw new InvalidDataException("Experimento de balanceamento invalido.");
        return profile switch
        {
            BehaviorProfile.Balanced => new(1, .65f, 1),
            BehaviorProfile.Aggressive => new(.65f, .30f, trial.HasFlag(BalanceTrial.AggressiveEffects) ? .80f : .65f),
            BehaviorProfile.Cautious => new(1.30f, 1.05f, 1),
            BehaviorProfile.Strategic => new(1, .65f, 1.65f, trial.HasFlag(BalanceTrial.SaturatedRenewal) ? .75f : 1),
            _ => throw new InvalidDataException("Perfil de comportamento invalido.")
        };
    }
}
