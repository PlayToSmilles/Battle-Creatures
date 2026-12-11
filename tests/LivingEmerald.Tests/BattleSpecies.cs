using LivingEmerald.Core;

namespace LivingEmerald.Tests;

internal static class BattleSpecies
{
    internal static readonly string Assets = Path.Combine(AppContext.BaseDirectory, "assets");
    internal static readonly SpeciesCatalog Catalog = SpeciesData.Load(Path.Combine(Assets, "species.json"),
        MoveData.Load(Path.Combine(Assets, "moves.json")));

    internal static (SpeciesDefinition Species, Dictionary<string, AnimationClip> Animations) Player() => Participant(Catalog.PlayerId);
    internal static (SpeciesDefinition Species, Dictionary<string, AnimationClip> Animations) Enemy() => Participant(Catalog.EnemyId);

    internal static (SpeciesDefinition Species, Dictionary<string, AnimationClip> Animations) Participant(string id)
    {
        var species = Catalog.Species.First(species => species.Id == id);
        return (species, AnimationClip.Load(SpeciesData.ResolveAsset(Assets, species.AnimationPath)));
    }
}
