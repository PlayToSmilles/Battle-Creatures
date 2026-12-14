using Microsoft.Xna.Framework;
using V = System.Numerics.Vector2;

namespace LivingEmerald.Game.VisualEffects;

internal sealed class EffectPainter(PixelCanvas p)
{
    private static readonly HashSet<string> styles = ["rush", "water-stream", "mud", "bubbles", "voice", "tail", "leaves", "embers", "claws", "peck", "glare"];
    private static readonly HashSet<string> projectileStyles = ["water-stream", "mud", "bubbles", "leaves", "embers"];
    internal static bool Supports(string style, LivingEmerald.Core.MoveCategory category) =>
        styles.Contains(style) && (category != LivingEmerald.Core.MoveCategory.Projectile || projectileStyles.Contains(style));
    private static Color Water => new(85, 164, 218);
    private static Color Foam => new(209, 249, 246);
    private static Color Mud => new(134, 91, 57);
    private static Color Sand => new(211, 180, 121);
    private static Color Voice => new(203, 161, 218);
    private static Color Alpha(Color c, float a) => new(c.R, c.G, c.B, (int)(255 * Math.Clamp(a, 0, 1)));
    private void Dot(V v, int size, Color c) => p.Rect((int)MathF.Round(v.X), (int)MathF.Round(v.Y), size, size, c);
    private void Line(V a, V b, Color c, int thickness = 1) => p.Line(a.X, a.Y, b.X, b.Y, c, thickness);

