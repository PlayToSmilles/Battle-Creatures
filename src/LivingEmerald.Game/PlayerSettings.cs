using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Xna.Framework.Input;

namespace LivingEmerald.Game;

internal sealed record PlayerSettings(bool SoundEnabled = true, int VolumePercent = 70, bool Fullscreen = false, int WindowScale = 3)
{
    public PlayerSettings Validate()
    {
        if (VolumePercent is < 0 or > 100 || VolumePercent % 10 != 0 || WindowScale is < 1 or > 4)
            throw new InvalidDataException("Volume de 0 a 100 em passos de 10; escala de 1 a 4.");
        return this;
    }
    public PlayerSettings AudioShortcut(Keys key) => key switch
    {
        Keys.F2 => this with { SoundEnabled = !SoundEnabled },
        Keys.F3 => this with { VolumePercent = Math.Max(0, VolumePercent - 10) },
        Keys.F4 => this with { VolumePercent = Math.Min(100, VolumePercent + 10) },
        _ => this
    };
    public static int[] AvailableScales(int width, int height, int logicalWidth = 480, int logicalHeight = 270) =>
        Enumerable.Range(1,4).Where(scale => logicalWidth * scale <= width - 32 && logicalHeight * scale <= height - 64).ToArray();
    public static PlayerSettings Startup(PlayerSettings saved, GameOptions options, IReadOnlyList<int> scales)
    {
        if (options.IsDiagnostic && !options.MenuReview) return new();
        int requested = options.ExplicitScale ? options.Scale : saved.WindowScale;
        int scale = scales.Where(value => value <= requested).DefaultIfEmpty(scales.FirstOrDefault(1)).Max();
        return saved with { WindowScale = scale, Fullscreen = !options.ExplicitScale && saved.Fullscreen };
    }
}

// Same per-user convention as DeveloperLabFiles; deliberately outside its profile directory.
internal sealed class SettingsFile(string? directory = null, bool isolated = false)
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };
    public string FilePath
    {
        get
        {
            string root = directory ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.DoNotVerify);
            if (string.IsNullOrEmpty(root)) throw new IOException("Pasta local indisponivel.");
            return Path.Combine(root, "Battle-Creatures", "settings.json");
        }
    }
    public string Message { get; private set; } = "";
    private static PlayerSettings Read(string path)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        foreach (string property in new[] { "soundEnabled", "volumePercent", "fullscreen", "windowScale" })
            if (!doc.RootElement.TryGetProperty(property, out _)) throw new InvalidDataException("Preferencias incompletas.");
        return (JsonSerializer.Deserialize<PlayerSettings>(doc.RootElement, Json)
            ?? throw new InvalidDataException("Preferencias ausentes.")).Validate();
    }
    public PlayerSettings Load()
    {
        if (isolated) return new();
        try { return File.Exists(FilePath) ? Read(FilePath) : new(); }
        catch (Exception error) when (Recoverable(error))
        { Message = "PREFERENCIAS INVALIDAS/INACESSIVEIS; USANDO PADROES"; return new(); }
    }
    public string Save(PlayerSettings settings)
    {
        settings.Validate();
        if (isolated) return "APLICADO SOMENTE NESTE DIAGNOSTICO";
        string? temp = null;
        try
        {
            string path = FilePath;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            if (File.Exists(path))
            {
                try { Read(path); }
                catch (Exception error) when (Recoverable(error))
                {
                    File.Copy(path, path + ".invalid-" + Guid.NewGuid().ToString("N") + ".bak", overwrite: false);
                }
            }
            temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(settings, Json));
            Read(temp); File.Move(temp, path, overwrite: true);
            return "APLICADO E SALVO";
        }
        catch (Exception error) when (Recoverable(error)) { return "APLICADO; FALHA AO SALVAR PREFERENCIAS"; }
        finally { if (temp != null && File.Exists(temp)) { try { File.Delete(temp); } catch (IOException) { } catch (UnauthorizedAccessException) { } } }
    }
    private static bool Recoverable(Exception error) => error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or InvalidOperationException or ArgumentException or NotSupportedException;
}
