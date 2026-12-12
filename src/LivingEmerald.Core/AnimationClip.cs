using System.Xml.Linq;
using System.Text.Json.Serialization;

namespace LivingEmerald.Core;

public sealed record AnimationClip(string Name, int Width, int Height, int[] Ticks,
    int? HitFrame, int? RushFrame, int? ReturnFrame)
{
    // Physical sheet name survives CopyOf while Name remains the requested logical clip.
    // Presentation metadata must not change historical batch-export signatures.
    [JsonIgnore]
    public string ResourceName { get; init; } = Name;
    public double Duration => Ticks.Sum() / 60.0;
    public double HitTime => Ticks.Take(Math.Clamp(HitFrame ?? Ticks.Length - 1, 0, Ticks.Length - 1)).Sum() / 60.0;
    public int FrameAt(double seconds, bool loop)
    {
        double ticks = Math.Max(0, seconds) * 60;
        if (loop) ticks %= Ticks.Sum();
        for (int i = 0; i < Ticks.Length; i++)
        {
            if (ticks < Ticks[i]) return i;
            ticks -= Ticks[i];
        }
        return Ticks.Length - 1;
    }

    public static Dictionary<string, AnimationClip> Load(string path)
    {
        var nodes = XDocument.Load(path).Root?.Element("Anims")?.Elements("Anim")
            ?? throw new InvalidDataException("Missing Anims: " + path);
        var entries = new Dictionary<string, XElement>(StringComparer.Ordinal);
        foreach (var node in nodes)
        {
            string name = node.Element("Name")?.Value ?? "";
            if (string.IsNullOrWhiteSpace(name) || name.IndexOfAny(['/', '\\', ':']) >= 0 || name is "." or ".." ||
                !entries.TryAdd(name, node))
                throw new InvalidDataException("Invalid or duplicate animation name: " + name);
        }
        if (entries.Count == 0) throw new InvalidDataException("Empty animations: " + path);
        AnimationClip Resolve(string name, HashSet<string> seen)
        {
            if (!seen.Add(name)) throw new InvalidDataException("Cyclic animation alias: " + name);
            if (!entries.TryGetValue(name, out var node))
                throw new InvalidDataException("Missing animation alias target: " + name);
            if (node.Element("CopyOf") is { } copy) return Resolve(copy.Value, seen) with { Name = name };
            try
            {
                var ticks = node.Element("Durations")?.Elements("Duration").Select(x => (int)x).ToArray() ?? [];
                int width = (int?)node.Element("FrameWidth") ?? 0, height = (int?)node.Element("FrameHeight") ?? 0;
                int? hit = (int?)node.Element("HitFrame"), rush = (int?)node.Element("RushFrame"), back = (int?)node.Element("ReturnFrame");
                if (width <= 0 || height <= 0 || ticks.Length == 0 || ticks.Any(x => x <= 0) ||
                    ticks.Sum(x => (long)x) > int.MaxValue ||
                    new[] { hit, rush, back }.Any(frame => frame is { } value && (value < 0 || value >= ticks.Length)))
                    throw new InvalidDataException("Invalid dimensions, durations or frame marker: " + name);
                return new(name, width, height, ticks, hit, rush, back);
            }
            catch (Exception error) when (error is FormatException or OverflowException)
            { throw new InvalidDataException("Invalid animation metadata: " + name, error); }
        }
        return entries.Keys.ToDictionary(name => name, name => Resolve(name, []));
    }
}
