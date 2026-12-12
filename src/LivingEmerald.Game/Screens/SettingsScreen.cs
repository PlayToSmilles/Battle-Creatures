using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Pointer = System.Numerics.Vector2;

namespace LivingEmerald.Game.Screens;

// Concrete preferences editor; does not own the menu, graphics device, combat or persistence.
internal sealed class SettingsScreen
{
    public PlayerSettings Draft { get; private set; } = new();
    public string Message { get; private set; } = "";
    public int Category { get; private set; }
    public int Focused { get; private set; }
    private int armed = -1, hovered = -1;
    private bool mouseDown;
    private Pointer previousPointer;
    private int[] scales = [1,2,3,4];
    // Focus IDs: tabs 0..2, fields 3..4, Apply/Defaults/Back 5..7.
    internal static Rectangle Box(int id) => id switch
    {
        < 3 => new(30 + id * 140, 52, 136, 24),
        3 => new(40, 91, 400, 28), 4 => new(40, 127, 400, 28),
        _ => new(30 + (id - 5) * 140, 217, 136, 24)
    };
    public void Open(PlayerSettings active, int[] supportedScales, ButtonState button, Pointer pointer, string message = "")
    {
        Draft = active; scales = supportedScales; Category = Focused = 0;
        Message = message; armed = hovered = -1; mouseDown = button == ButtonState.Pressed; previousPointer = pointer;
    }
    public string Apply(Func<PlayerSettings, string> apply)
    {
        try
        {
            Draft.Validate();
            if (!scales.Contains(Draft.WindowScale)) throw new InvalidDataException("Escala indisponivel neste monitor.");
            Message = apply(Draft);
        }
        catch (Exception error) when (error is InvalidDataException or ArgumentException) { Message = "CONFIGURACAO INVALIDA"; }
        return Message;
    }
    public MenuAction RouteInput(Pointer pointer, ButtonState button, IReadOnlySet<Keys> keys, bool active, Func<PlayerSettings,string> apply)
    {
        bool down = button == ButtonState.Pressed;
        if (!active) { armed = hovered = -1; mouseDown = down; return MenuAction.None; }
        int[] ids = Category == 2 ? [0,1,2,5,6,7] : [0,1,2,3,4,5,6,7];
        int hit = ids.FirstOrDefault(id => Box(id).Contains(pointer.X,pointer.Y), -1);
        if (pointer != previousPointer) { hovered = hit; if (hit >= 0) Focused = hit; previousPointer = pointer; }
        if (keys.Contains(Keys.Down) || keys.Contains(Keys.Up) || keys.Contains(Keys.Tab))
        {
            int index = Array.IndexOf(ids,Focused);
            Focused = ids[(index + (keys.Contains(Keys.Up) ? ids.Length - 1 : 1)) % ids.Length];
            armed = hovered = -1;
        }
        if (down && !mouseDown) { armed = hit; if (hit >= 0) Focused = hit; }
        bool clicked = !down && mouseDown && armed >= 0 && armed == hit;
        mouseDown = down; if (!down) armed = -1;
        if (keys.Contains(Keys.Escape)) return MenuAction.Back;
        int step = keys.Contains(Keys.Left) ? -1 : keys.Contains(Keys.Right) ? 1 : 0;
        if (clicked && Focused == 4 && pointer.X >= 378 && pointer.X < 410) step = -1;
        bool activate = clicked || keys.Contains(Keys.Enter);
        if (Focused < 3 && (activate || step != 0))
        { Category = Focused = (Focused + step + 3) % 3; Message = ""; }
        else if (Focused is 3 or 4 && (activate || step != 0)) Edit(step == 0 ? 1 : step);
        else if (activate && Focused == 5) Apply(apply);
        else if (activate && Focused == 6)
        { Draft = new PlayerSettings() with { WindowScale = scales.Where(s => s <= 3).DefaultIfEmpty(1).Max() }; Message = "PADROES NO RASCUNHO; APLIQUE PARA CONFIRMAR"; }
        else if (activate && Focused == 7) return MenuAction.Back;
        return MenuAction.None;
    }
    private void Edit(int step)
    {
        Message = "RASCUNHO NAO APLICADO";
        if (Category == 0)
            Draft = Focused == 3 ? Draft with { SoundEnabled = !Draft.SoundEnabled }
                : Draft with { VolumePercent = Math.Clamp(Draft.VolumePercent + step * 10,0,100) };
        else if (Category == 1)
        {
            if (Focused == 3) Draft = Draft with { Fullscreen = !Draft.Fullscreen };
            else if (scales.Length > 0)
                Draft = Draft with { WindowScale = scales[(Array.IndexOf(scales,Draft.WindowScale) + step + scales.Length) % scales.Length] };
        }
    }
    public void Draw(PixelCanvas canvas, int width, int height)
    {
        var ink = BattlefieldView.Ink; var cream = BattlefieldView.Cream; Color gold = new(236,202,127), edge = new(85,136,125);
        canvas.Rect(0,0,width,height,new Color(10,25,31,205));
        canvas.Panel(18,12,444,246,ink,edge);
        canvas.Text("CONFIGURACOES",30,25,cream,2);
        string[] tabs = ["AUDIO","VIDEO","CONTROLES"];
        for (int id = 0; id < 3; id++) Button(id,tabs[id],id == Category);
        if (Category == 0)
        {
            Button(3,"EFEITOS SONOROS   " + (Draft.SoundEnabled ? "ATIVADOS" : "DESATIVADOS"));
            Button(4,$"VOLUME GERAL      {Draft.VolumePercent}%");
            Arrows();
            canvas.Text("NA ARENA: F2 SOM   F3/F4 VOLUME",40,170,edge);
        }
        else if (Category == 1)
        {
            Button(3,"MODO             " + (Draft.Fullscreen ? "TELA CHEIA" : "JANELA"));
            Button(4,$"ESCALA DA JANELA  {Draft.WindowScale}X");
            Arrows();
            canvas.Text("ESCALAS COMPATIVEIS: " + string.Join(" ",scales.Select(s => s + "X")),40,166,cream);
            canvas.Text("TELA CHEIA MANTEM ESCALA INTEIRA E BORDAS",40,180,edge);
        }
        else
        {
            string[] controls = ["WASD/SETAS: MOVER   MOUSE: MIRA", "1-4: GOLPES   SPACE: ESQUIVA", "TAB: MANUAL/AUTONOMO   R: REINICIAR", "ESC: RETORNAR / DIAGNOSTICO: SAIR", "F2: SOM   F3/F4: VOLUME", "F1: LAB / MODO --DEVELOPER-LAB"];
            for (int i=0;i<controls.Length;i++) canvas.Text(controls[i],40,90+i*16,cream);
        }
        string message = Message.Length > 68 ? Message[..68] : Message;
        canvas.Text(message,30,199,gold);
        Button(5,"APLICAR"); Button(6,"RESTAURAR PADRAO"); Button(7,"VOLTAR / ESC");
        canvas.Text("SETAS: FOCO/AJUSTE   ENTER: ACAO   MOUSE: CLICAR",30,247,edge);
        void Arrows()
        {
            canvas.Panel(378,130,30,22,ink,edge); canvas.Text("<",390,137,gold);
            canvas.Panel(410,130,28,22,ink,edge); canvas.Text(">",421,137,gold);
        }
        void Button(int id, string label, bool selected = false)
        {
            var box = Box(id); bool focus = Focused == id;
            canvas.Panel(box.X,box.Y,box.Width,box.Height,armed == id && mouseDown ? new(50,81,77) : ink,
                focus || selected ? gold : hovered == id ? cream : edge);
            canvas.Text(label,box.X+8,box.Y+(box.Height-7)/2,focus || selected ? gold : cream);
        }
    }
}
