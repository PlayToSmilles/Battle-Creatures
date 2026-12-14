using System.Collections.Immutable;
using System.Globalization;
using LivingEmerald.Core;

namespace LivingEmerald.Game;

internal sealed partial class DeveloperLabPanel
{
    private enum Choice { None, Element, SecondaryElement, Move, Species, Profile }
    private const string NoSecondaryElement = "Nenhum";
    private static readonly string[] elements = Enum.GetNames<Element>();
    private static readonly string[] optionalElements = [NoSecondaryElement, .. elements];
    private static readonly string[] behaviorChoices = Enum.GetNames<BehaviorProfile>();
    private static readonly string[] duelFields = ["JOGADOR", "RIVAL", "PERFIL DO JOGADOR", "PERFIL DO RIVAL"];
    private sealed record SpeciesField(string Label, Func<SpeciesDefinition, string> Read,
        Func<SpeciesDefinition, string, SpeciesDefinition> Edit, Choice Choices = Choice.None);

    private static readonly SpeciesField[] attributes =
    [
        new("NOME", s => s.Name, (s, value) => s with { Name = value }),
        new("HP MAXIMO", s => s.MaxHP.ToString(CultureInfo.InvariantCulture), (s, value) => s with { MaxHP = ParseInteger(value) }),
        Stat("ATAQUE", s => s.Attack, (s, value) => s with { Attack = value }),
        Stat("DEFESA", s => s.Defense, (s, value) => s with { Defense = value }),
        Stat("ATAQUE ESPECIAL", s => s.SpecialAttack, (s, value) => s with { SpecialAttack = value }),
        Stat("DEFESA ESPECIAL", s => s.SpecialDefense, (s, value) => s with { SpecialDefense = value }),
        Stat("VELOCIDADE  PX/S", s => s.Speed, (s, value) => s with { Speed = value }),
        Stat("RAIO DE COLISAO  PX", s => s.Radius, (s, value) => s with { Radius = value }),
        new("TIPO PRIMARIO", s => s.Element.ToString(), (s, value) => s with { Element = Enum.Parse<Element>(value) }, Choice.Element),
        new("TIPO SECUNDARIO", s => s.SecondaryElement?.ToString() ?? NoSecondaryElement,
            (s, value) => s with { SecondaryElement = value == NoSecondaryElement ? null : Enum.Parse<Element>(value) }, Choice.SecondaryElement)
    ];

    private static readonly SpeciesField[] loadout = Enumerable.Range(0, 4).Select(slot =>
        new SpeciesField($"GOLPE {slot + 1}", s => s.MoveIds[slot],
            (s, value) => s with { MoveIds = s.MoveIds.SetItem(slot, value) }, Choice.Move)).ToArray();

    private readonly SpeciesCatalog? originalSpecies;
    private SpeciesCatalog? activeSpecies;
    private Dictionary<(string Id, SpeciesField Field), string> speciesDraft = [];
    private string draftPlayer = "", draftEnemy = "";
    private (BehaviorProfile Player, BehaviorProfile Enemy) draftProfiles, activeProfiles;
    private bool speciesTab;
    private int speciesIndex, speciesSection, speciesField;

    private SpeciesDefinition SelectedSpecies => originalSpecies!.Species[speciesIndex];
    private SpeciesDefinition ActiveSpecies => activeSpecies!.Species.First(s => s.Id == SelectedSpecies.Id);
    private SpeciesField CurrentSpeciesField => speciesSection == 1 ? loadout[speciesField] : attributes[speciesField];
    private Choice CurrentChoice => speciesTab
        ? speciesSection == 2 ? (speciesField < 2 ? Choice.Species : Choice.Profile) : CurrentSpeciesField.Choices : Choice.None;
    private string SpeciesSectionName => speciesSection switch { 1 => "GOLPES EQUIPADOS", 2 => "DUELO", _ => "ATRIBUTOS" };
    private string SpeciesFieldName => speciesSection == 2 ? duelFields[speciesField] : CurrentSpeciesField.Label;

    private string SpeciesValue
    {
        get => speciesSection != 2 ? SpeciesText(SelectedSpecies, CurrentSpeciesField) : speciesField switch
        {
            0 => draftPlayer, 1 => draftEnemy, 2 => draftProfiles.Player.ToString(), _ => draftProfiles.Enemy.ToString()
        };
        set
        {
            if (speciesSection != 2) speciesDraft[(SelectedSpecies.Id, CurrentSpeciesField)] = value;
            else if (speciesField == 0) draftPlayer = value;
            else if (speciesField == 1) draftEnemy = value;
            else if (speciesField == 2) draftProfiles.Player = Enum.Parse<BehaviorProfile>(value);
            else draftProfiles.Enemy = Enum.Parse<BehaviorProfile>(value);
        }
    }

    private string SpeciesComparison(SpeciesCatalog catalog, SpeciesDefinition species,
        (BehaviorProfile Player, BehaviorProfile Enemy) behaviors) => speciesSection != 2 ? CurrentSpeciesField.Read(species) : speciesField switch
        {
            0 => catalog.PlayerId, 1 => catalog.EnemyId, 2 => behaviors.Player.ToString(), _ => behaviors.Enemy.ToString()
        };

