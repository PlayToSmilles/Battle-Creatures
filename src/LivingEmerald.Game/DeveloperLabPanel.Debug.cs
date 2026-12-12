using LivingEmerald.Core;
using Microsoft.Xna.Framework;

namespace LivingEmerald.Game;

internal sealed partial class DeveloperLabPanel
{
    private static void DrawLiveAttributes(PixelCanvas canvas, Rectangle visible, Battle battle, string? audioStatus)
    {
        int x = visible.X + 12, y = visible.Y + 43;
        canvas.Panel(x, y, 184, 154, BattlefieldView.Ink, BattlefieldView.Teal);
        canvas.Text(audioStatus ?? "ATRIBUTOS EFETIVOS", x + 5, y + 4, BattlefieldView.Cream);
        int row = y + 16;
        foreach (var actor in new[] { battle.Player, battle.Enemy })
        {
            canvas.Text((actor == battle.Player ? "JOGADOR " : "RIVAL ") + actor.Name, x + 5, row, BattlefieldView.Teal);
            row += 8;
            canvas.Text("ATR BASE  EFET EST TEMPO", x + 5, row, BattlefieldView.Cream);
            row += 8;
            foreach (var kind in Enum.GetValues<AttributeKind>())
            {
                canvas.Text(BattleDebugView.AttributeReadout(actor, kind, battle.Accuracy), x + 5, row,
                    actor.Stage(kind) > 0 ? BattlefieldView.Teal : actor.Stage(kind) < 0 ? new(242, 166, 144) : BattlefieldView.Cream);
                row += 8;
            }
            row += 3;
        }
    }
    private static Control[] DebugFocusStops(bool speciesAvailable) =>
    [
        .. Enumerable.Range((int)Control.DebugFirst, BattleDebugView.Options.Length).Select(i => (Control)i),
        Control.DebugSlotNext, Control.DebugClear, Control.Close, Control.DebugTab, Control.MovesTab,
        .. (speciesAvailable ? new[] { Control.SpeciesTab, Control.SimulationTab } : Array.Empty<Control>())
    ];

    private bool debugTab;
    public DebugLayer Layers { get; private set; }
    public int DebugSlot { get; private set; }

    private static int? DebugOptionIndex(Control control)
    {
        int index = control - Control.DebugFirst;
        return index >= 0 && index < BattleDebugView.Options.Length ? index : null;
    }
}
