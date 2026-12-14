using LivingEmerald.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Pointer = System.Numerics.Vector2;

namespace LivingEmerald.Game.Screens;

// Root menu only; covered selection is retained while another concrete screen owns input.
internal sealed class MainMenuScreen : IDisposable
{
    private Texture2D? background, buttons, logo;
    private int selected, hovered = -1, armed = -1;
    private bool mouseDown;
    private Pointer previousPointer = new(float.NaN, float.NaN);
    private GameScreen page = GameScreen.MainMenu;
    private int mainSelection;
    public int Selected => selected;
    public int Hovered => hovered;
    public int Pressed => armed;
    internal static Rectangle Button(int width, int height, int index) =>
        new(width / 2 - 100, height / 2 - 20 + index * 32, 200, 26);

    public void Load(GraphicsDevice device, string assets)
    {
        try
        {
            background = Read("background.png", 480, 270, required: true);
            buttons = Read("buttons.png", 200, 104, required: true);
            logo = Read("logo.png", 360, 54, required: false);
        }
        catch { Dispose(); throw; }
        Texture2D? Read(string name, int width, int height, bool required)
        {
            string relative = "ui/menu/" + name;
            if (!required && !File.Exists(Path.Combine(assets, "ui", "menu", name))) return null;
            var texture = Texture2D.FromFile(device, SpeciesData.ResolveAsset(assets, relative));
            if (texture.Width == width && texture.Height == height) return texture;
            texture.Dispose(); throw new InvalidDataException($"{relative}: use {width}x{height} pixels.");
        }
    }

    public void ResetMainSelection() => mainSelection = selected = 0;
    public void Focus(GameScreen screen, ButtonState button, Pointer? pointer = null)
    {
        if (page == GameScreen.MainMenu) mainSelection = selected;
        page = screen;
        armed = hovered = -1; selected = screen == GameScreen.MainMenu ? mainSelection : 0;
        mouseDown = button == ButtonState.Pressed;
        previousPointer = pointer ?? new(float.NaN, float.NaN);
    }

    public MenuAction RouteInput(GameScreen screen, int width, int height, Pointer pointer,
        ButtonState button, IReadOnlySet<Keys> pressed, bool active)
    {
        bool down = button == ButtonState.Pressed;
        if (!active) { armed = hovered = -1; mouseDown = down; return MenuAction.None; }
        if (screen != GameScreen.MainMenu) return MenuAction.None;
        int count = 3;
        int hit = -1;
        for (int i = 0; i < count; i++)
            if (Button(width,height,i).Contains(pointer.X,pointer.Y)) hit = i;
        if (pointer != previousPointer)
        {
            hovered = hit;
            if (hit >= 0) selected = hit;
            previousPointer = pointer;
        }
        if (pressed.Contains(Keys.Up) || pressed.Contains(Keys.Down))
        {
            selected = (selected + (pressed.Contains(Keys.Down) ? 1 : count - 1)) % count;
            hovered = -1; armed = -1;
        }
        if (down && !mouseDown) { armed = hit; if (hit >= 0) selected = hit; }
        bool clicked = !down && mouseDown && armed >= 0 && armed == hit;
        mouseDown = down;
        if (!down) armed = -1;
        if (pressed.Contains(Keys.Escape)) return MenuAction.None;
        if (!clicked && !pressed.Contains(Keys.Enter)) return MenuAction.None;
        return selected switch { 0 => MenuAction.Start, 1 => MenuAction.Settings, _ => MenuAction.Quit };
    }

    public void DrawBackground(SpriteBatch batch, int width, int height)
    {
        int cover = Math.Max(1, Math.Max((width + 479) / 480, (height + 269) / 270));
        batch.Draw(background!, new Rectangle((width - 480 * cover) / 2, (height - 270 * cover) / 2, 480 * cover, 270 * cover), Color.White);
    }

    public void Draw(PixelCanvas canvas, SpriteBatch batch, GameScreen screen, int width, int height)
    {
        DrawBackground(batch, width, height);
            if (logo != null) batch.Draw(logo, new Vector2(width / 2 - 180, 32), Color.White);
            else
            {
                string title = "BATTLE-CREATURES";
                canvas.Text(title, width / 2 - title.Length * 9 + 2, 47, BattlefieldView.Ink, 3);
                Text(title, 44, 3, BattlefieldView.Cream);
            }
            Text("UMA NOVA JORNADA", 82, 1, new(233,213,164));
        string[] labels = ["INICIAR JOGO", "CONFIGURACOES", "SAIR"];
        for (int i = 0; i < labels.Length; i++)
        {
            var box = Button(width,height,i);
            int currentSelection = screen == GameScreen.MainMenu && page == GameScreen.Settings ? mainSelection : selected;
            bool focused = screen == page;
            int style = focused && armed == i && mouseDown ? 3 : focused && hovered == i ? 2 : currentSelection == i ? 1 : 0;
            batch.Draw(buttons!, box, new Rectangle(0, style * 26, 200, 26), Color.White);
            canvas.Text(labels[i], box.Center.X - labels[i].Length * 3, box.Y + 9 + (style == 3 ? 1 : 0), BattlefieldView.Cream);
            if (currentSelection == i) canvas.Text(">", box.X + 12, box.Y + 9, new(236,202,127));
        }
        Text("SETAS / ENTER OU MOUSE", height - 24, 1, BattlefieldView.Cream);
        canvas.Text("V0.2.0 / DEV", width - 86, height - 11, new(177,198,170));
        void Text(string text, int y, int scale, Color color) => canvas.Text(text, width / 2 - text.Length * 3 * scale, y, color, scale);
    }

    public void Dispose() { background?.Dispose(); buttons?.Dispose(); logo?.Dispose(); }
}
