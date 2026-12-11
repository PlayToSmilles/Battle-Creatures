using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LivingEmerald.Game;

internal sealed class PixelCanvas : IDisposable
{
    private readonly Texture2D pixel;
    private readonly SpriteBatch batch;
    public PixelCanvas(GraphicsDevice device, SpriteBatch spriteBatch)
    { batch = spriteBatch; pixel = new Texture2D(device, 1, 1); pixel.SetData(new[] { Color.White }); }
    public void Rect(int x, int y, int w, int h, Color color)
    { if (w > 0 && h > 0) batch.Draw(pixel, new Rectangle(x, y, w, h), color); }
    public void Panel(int x, int y, int w, int h, Color fill, Color edge)
    { Rect(x, y, w, h, edge); Rect(x + 1, y + 1, w - 2, h - 2, fill); }
    public void Ellipse(float x, float y, float rx, float ry, Color color)
    {
        for (int dy = -(int)ry; dy <= ry; dy++)
        {
            float fraction = ry == 0 ? 0 : dy / ry;
            int half = (int)(rx * MathF.Sqrt(Math.Max(0, 1 - fraction * fraction)));
            Rect((int)x - half, (int)y + dy, half * 2 + 1, 1, color);
        }
    }
    public void Ring(float x, float y, float radius, Color color, int count = 24)
    {
        for (int i = 0; i < count; i++)
        { float a = i * MathF.Tau / count; Rect((int)(x + MathF.Cos(a) * radius), (int)(y + MathF.Sin(a) * radius * .55f), 2, 1, color); }
    }
    public void Text(string text, int x, int y, Color color, int scale = 1)
    {
        foreach (char c in text.ToUpperInvariant())
        {
            string glyph = Font.TryGetValue(c, out var g) ? g : Font['?'];
            for (int row = 0; row < 7; row++) for (int col = 0; col < 5; col++)
                if (glyph[row * 5 + col] == '1') Rect(x + col * scale, y + row * scale, scale, scale, color);
            x += 6 * scale;
        }
    }
    public void Line(float x0, float y0, float x1, float y1, Color color, int thickness = 1)
    {
        int steps = Math.Max(1, (int)MathF.Ceiling(Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0))));
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            Rect((int)MathF.Round(x0 + (x1 - x0) * t), (int)MathF.Round(y0 + (y1 - y0) * t), thickness, thickness, color);
        }
    }
    public void Arc(float x, float y, float radius, float start, float end, Color color, float aspect = 1)
    {
        const int steps = 18;
        for (int i = 0; i < steps; i++)
        {
            float a = start + (end - start) * i / steps, b = start + (end - start) * (i + 1) / steps;
            Line(x + MathF.Cos(a) * radius, y + MathF.Sin(a) * radius * aspect,
                x + MathF.Cos(b) * radius, y + MathF.Sin(b) * radius * aspect, color);
        }
    }
    public void Dispose() => pixel.Dispose();

    // Original compact bitmap glyphs: no platform font or content pipeline dependency.
    private static readonly Dictionary<char, string> Font = new()
    {
        ['A']="01110100011000111111100011000110001", ['B']="11110100011000111110100011000111110",
        ['C']="01111100001000010000100001000001111", ['D']="11110100011000110001100011000111110",
        ['E']="11111100001000011110100001000011111", ['F']="11111100001000011110100001000010000",
        ['G']="01111100001000010111100011000101111", ['H']="10001100011000111111100011000110001",
        ['I']="11111001000010000100001000010011111", ['J']="00111000100001000010100101001001100",
        ['K']="10001100101010011000101001001010001", ['L']="10000100001000010000100001000011111",
        ['M']="10001110111010110101100011000110001", ['N']="10001110011010110011100011000110001",
        ['O']="01110100011000110001100011000101110", ['P']="11110100011000111110100001000010000",
        ['Q']="01110100011000110001101011001001101", ['R']="11110100011000111110101001001010001",
        ['S']="01111100001000001110000010000111110", ['T']="11111001000010000100001000010000100",
        ['U']="10001100011000110001100011000101110", ['V']="10001100011000110001100010101000100",
        ['W']="10001100011000110101101011101110001", ['X']="10001100010101000100010101000110001",
        ['Y']="10001100010101000100001000010000100", ['Z']="11111000010001000100010001000011111",
        ['0']="01110100011001110101110011000101110", ['1']="00100011000010000100001000010001110",
        ['2']="01110100010000100010001000100011111", ['3']="11110000010000101110000010000111110",
        ['4']="00010001100101010010111110001000010", ['5']="11111100001000011110000010000111110",
        ['6']="01110100001000011110100011000101110", ['7']="11111000010001000100010000100001000",
        ['8']="01110100011000101110100011000101110", ['9']="01110100011000101111000010000101110",
        [' ']="00000000000000000000000000000000000", ['-']="00000000000000011111000000000000000",
        ['/']="00001000010001000100010001000010000", [':']="00000001000010000000001000010000000",
        ['.']="00000000000000000000000000011000110", [',']="00000000000000000000001000010001000",
        ['!']="00100001000010000100001000000000100",
        ['?']="01110100010000100010001000000000100", ['+']="00000001000010011111001000010000000",
        ['%']="11001110100001000100010000101110011",
        ['>']="10000010000010000010001000100010000", ['<']="00001000100010001000001000001000001"
    };
}