    private static SpeciesField Stat(string label, Func<SpeciesDefinition, float> read,
        Func<SpeciesDefinition, float, SpeciesDefinition> edit) =>
        new(label, s => read(s).ToString("R", CultureInfo.InvariantCulture), (s, value) => edit(s, ParseNumber(value)));

    private string SpeciesText(SpeciesDefinition species, SpeciesField field) =>
        speciesDraft.TryGetValue((species.Id, field), out var text) ? text : field.Read(species);

    private bool SpeciesPending => originalSpecies != null &&
        (draftPlayer != activeSpecies!.PlayerId || draftEnemy != activeSpecies.EnemyId || draftProfiles != activeProfiles ||
        originalSpecies.Species.Zip(activeSpecies.Species).Any(pair =>
            attributes.Concat(loadout).Any(attribute => SpeciesText(pair.First, attribute) != attribute.Read(pair.Second))));

    private void NavigateSpecies(int step)
    {
        switch (focus)
        {
            case Control.Next:
                speciesIndex = Wrap(speciesIndex + step, originalSpecies!.Species.Length);
                speciesField = 0;
                break;
            case Control.SectionNext:
                speciesSection = Wrap(speciesSection + step, 3);
                speciesField = 0;
                break;
            case Control.FieldNext:
                int count = speciesSection switch { 1 => loadout.Length, 2 => duelFields.Length, _ => attributes.Length };
                speciesField = Wrap(speciesField + step, count);
                break;
            case Control.Value when CurrentChoice != Choice.None:
                var choices = CurrentChoice switch
                {
                    Choice.Move => original.Select(move => move.Id).ToArray(),
                    Choice.Species => originalSpecies!.Species.Select(species => species.Id).ToArray(),
                    Choice.Profile => behaviorChoices,
                    Choice.SecondaryElement => optionalElements,
                    _ => elements
                };
                SpeciesValue = choices[Wrap(Array.IndexOf(choices, SpeciesValue) + step, choices.Length)];
                SetStatus("");
                break;
        }
    }

    private string DisplayValue(string value) => CurrentChoice switch
    {
        Choice.Move => active[value].Name,
        Choice.Species => SpeciesText(originalSpecies!.Species.First(s => s.Id == value), attributes[0]),
        Choice.Profile => BattleDebugView.ProfileLabel(Enum.Parse<BehaviorProfile>(value)),
        _ => value
    };

    private SpeciesCatalog? BuildSpeciesCandidate(IReadOnlyDictionary<string, MoveDefinition> moves)
    {
        if (originalSpecies == null) return null;
        var candidate = ImmutableArray.CreateBuilder<SpeciesDefinition>(originalSpecies.Species.Length);
        foreach (var species in originalSpecies.Species)
        {
            var edited = species;
            foreach (var field in attributes.Concat(loadout))
            {
                if (!speciesDraft.TryGetValue((species.Id, field), out var value)) continue;
                try { edited = field.Edit(edited, value); }
                catch (FormatException error)
                {
                    throw new InvalidDataException($"{species.Name} / {field.Label}: {error.Message}", error);
                }
            }
            candidate.Add(edited);
        }
        return SpeciesData.Validate(new(draftPlayer, draftEnemy, candidate.MoveToImmutable()), moves);
    }

    private void ReadSpeciesDraft(SpeciesCatalog catalog)
    {
        if (catalog.Species.Length != originalSpecies!.Species.Length)
            throw new InvalidDataException("Perfil de outro catalogo de especies. Preserve o arquivo antigo e exporte um novo.");
        var edits = new Dictionary<(string Id, SpeciesField Field), string>();
        foreach (var species in originalSpecies.Species)
        {
            var loaded = catalog.Species.FirstOrDefault(s => s.Id == species.Id);
            if (loaded == null || loaded.SpriteDirectory != species.SpriteDirectory || loaded.AnimationPath != species.AnimationPath)
                throw new InvalidDataException($"{species.Id}: preserve o identificador e os caminhos dos recursos.");
            foreach (var field in attributes.Concat(loadout))
            {
                string value = field.Read(loaded);
                if (value != field.Read(species)) edits.Add((species.Id, field), value);
            }
        }
        speciesDraft = edits;
        draftPlayer = catalog.PlayerId;
        draftEnemy = catalog.EnemyId;
    }

    private void RestoreSpecies(bool all)
    {
        if (all)
        {
            speciesDraft.Clear();
            draftPlayer = originalSpecies!.PlayerId;
            draftEnemy = originalSpecies.EnemyId;
            draftProfiles = default;
        }
        else foreach (var field in attributes.Concat(loadout)) speciesDraft.Remove((SelectedSpecies.Id, field));
        SetStatus(all ? "Especies e duelo restaurados no rascunho." : "Especie restaurada no rascunho.");
    }
}
