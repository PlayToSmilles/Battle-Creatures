using LivingEmerald.Core;
using Microsoft.Xna.Framework;

namespace LivingEmerald.Game;

internal sealed class BattleHud(PixelCanvas p, int width, int height)
{
    internal static string EffectLabel(StatEffect effect) => StatEffect.Label(effect.Kind) +
        (effect.Stage > 0 ? "+" : "") + effect.Stage;
    private static Color Ink => BattlefieldView.Ink;
    private static Color Cream => BattlefieldView.Cream;
    private static Color Muted => new(141, 174, 161);
    public void Draw(Battle battle, bool showResult = true, string? audioStatus = null)
    {
        p.Rect(0, 0, width, 40, Ink);
        p.Rect(0, 39, width, 1, new(75, 113, 92));
        p.Rect(12, 10, 3, 18, BattlefieldView.Teal);
        p.Text("LIVING EMERALD", 22, 9, Cream, 2);
        p.Text("COMBAT LAB / 002", 23, 28, Muted);
        p.Text("TEMPO REAL", width - 86, 10, BattlefieldView.Teal);
        string caption = audioStatus ?? "CAMPO DE TREINO";
        p.Text(caption, width - caption.Length * 6 - 12, 25, Muted);
        Health(battle.Player, 12, 47, false);
        Health(battle.Enemy, width - 150, 47, true);
        p.Text("VS", width / 2 - 6, 55, new(242, 230, 173));
        string dodge = battle.ControlMode != PlayerControlMode.Manual ? "ESPACO: MANUAL" :
            battle.Player.IsManualDodging ? "ESPACO: ESQUIVA" : battle.Player.ManualDodgeCooldown > 0 ?
            "ESPACO: " + battle.Player.ManualDodgeCooldown.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "S" :
            battle.CanManualDodge ? "ESPACO: PRONTO" : "ESPACO: AGUARDE";
        p.Text(dodge, width / 2 - dodge.Length * 3, 70, battle.CanManualDodge ? BattlefieldView.Teal : Muted);

        int strip = height - 70;
        p.Rect(0, strip, width, 70, Ink);
        p.Rect(0, strip, width, 1, new(83, 127, 111));
        p.Rect(12, strip + 5, 3, 3, BattlefieldView.Teal);
        string message = battle.Message;
        int maxChars = (width - 32) / 6;
        if (message.Length > maxChars) message = message[..maxChars];
        p.Text(message, 21, strip + 4, Cream);
        int cardWidth = (width - 24 - 12) / 4;
        for (int i = 0; i < 4; i++)
        {
            var slot = battle.Player.Moves[i];
            var move = slot.Definition;
            int x = 12 + i * (cardWidth + 4), y = strip + 17;
            bool selected = battle.Player.PendingSlot == i || battle.Player.Active == slot;
            Color accent = move.Category == MoveCategory.Attribute ? new(220, 166, 187) : BattlefieldView.ElementColor(move.Element);
            p.Panel(x, y, cardWidth, 39, new(32, 57, 61), selected ? BattlefieldView.Teal : new Color(70, 100, 96));
            p.Rect(x + 1, y + 1, 2, 37, accent);
            p.Rect(x + 7, y + 6, 10, 10, accent); p.Text((i + 1).ToString(), x + 9, y + 7, Ink);
            p.Text(move.Name, x + 22, y + 7, slot.Available ? Cream : Muted);
            p.Text("PP " + slot.PP + "/" + move.PP, x + 8, y + 22, Muted);
            string status = slot.Cooldown > 0 ? slot.Cooldown.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "S" : "OK";
            p.Text(status, x + cardWidth - status.Length * 6 - 6, y + 22, slot.Available ? BattlefieldView.Teal : accent);
            p.Rect(x + 7, y + 33, cardWidth - 13, 2, new(20, 42, 47));
            p.Rect(x + 7, y + 33, (int)((cardWidth - 13) * (1 - slot.Cooldown / move.Cooldown)), 2, accent);
        }
        string mode = battle.ControlMode == PlayerControlMode.Manual ? "MANUAL WASD/SETAS MOUSE" : "AUTO";
        string toggle = battle.PendingControlMode != null ? "TAB AGENDADO" : battle.ControlMode == PlayerControlMode.Manual ? "TAB AUTO" : "TAB MANUAL";
        string action = battle.Player.State switch
        {
            BrainState.Preparing => "PREPARO", BrainState.Executing => "GOLPE", BrainState.Recovering => "RECUPERANDO",
            BrainState.Moving => "MOVENDO", BrainState.Approaching => "APROXIMANDO", BrainState.Repositioning => "REPOSICIONA",
            BrainState.Dodging => "ESQUIVA", BrainState.Defeated => "DERROTA", _ => "LIVRE"
        };
        p.Text(mode + "  " + toggle + "  " + action, 12, height - 10, Muted);
        p.Text("R REINICIAR   ESC SAIR", width - 138, height - 10, Muted);
        if (battle.Finished && showResult)
        {
            int x = width / 2 - 102, y = (height - 70) / 2 - 18;
            p.Panel(x + 2, y + 3, 204, 58, new(30, 62, 59), Ink);
            p.Panel(x, y, 204, 58, Ink, BattlefieldView.Teal);
            string result = battle.Enemy.Defeated ? "VITORIA!" : "DERROTA";
            p.Text(result, width / 2 - result.Length * 6, y + 10, Cream, 2);
            p.Text("R PARA UMA NOVA BATALHA", width / 2 - 66, y + 39, Muted);
        }
    }
    private void Health(Fighter fighter, int x, int y, bool enemy)
    {
        p.Panel(x, y, 138, 29, Ink, new(70, 111, 95));
        p.Text(fighter.Name, x + 7, y + 5, Cream);
        p.Text(enemy ? "RIVAL" : "SEU POKEMON", x + (enemy ? 101 : 67), y + 5, Muted);
        p.Text("HP", x + 7, y + 17, BattlefieldView.Teal);
        p.Rect(x + 24, y + 17, 65, 5, new(60, 78, 70));
        var hpColor = fighter.HP > fighter.MaxHP * .3 ? BattlefieldView.Teal : new Color(237, 143, 117);
        p.Rect(x + 24, y + 17, (int)(65f * fighter.HP / fighter.MaxHP), 5, hpColor);
        p.Text(fighter.HP.ToString(), x + 97, y + 16, Cream);
        int offset = 0, row = y + 30;
        foreach (var effect in fighter.Effects.OrderBy(e => e.Kind))
        {
            string text = EffectLabel(effect); int size = text.Length * 6 + 4;
            if (offset + size > 138) { offset = 0; row += 10; }
            p.Rect(x + offset, row, size, 9, Ink);
            p.Text(text, x + offset + 2, row + 1, effect.Stage > 0 ? BattlefieldView.Teal : new(242, 166, 144));
            offset += size;
        }
    }
}