    public void Shot(string style, V point, V direction, float age, float radius)
    {
        var side = new V(-direction.Y, direction.X);
        if (style == "water-stream")
        {
            float length = Math.Min(18, age * 150 + 2);
            var tail = point - direction * length;
            Line(tail, point, Water, 3); Line(tail + side, point + side, new(128, 217, 236), 2);
            Line(point - direction * Math.Min(length, 10), point, Foam);
            Dot(point + direction, 2, Foam);
            for (int i = 0; i < 4; i++)
            {
                float behind = i * 4 + (age * 42 % 4);
                if (behind > length + 2) continue;
                float offset = MathF.Sin(age * 33 + i * 2.2f) * (2 + i % 2);
                Dot(point - direction * behind + side * offset, 1 + i % 2, i % 2 == 0 ? Water : Foam);
            }
        }
        else if (style == "bubbles")
        {
            Bubble(point + side * MathF.Sin(age * 9) * .7f, radius - 1, 1);
            for (int i = 0; i < 2; i++)
            {
                float behind = Math.Min(age * 88, 9 + i * 6);
                if (behind < 3) continue;
                Bubble(point - direction * behind + side * (MathF.Sin(age * 10 + i * 2) * 3), 2 + i % 2, .8f);
            }
        }
        else if (style == "mud")
        {
            Dot(point - new V(3, 2), 6, new(91, 65, 47));
            p.Rect((int)point.X - 2, (int)point.Y - 3, 4, 5, Mud);
            Dot(point - new V(2, 2), 2, Sand);
            Dot(point + side * ((int)(age * 20) % 2 == 0 ? 2 : -2), 2, Mud);
            for (int i = 1; i <= 3; i++)
                if (age * 115 > i * 4) Dot(point - direction * (i * 4) + side * MathF.Sin(age * 22 + i) * 3, i == 1 ? 2 : 1, i % 2 == 0 ? Sand : Mud);
        }
        else if (style == "leaves")
        {
            Leaf(point, MathF.Atan2(direction.Y, direction.X) + MathF.Sin(age * 16) * .4f, new(154, 221, 92));
            for (int i = 1; i <= 3; i++)
                if (age * 150 > i * 4)
                    Leaf(point - direction * (i * 4) + side * MathF.Sin(age * 19 + i) * 3, age * 9 + i, new(69, 155, 73));
        }
        else if (style == "embers")
        {
            p.Ellipse(point.X, point.Y, 3, 2, new(224, 87, 49));
            p.Ellipse(point.X + direction.X, point.Y + direction.Y, 2, 1, new(255, 216, 115));
            for (int i = 1; i <= 4; i++)
                if (age * 150 > i * 3) Dot(point - direction * (i * 3) + side * MathF.Sin(age * 23 + i) * 2, 1, new(244, 143, 62));
        }
        else throw new InvalidDataException("No projectile renderer for style: " + style);
    }
    private void Leaf(V at, float angle, Color color)
    {
        var axis = new V(MathF.Cos(angle), MathF.Sin(angle));
        var side = new V(-axis.Y, axis.X);
        Line(at - axis * 3, at + axis * 3, color, 2);
        Line(at - side * 2, at + axis * 2, color);
        Line(at - axis * 2, at + axis * 2, new(207, 238, 128));
    }
    private void Bubble(V point, float r, float alpha)
    {
        p.Ellipse(point.X, point.Y, r, r, Alpha(new(106, 183, 207), alpha));
        p.Ellipse(point.X, point.Y, Math.Max(1, r - 1), Math.Max(1, r - 1), Alpha(new(161, 222, 220), alpha));
        p.Arc(point.X, point.Y, Math.Max(1, r - 1), MathF.PI, MathF.PI * 1.65f, Alpha(Foam, alpha));
        Dot(point + new V(1, 1), 1, Alpha(new(204, 241, 215), alpha));
    }
    public void Speed(V body, V direction)
    {
        var side = new V(-direction.Y, direction.X);
        foreach (int offset in new[] { -5, 0, 5 })
        {
            var end = body - direction * 7 + side * offset;
            Line(end - direction * (offset == 0 ? 6 : 4), end, Alpha(new(245, 228, 183), .8f));
        }
    }
    public void Dust(VisualEffect e)
    {
        var side = new V(-e.Direction.Y, e.Direction.X);
        for (int i = 0; i < 3; i++)
        {
            var point = e.Position - e.Direction * (2 + e.Progress * 7) + side * ((i - 1) * (2 + e.Progress * 4));
            p.Ellipse(point.X, point.Y - e.Progress * 2, 1 + (1 - e.Progress), 1, Alpha(Sand, (1 - e.Progress) * .7f));
        }
    }
    public void Mark(VisualEffect e)
    {
        float fade = Math.Min(1, (1 - e.Progress) * 2);
        p.Ellipse(e.Position.X, e.Position.Y, 5, 2, Alpha(Mud, fade * .3f));
        for (int i = 0; i < 4; i++)
            Dot(e.Position + new V((i * 7 + e.Seed) % 11 - 5, (i * 3 + e.Seed) % 5 - 2), 1, Alpha(Sand, fade * .5f));
    }
    public void Burst(VisualEffect e)
    {
        var point = e.Position; float t = e.Progress, fade = 1 - t;
        float angle = MathF.Atan2(e.Direction.Y, e.Direction.X);
        if (e.Kind is "number" or "effectiveness")
        {
            int x = (int)point.X - e.Text.Length * 3, y = (int)(point.Y - 15 - t * 11);
            p.Text(e.Text, x + 1, y + 1, Alpha(BattlefieldView.Ink, fade));
            p.Text(e.Text, x, y, Alpha(BattlefieldView.Cream, fade)); return;
        }
        if (e.Kind == "stat")
        {
            var c = e.Stage > 0 ? BattlefieldView.Teal : e.Stage < 0 ? new Color(242, 191, 159) : BattlefieldView.Cream;
            var at = point + new V(0, -10 - t * 5);
            p.Text(e.Text, (int)at.X - e.Text.Length * 3, (int)at.Y - 6, Alpha(c, fade));
            for (int i = 0; i < (!e.StageChanged || e.Stage == 0 ? 0 : 2); i++)
            {
                int sign = e.Stage > 0 ? -1 : 1;
                Line(at + new V(-3, i * 3 * sign), at + new V(0, (2 + i * 3) * sign), Alpha(c, fade));
                Line(at + new V(0, (2 + i * 3) * sign), at + new V(3, i * 3 * sign), Alpha(c, fade));
            }
            return;
        }
        if (e.Kind is "breath" or "sound")
        {
            int waves = e.Kind == "breath" ? 1 : 3;
            for (int i = 0; i < waves; i++)
            {
                float r = 3 + t * (e.Kind == "breath" ? 5 : 19) - i * 4;
                if (r < 2) continue;
                p.Arc(point.X, point.Y, r, angle - .85f, angle + .85f, Alpha(i % 2 == 0 ? Voice : new(240, 199, 211), fade));
            }
            return;
        }
        if (e.Kind == "arc")
        {
            float sweep = angle + MathF.PI + (t - .5f) * 2;
            p.Arc(point.X, point.Y, 8, sweep - .75f, sweep + .25f, Alpha(new(247, 221, 172), fade), .8f);
            p.Arc(point.X, point.Y, 6, sweep - .7f, sweep + .15f, Alpha(new(218, 174, 140), fade), .8f);
            return;
        }
        if (e.Kind == "glare")
        {
            var side = new V(-e.Direction.Y, e.Direction.X);
            var front = point + e.Direction * (t * 12);
            for (int i = -1; i <= 1; i += 2)
            {
                var eye = front + side * (i * 4);
                Line(eye - e.Direction * 2, eye + e.Direction * (4 + t * 6), Alpha(new(239, 180, 124), fade));
                Dot(eye, 2, Alpha(new(255, 229, 164), fade));
            }
            return;
        }
        if (e.Kind == "muzzle")
        {
            var color = e.Style == "mud" ? Sand : e.Style == "leaves" ? new Color(154, 221, 92) :
                e.Style == "embers" ? new Color(255, 183, 91) : Foam;
            Line(point - new V(-e.Direction.Y, e.Direction.X) * (2 + t), point + new V(-e.Direction.Y, e.Direction.X) * (2 + t), Alpha(color, fade));
            return;
        }
        if (e.Style is "leaves" or "embers")
        {
            for (int i = 0; i < 6; i++)
            {
                float a = i * MathF.Tau / 6 + e.Seed * .2f;
                var particle = point + new V(MathF.Cos(a), MathF.Sin(a)) * (2 + t * 12);
                if (e.Style == "leaves") Leaf(particle, a + t * 3, Alpha(new(117, 194, 83), fade));
                else Dot(particle + new V(0, -t * 4), i % 2 + 1, Alpha(i % 2 == 0 ? new(255, 214, 115) : new(231, 101, 51), fade));
            }
            return;
        }
        if (e.Style is "claws" or "peck")
        {
            var axis = e.Direction == V.Zero ? V.UnitX : e.Direction;
            var side = new V(-axis.Y, axis.X);
            if (e.Style == "claws")
                for (int i = -1; i <= 1; i++)
                {
                    var at = point + side * i * 4;
                    Line(at - axis * (5 + t * 3) - side * 2, at + axis * 4 + side * 2, Alpha(Foam, fade));
                }
            else
            {
                var tip = point + axis * (4 + t * 5);
                Line(point - axis * 4 + side * 3, tip, Alpha(new(252, 224, 167), fade));
                Line(point - axis * 4 - side * 3, tip, Alpha(Foam, fade));
            }
            return;
        }
        if (e.Style == "bubbles")
        {
            float r = e.Kind == "fade" ? 5 * fade : 5 + t * 6;
            for (int i = 0; i < 4; i++)
                p.Arc(point.X, point.Y, r, i * MathF.PI / 2 + .1f, i * MathF.PI / 2 + .8f, Alpha(Foam, fade));
            if (e.Kind != "fade") for (int i = 0; i < 4; i++)
            { float a = i * MathF.PI / 2 + .5f; Bubble(point + new V(MathF.Cos(a), MathF.Sin(a)) * (4 + t * 7), 1, fade); }
            return;
        }
        if (e.Style == "rush")
        {
            for (int i = 0; i < 6; i++)
            {
                var ray = new V(MathF.Cos(i * MathF.Tau / 6), MathF.Sin(i * MathF.Tau / 6));
                Line(point + ray * (2 + t * 6), point + ray * (5 + t * 7), Alpha(i % 2 == 0 ? Foam : Sand, fade));
            }
            return;
        }
        bool mud = e.Style == "mud";
        int count = e.Kind == "fade" ? 5 : 9;
        for (int i = 0; i < count; i++)
        {
            float a = i * MathF.Tau / count + (e.Seed % 5) * .3f;
            float distance = 2 + t * (e.Kind == "fade" ? 6 : 13);
            var splash = point + new V(MathF.Cos(a) * distance, MathF.Sin(a) * distance * .65f - MathF.Sin(t * MathF.PI) * 4 + t * t * 5);
            Dot(splash, i % 3 == 0 && t < .6f ? 2 : 1, Alpha(mud ? (i % 2 == 0 ? Mud : Sand) : (i % 2 == 0 ? Water : Foam), fade));
        }
        if (e.Kind == "impact" && !mud && t < .35f)
        { Line(point + new V(-3, 0), point + new V(3, 0), Alpha(Foam, fade)); Line(point + new V(0, -3), point + new V(0, 3), Alpha(Foam, fade)); }
    }
}
