using LivingEmerald.Core;

namespace LivingEmerald.Tests;

internal static class BattleSpecies
{
    internal static readonly string Assets = Path.Combine(AppContext.BaseDirectory, "assets");
    internal static readonly SpeciesCatalog Catalog = SpeciesData.Load(Path.Combine(Assets, "species.json"),
        MoveData.Load(Path.Combine(Assets, "moves.json")));
    // Preserve the original two-entry editor fixture independently of catalog expansion.
    internal static SpeciesCatalog HistoricalCatalog => Catalog with
        { Species = [.. Catalog.Species.Where(species => species.Id is "0258" or "0007")] };

    internal static (SpeciesDefinition Species, Dictionary<string, AnimationClip> Animations) Player(int? historicalHp = null) => Participant(Catalog.PlayerId, historicalHp);
    internal static (SpeciesDefinition Species, Dictionary<string, AnimationClip> Animations) Enemy(int? historicalHp = null) => Participant(Catalog.EnemyId, historicalHp);

    internal static (SpeciesDefinition Species, Dictionary<string, AnimationClip> Animations) Participant(string id, int? historicalHp = null)
    {
        var species = Catalog.Species.First(species => species.Id == id);
        if (historicalHp is { } hp) species = species with { MaxHP = hp };
        return (species, AnimationClip.Load(SpeciesData.ResolveAsset(Assets, species.AnimationPath)));
    }
}
