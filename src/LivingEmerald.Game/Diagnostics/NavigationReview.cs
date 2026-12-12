using Microsoft.Xna.Framework.Input;

namespace LivingEmerald.Game.Diagnostics;

// Ordinary menu/arena keys at fixed frames. No simulation mutation or special transition path.
internal sealed class NavigationReview
{
    public int Frame { get; private set; }
    public IReadOnlySet<Keys> Advance()
    {
        Frame++;
        return Frame switch
        {
            60 => new HashSet<Keys> { Keys.Down }, 61 => new HashSet<Keys> { Keys.Enter },
            63 => new HashSet<Keys> { Keys.Right }, 65 => new HashSet<Keys> { Keys.Down },
            67 => new HashSet<Keys> { Keys.Down }, 69 => new HashSet<Keys> { Keys.Enter },
            71 => new HashSet<Keys> { Keys.Down }, 73 => new HashSet<Keys> { Keys.Left },
            75 => new HashSet<Keys> { Keys.Down }, 77 => new HashSet<Keys> { Keys.Enter },
            81 => new HashSet<Keys> { Keys.Up }, 83 => new HashSet<Keys> { Keys.Left },
            85 => new HashSet<Keys> { Keys.Down }, 87 => new HashSet<Keys> { Keys.Enter },
            91 => new HashSet<Keys> { Keys.Up }, 93 => new HashSet<Keys> { Keys.Left },
            95 => new HashSet<Keys> { Keys.Up }, 97 => new HashSet<Keys> { Keys.Enter },
            99 => new HashSet<Keys> { Keys.Down }, 101 => new HashSet<Keys> { Keys.Down },
            103 => new HashSet<Keys> { Keys.Enter }, 105 => new HashSet<Keys> { Keys.Up },
            107 => new HashSet<Keys> { Keys.Left }, 109 => new HashSet<Keys> { Keys.Down },
            111 => new HashSet<Keys> { Keys.Enter }, 113 => new HashSet<Keys> { Keys.Up },
            115 => new HashSet<Keys> { Keys.Up }, 117 => new HashSet<Keys> { Keys.Up },
            119 => new HashSet<Keys> { Keys.Enter },
            120 => new HashSet<Keys> { Keys.Escape }, 122 => new HashSet<Keys> { Keys.Up },
            123 => new HashSet<Keys> { Keys.Enter }, 125 => new HashSet<Keys> { Keys.Escape },
            127 => new HashSet<Keys> { Keys.Enter }, 129 => new HashSet<Keys> { Keys.Down },
            131 => new HashSet<Keys> { Keys.Down }, 140 => new HashSet<Keys> { Keys.Enter },
            150 => new HashSet<Keys> { Keys.D2 }, 152 => new HashSet<Keys> { Keys.F4 },
            210 => new HashSet<Keys> { Keys.Escape }, 270 => new HashSet<Keys> { Keys.Enter },
            272 => new HashSet<Keys> { Keys.Down }, 274 => new HashSet<Keys> { Keys.Enter },
            280 => new HashSet<Keys> { Keys.Escape }, 282 => new HashSet<Keys> { Keys.Enter },
            284 => new HashSet<Keys> { Keys.Down }, 286 => new HashSet<Keys> { Keys.Down },
            288 => new HashSet<Keys> { Keys.Down }, 300 => new HashSet<Keys> { Keys.Enter },
            310 => new HashSet<Keys> { Keys.Escape }, 312 => new HashSet<Keys> { Keys.Enter },
            325 => new HashSet<Keys> { Keys.Enter }, 335 => new HashSet<Keys> { Keys.Escape },
            345 => new HashSet<Keys> { Keys.Up },
            346 => new HashSet<Keys> { Keys.Enter }, _ => new HashSet<Keys>()
        };
    }
    public string? Capture => Frame switch { 30 => "menu", 62 => "settings-audio", 79 => "settings-fullscreen",
        90 => "settings", 104 => "settings-window", 119 => "settings-controls", 135 => "selection-treecko",
        273 => "selection-squirtle", 295 => "selection-torchic", 320 => "selection-mudkip", _ => null };
}
