namespace LivingEmerald.Game;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        using var game = new PrototypeGame(GameOptions.Parse(args));
        game.Run();
    }
}

internal sealed record GameOptions(int Width = 480, int Height = 270, int Scale = 3,
    double SmokeSeconds = 0, bool AutoDemo = false, string? Capture = null, string? Report = null, bool VfxReview = false,
    bool ImpactReview = false, bool MovementReview = false, bool DeveloperLab = false)
{
    public static GameOptions Parse(string[] args)
    {
        var o = new GameOptions();
        for (int i = 0; i < args.Length; i++)
        {
            string Next() => ++i < args.Length ? args[i] : throw new ArgumentException("Missing option value");
            o = args[i] switch
            {
                "--width" => o with { Width = Math.Max(480, int.Parse(Next())) },
                "--height" => o with { Height = Math.Max(270, int.Parse(Next())) },
                "--scale" => o with { Scale = Math.Clamp(int.Parse(Next()), 1, 5) },
                "--smoke-seconds" => o with { SmokeSeconds = double.Parse(Next(), System.Globalization.CultureInfo.InvariantCulture) },
                "--auto-demo" => o with { AutoDemo = true },
                "--vfx-review" => o with { VfxReview = true },
                "--impact-review" => o with { ImpactReview = true },
                "--movement-review" => o with { MovementReview = true },
                "--developer-lab" => o with { DeveloperLab = true },
                "--capture" => o with { Capture = Path.GetFullPath(Next()) },
                "--report" => o with { Report = Path.GetFullPath(Next()) },
                _ => throw new ArgumentException("Unknown option: " + args[i])
            };
        }
        if (o.DeveloperLab && (o.VfxReview || o.ImpactReview || o.MovementReview))
            throw new ArgumentException("--developer-lab cannot be combined with visual review modes.");
        return o;
    }
}
