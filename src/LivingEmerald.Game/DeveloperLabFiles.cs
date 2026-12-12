using System.Text.Json;
using System.Text.Json.Serialization;
using LivingEmerald.Core;

namespace LivingEmerald.Game;

internal sealed class DeveloperLabFiles(string? directory = null)
{
    private string Root
    {
        get
        {
            if (directory != null) return directory;
            string userData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.DoNotVerify);
            if (string.IsNullOrEmpty(userData)) throw new IOException("Pasta de dados do usuario indisponivel.");
            return Path.Combine(userData, "Battle-Creatures", "DeveloperLab");
        }
    }

    public string ProfilePath => Path.Combine(Root, "moves-experiment.json");
    public string SpeciesPath => Path.Combine(Root, "species-experiment.json");

    public Dictionary<string, MoveDefinition> Load() => LoadMoveProfile().Moves;
    public MoveProfile LoadMoveProfile() => MoveData.LoadProfile(ProfilePath);

    public void Save(IEnumerable<MoveDefinition> moves, ProjectileAccuracySettings? accuracy = null)
    {
        if (File.Exists(ProfilePath))
        {
            var previous = LoadMoveProfile();
            if (!previous.Moves.Keys.ToHashSet().SetEquals(moves.Select(move => move.Id)))
                throw new InvalidDataException("Perfil de outro catalogo. Preserve o arquivo antigo e exporte um novo.");
        }
        Write(ProfilePath, stream => MoveData.WriteProfile(stream, moves, accuracy ?? ProjectileAccuracySettings.Default),
            path => MoveData.LoadProfile(path), overwrite: true);
    }

    public string Export(IEnumerable<MoveDefinition> moves, ProjectileAccuracySettings? accuracy = null) =>
        Write(ExportPath("moves"), stream => MoveData.WriteProfile(stream, moves, accuracy ?? ProjectileAccuracySettings.Default),
            path => MoveData.LoadProfile(path), overwrite: false);

    public SpeciesCatalog LoadSpecies(IReadOnlyDictionary<string, MoveDefinition> moves) => SpeciesData.Load(SpeciesPath, moves);

    public void SaveSpecies(SpeciesCatalog catalog, IReadOnlyDictionary<string, MoveDefinition> moves)
    {
        if (File.Exists(SpeciesPath))
        {
            var previous = LoadSpecies(moves);
            if (!previous.Species.Select(species => species.Id).ToHashSet().SetEquals(catalog.Species.Select(species => species.Id)))
                throw new InvalidDataException("Perfil de outro catalogo de especies. Preserve o arquivo antigo e exporte um novo.");
        }
        Write(SpeciesPath, stream => SpeciesData.Write(stream, catalog), path => SpeciesData.Load(path, moves), overwrite: true);
    }

    public string ExportSpecies(SpeciesCatalog catalog, IReadOnlyDictionary<string, MoveDefinition> moves) =>
        Write(ExportPath("species"), stream => SpeciesData.Write(stream, catalog), path => SpeciesData.Load(path, moves), overwrite: false);

    private static readonly JsonSerializerOptions resultsJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public string ExportSimulation(BattleSimulationResult result) =>
        Write(ExportPath("simulation"), stream => JsonSerializer.Serialize(stream, result, resultsJson),
            path =>
            {
                using var input = File.OpenRead(path);
                using var document = JsonDocument.Parse(input);
            }, overwrite: false);

    private string ExportPath(string prefix) => Path.Combine(Root, "exports",
        $"{prefix}-{DateTime.UtcNow:yyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..5]}.json");

    private static string Write(string path, Action<Stream> serialize, Action<string> validate, bool overwrite)
    {
        string folder = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(folder);
        string temporary = Path.Combine(folder, $".lab-{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                serialize(stream);
                stream.Flush(flushToDisk: true);
            }
            validate(temporary);
            File.Move(temporary, path, overwrite);
            return path;
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }
}
