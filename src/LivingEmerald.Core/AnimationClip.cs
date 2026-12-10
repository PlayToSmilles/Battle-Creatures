using System.Xml.Linq;

namespace LivingEmerald.Core;

public sealed record AnimationClip(string Name, int Width, int Height, int[] Ticks,
    int? HitFrame, int? RushFrame, int? ReturnFrame)
{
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
        var entries = XDocument.Load(path).Root!.Element("Anims")!.Elements("Anim")
            .ToDictionary(x => x.Element("Name")!.Value);
        AnimationClip Resolve(string name, HashSet<string> seen)
        {
            if (!seen.Add(name)) throw new InvalidDataException("Cyclic animation alias: " + name);
            var node = entries[name];
            if (node.Element("CopyOf") is { } copy) return Resolve(copy.Value, seen) with { Name = name };
            var ticks = node.Element("Durations")!.Elements("Duration").Select(x => (int)x).ToArray();
            if (ticks.Length == 0 || ticks.Any(x => x <= 0)) throw new InvalidDataException(name);
            return new(name, (int)node.Element("FrameWidth")!, (int)node.Element("FrameHeight")!, ticks,
                (int?)node.Element("HitFrame"), (int?)node.Element("RushFrame"), (int?)node.Element("ReturnFrame"));
        }
        return entries.Keys.ToDictionary(name => name, name => Resolve(name, []));
    }
}
