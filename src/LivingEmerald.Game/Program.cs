using LivingEmerald.Core;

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
    bool ImpactReview = false, bool MovementReview = false, bool DeveloperLab = false, bool SpriteReview = false, bool NewMovesReview = false,
    bool MenuReview = false, bool ExplicitScale = false, BalanceTrial BalanceTrial = BalanceTrial.None)
{
    public bool IsDiagnostic => DirectArena || MenuReview;
    // Explicit development/QA execution keeps the pre-menu entry and Escape semantics.
    public bool DirectArena => !MenuReview && (DeveloperLab || AutoDemo || SmokeSeconds > 0 || Capture != null || Report != null ||
        VfxReview || ImpactReview || MovementReview || SpriteReview || NewMovesReview);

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
                "--scale" => o with { Scale = Math.Clamp(int.Parse(Next()), 1, 5), ExplicitScale = true },
                "--smoke-seconds" => o with { SmokeSeconds = double.Parse(Next(), System.Globalization.CultureInfo.InvariantCulture) },
                "--auto-demo" => o with { AutoDemo = true },
                "--vfx-review" => o with { VfxReview = true },
                "--impact-review" => o with { ImpactReview = true },
                "--movement-review" => o with { MovementReview = true },
                "--developer-lab" => o with { DeveloperLab = true },
                "--balance-trial" => o with { BalanceTrial = Next() switch
                {
                    "aggressive" => BalanceTrial.AggressiveEffects,
                    "renewal" => BalanceTrial.SaturatedRenewal,
                    "combined" => BalanceTrial.AggressiveEffects | BalanceTrial.SaturatedRenewal,
                    _ => throw new ArgumentException("--balance-trial: aggressive, renewal ou combined.")
                } },
                "--sprite-review" => o with { SpriteReview = true },
                "--new-moves-review" => o with { NewMovesReview = true },
                "--menu-review" => o with { MenuReview = true },
                "--capture" => o with { Capture = Path.GetFullPath(Next()) },
                "--report" => o with { Report = Path.GetFullPath(Next()) },
                _ => throw new ArgumentException("Unknown option: " + args[i])
            };
        }
        if (o.BalanceTrial != BalanceTrial.None && !o.DeveloperLab)
            throw new ArgumentException("--balance-trial requer --developer-lab.");
        if (o.DeveloperLab && (o.VfxReview || o.ImpactReview || o.MovementReview || o.NewMovesReview))
            throw new ArgumentException("--developer-lab cannot be combined with visual review modes.");
        if (o.SpriteReview && (o.DeveloperLab || o.VfxReview || o.ImpactReview || o.MovementReview || o.NewMovesReview || o.Capture == null))
            throw new ArgumentException("--sprite-review requires --capture and cannot be combined with other lab/review modes.");
        if (o.MenuReview && (o.DeveloperLab || o.AutoDemo || o.SmokeSeconds > 0 || o.SpriteReview || o.VfxReview || o.ImpactReview || o.MovementReview || o.NewMovesReview || o.Capture == null))
            throw new ArgumentException("--menu-review requires --capture and cannot be combined with other diagnostic modes.");
        return o;
    }
}
