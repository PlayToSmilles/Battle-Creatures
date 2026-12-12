using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LivingEmerald.Core;

public sealed record SpeciesDefinition(string Id, string Name, int MaxHP, float Attack, float Defense,
    float SpecialAttack, float SpecialDefense, float Speed, float Radius, [property: JsonRequired] Element Element,
    ImmutableArray<string> MoveIds, string SpriteDirectory, string AnimationPath, Element? SecondaryElement = null);

public sealed record SpeciesCatalog(string PlayerId, string EnemyId, ImmutableArray<SpeciesDefinition> Species);

public static class SpeciesData
{
    public static SpeciesCatalog Load(string path, IReadOnlyDictionary<string, MoveDefinition> moves) =>
        Validate(JsonSerializer.Deserialize<SpeciesCatalog>(File.ReadAllText(path), MoveData.CatalogJson)
            ?? throw new InvalidDataException("Catalogo de especies ausente."), moves);

    public static void Write(Stream destination, SpeciesCatalog catalog) =>
        JsonSerializer.Serialize(destination, catalog, MoveData.CatalogJson);

    public static SpeciesCatalog Validate(SpeciesCatalog catalog, IReadOnlyDictionary<string, MoveDefinition> moves)
    {
        if (catalog.Species.IsDefaultOrEmpty) throw new InvalidDataException("Catalogo de especies vazio.");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var species in catalog.Species)
        {
            if (species is null || string.IsNullOrWhiteSpace(species.Id) || !ids.Add(species.Id))
                throw new InvalidDataException("Identificador de especie ausente ou duplicado.");
            if (string.IsNullOrWhiteSpace(species.Name) || species.Name.Length > 18 ||
                species.Name.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not (' ' or '-')))
                throw new InvalidDataException($"{species.Id}: nome de ate 18 letras, numeros, espacos ou hifens.");
            if (species.MaxHP is < 1 or > 100_000 ||
                !Positive(species.Attack, 1024) || !Positive(species.Defense, 1024) ||
                !Positive(species.SpecialAttack, 1024) || !Positive(species.SpecialDefense, 1024))
                throw new InvalidDataException($"{species.Id}: HP de 1 a 100000. Atributos positivos, ate 1024.");
            if (!Positive(species.Speed, 720) || !Positive(species.Radius, 32))
                throw new InvalidDataException($"{species.Id}: velocidade ate 720 e raio ate 32.");
            if (!Enum.IsDefined(species.Element) ||
                species.SecondaryElement is { } secondary && (!Enum.IsDefined(secondary) || secondary == species.Element))
                throw new InvalidDataException($"{species.Id}: os tipos devem ser validos e distintos.");
            if (species.MoveIds.IsDefault || species.MoveIds.Length != 4 ||
                species.MoveIds.Any(id => string.IsNullOrWhiteSpace(id) || !moves.ContainsKey(id)))
                throw new InvalidDataException($"{species.Id}: equipe quatro golpes existentes.");
            PathParts(species.SpriteDirectory);
            PathParts(species.AnimationPath);
        }
        if (!ids.Contains(catalog.PlayerId) || !ids.Contains(catalog.EnemyId))
            throw new InvalidDataException("Selecione especies existentes para jogador e rival.");
        return catalog;
    }

    // Check spelling even when the host filesystem ignores case.
    public static string ResolveAsset(string assets, string relativePath)
    {
        string path = assets;
        foreach (var part in PathParts(relativePath))
        {
            if (!Directory.Exists(path))
                throw new InvalidDataException($"Recurso ausente: {relativePath}.");
            path = Directory.EnumerateFileSystemEntries(path)
                .FirstOrDefault(entry => Path.GetFileName(entry) == part)
                ?? throw new InvalidDataException($"Recurso ausente ou com grafia diferente: {relativePath}.");
        }
        return path;
    }

    private static string[] PathParts(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || path.Contains('\\') || path.Contains(':'))
            throw new InvalidDataException("Use caminhos de recurso relativos com barras /.");
        var parts = path.Split('/');
        if (parts.Any(part => string.IsNullOrWhiteSpace(part) || part is "." or ".."))
            throw new InvalidDataException($"Caminho de recurso invalido: {path}.");
        return parts;
    }

    private static bool Positive(float value, float max) => float.IsFinite(value) && value > 0 && value <= max;
}
