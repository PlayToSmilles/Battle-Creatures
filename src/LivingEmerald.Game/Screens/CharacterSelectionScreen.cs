using System.Globalization;
using LivingEmerald.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Pointer = System.Numerics.Vector2;

namespace LivingEmerald.Game.Screens;

// Catalogue-backed UI only. Shared textures remain owned by SpriteSet/MainMenuScreen.
internal sealed class CharacterSelectionScreen(SpeciesCatalog catalog, IReadOnlyDictionary<string, MoveDefinition> moves)
{
    private const int PageSize = 4;
    private int selected, armed = -1;
    private bool mouseDown;
    private Pointer previousPointer = new(float.NaN, float.NaN);
    public IReadOnlyList<SpeciesDefinition> Species => catalog.Species;
    public SpeciesDefinition Selected => catalog.Species[selected];
    public int Page => selected / PageSize;
    public int PageCount => (catalog.Species.Length + PageSize - 1) / PageSize;
    internal static Rectangle Row(int index) => new(16, 48 + index * 42, 156, 38);
    internal static Rectangle ConfirmButton => new(250, 234, 212, 24);
    internal static Rectangle BackButton => new(16, 234, 100, 24);
    internal static Rectangle PreviousButton => new(16, 218, 34, 12);
    internal static Rectangle NextButton => new(138, 218, 34, 12);

    public void Focus(ButtonState button, Pointer pointer)
    {
        selected = Array.FindIndex(catalog.Species.ToArray(), species => species.Id == catalog.PlayerId);
        if (selected < 0) throw new InvalidDataException("Personagem padrao ausente do catalogo.");
        armed = -1; mouseDown = button == ButtonState.Pressed; previousPointer = pointer;
    }

    public SpeciesCatalog SessionCatalog(string id)
    {
        if (!catalog.Species.Any(species => species.Id == id))
            throw new InvalidDataException("Personagem selecionado ausente do catalogo.");
        return catalog with { PlayerId = id }; // Immutable session choice; canonical defaults are untouched.
    }

    public MenuAction RouteInput(Pointer pointer, ButtonState button, IReadOnlySet<Keys> pressed, bool active)
    {
        bool down = button == ButtonState.Pressed;
        if (!active) { armed = -1; mouseDown = down; previousPointer = pointer; return MenuAction.None; }
        int hit = -1;
        for (int row = 0; row < PageSize && Page * PageSize + row < Species.Count; row++)
            if (Row(row).Contains(pointer.X, pointer.Y)) hit = Page * PageSize + row;
        int confirm = Species.Count, back = confirm + 1, previous = back + 1, next = previous + 1;
        if (ConfirmButton.Contains(pointer.X, pointer.Y)) hit = confirm;
        if (BackButton.Contains(pointer.X, pointer.Y)) hit = back;
        if (PageCount > 1 && PreviousButton.Contains(pointer.X, pointer.Y)) hit = previous;
        if (PageCount > 1 && NextButton.Contains(pointer.X, pointer.Y)) hit = next;
        if (pointer != previousPointer && hit >= 0 && hit < Species.Count) selected = hit;
        previousPointer = pointer;
        if (pressed.Contains(Keys.Up) || pressed.Contains(Keys.Left)) { selected = (selected + Species.Count - 1) % Species.Count; armed = -1; }
        if (pressed.Contains(Keys.Down) || pressed.Contains(Keys.Right)) { selected = (selected + 1) % Species.Count; armed = -1; }
        if (down && !mouseDown) { armed = hit; if (hit >= 0 && hit < Species.Count) selected = hit; }
        bool clicked = !down && mouseDown && armed >= 0 && armed == hit;
        mouseDown = down; if (!down) armed = -1;
        if (pressed.Contains(Keys.Escape) || clicked && hit == back) return MenuAction.Back;
        if (pressed.Contains(Keys.Enter) || clicked && hit == confirm) return MenuAction.Confirm;
        if (clicked && hit == previous) selected = ((Page + PageCount - 1) % PageCount) * PageSize;
        if (clicked && hit == next) selected = ((Page + 1) % PageCount) * PageSize;
        return MenuAction.None;
    }

    public void Draw(PixelCanvas canvas, Action<string, Rectangle> preview)
    {
        var ink = BattlefieldView.Ink; var cream = BattlefieldView.Cream;
        Color edge = new(85,136,125), gold = new(236,202,127);
        canvas.Text("ESCOLHA SEU PERSONAGEM", 16, 18, cream, 2);
        for (int row = 0; row < PageSize && Page * PageSize + row < Species.Count; row++)
        {
            int index = Page * PageSize + row; var species = Species[index]; var box = Row(row);
            canvas.Panel(box.X, box.Y, box.Width, box.Height, ink, index == selected ? gold : edge);
            preview(species.Id, new(box.X + 4, box.Y + 3, 34, 32));
            canvas.Text(species.Name, box.X + 42, box.Y + 10, index == selected ? gold : cream);
            canvas.Text(species.Id, box.X + 42, box.Y + 23, edge);
        }
        canvas.Text($"{Page + 1}/{PageCount}", 78, 220, cream);
        if (PageCount > 1) { canvas.Text("<", 26, 220, gold); canvas.Text(">", 150, 220, gold); }
        canvas.Panel(182, 48, 280, 182, ink, edge);
        var chosen = Selected;
        preview(chosen.Id, new(414, 54, 42, 36));
        canvas.Text(chosen.Name, 194, 59, gold, 2);
        canvas.Text(chosen.Element + (chosen.SecondaryElement is { } second ? " / " + second : ""), 194, 81, cream);
        string Number(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
        canvas.Text($"HP {chosen.MaxHP}   ATK {Number(chosen.Attack)}", 194, 101, cream);
        canvas.Text($"DEF {Number(chosen.Defense)}  SP.ATK {Number(chosen.SpecialAttack)}", 194, 115, cream);
        canvas.Text($"SP.DEF {Number(chosen.SpecialDefense)}  SPD {Number(chosen.Speed)}", 194, 129, cream);
        canvas.Text("GOLPES", 194, 150, edge);
        for (int slot = 0; slot < chosen.MoveIds.Length; slot++)
            canvas.Text($"{slot + 1}. {moves[chosen.MoveIds[slot]].Name}", 194, 164 + slot * 14, cream);
        DrawButton(BackButton, "VOLTAR / ESC"); DrawButton(ConfirmButton, "JOGAR / ENTER");
        void DrawButton(Rectangle box, string text)
        {
            canvas.Panel(box.X, box.Y, box.Width, box.Height, ink, gold);
            canvas.Text(text, box.Center.X - text.Length * 3, box.Y + 8, cream);
        }
    }
}
