using System.Globalization;
using LivingEmerald.Core;

namespace LivingEmerald.Game;

internal sealed partial class DeveloperLabPanel
{
    private static readonly string[] accuracyFields = ["ESTAGIO -1  GRAUS", "ESTAGIO -2  GRAUS"];
    private readonly ProjectileAccuracySettings originalAccuracy;
    private ProjectileAccuracySettings activeAccuracy;
    private readonly string[] accuracyDraft = new string[accuracyFields.Length];

    private bool AccuracySection => sectionIndex == sections.Length;
    private bool AccuracyPending => accuracyDraft.Where((value, index) => value != AccuracyText(activeAccuracy, index)).Any();

    private static string AccuracyText(ProjectileAccuracySettings settings, int index) =>
        settings.HalfAngleDegrees(-index - 1).ToString("R", CultureInfo.InvariantCulture);

    private void ReadAccuracyDraft(ProjectileAccuracySettings settings)
    {
        for (int i = 0; i < accuracyDraft.Length; i++) accuracyDraft[i] = AccuracyText(settings, i);
    }

    private ProjectileAccuracySettings BuildAccuracy() =>
        new ProjectileAccuracySettings(ParseNumber(accuracyDraft[0]), ParseNumber(accuracyDraft[1])).Validate();
}
