using LivingEmerald.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using V = System.Numerics.Vector2;
using Matrix3x2 = System.Numerics.Matrix3x2;

namespace LivingEmerald.Game;

internal sealed class BattlefieldView(PixelCanvas canvas, SpriteBatch batch, int width, int height)
{
    private readonly PixelCanvas p = canvas;
    public static Color Ink => new(21, 44, 49);
    public static Color Cream => new(242, 236, 208);
    public static Color Teal => new(93, 217, 185);
    public void Ground(Battle battle)
    {
        int bottom = height - 70;
        p.Rect(0, 40, width, bottom - 40, new(97, 153, 87));
        for (int y = 40; y < bottom; y += 16)
            for (int x = 0; x < width; x += 16)
            {
                int hash = unchecked(x * 73856093 ^ y * 19349663);
                bool clearing = MathF.Pow((x + 8 - width * .5f) / (width * .34f), 2) + MathF.Pow((y + 8 - (bottom + 82) * .5f) / 45, 2) < 1;
                Color ground = clearing ? new(155 + (hash & 3), 174 + (hash & 3), 109) :
                    new Color(96 + (hash & 7), 151 + (hash & 7), 85 + (hash & 3));
                p.Rect(x, y, 16, 16, ground);
                if (!clearing)
                {
                    int gx = x + 3 + ((hash >> 3) & 7), gy = y + 4 + ((hash >> 7) & 7);
                    p.Rect(gx, gy, 1, 3, new(71, 126, 76)); p.Rect(gx - 2, gy - 1, 1, 2, new(78, 135, 78));
                    p.Rect(gx + 2, gy - 1, 1, 2, new(133, 176, 99));
                    if ((hash & 31) == 0) { p.Rect(x + 9, y + 5, 2, 2, new(237, 221, 141)); p.Rect(x + 10, y + 4, 1, 1, Cream); }
                }
                else if ((hash & 7) == 0) p.Rect(x + 5, y + 9, 2, 1, new(131, 156, 95));
            }
        // Low wooden boundary: decorative fence follows the collision bounds.
        int fenceY = (int)battle.World.Bounds.Bottom - 3;
        p.Rect(13, fenceY, width - 26, 3, new(105, 103, 66));
        p.Rect(13, fenceY - 1, width - 26, 1, new(193, 179, 117));
        for (int x = 14; x < width - 12; x += 32)
        { p.Rect(x, fenceY - 5, 3, 10, new(100, 94, 62)); p.Rect(x, fenceY - 5, 2, 2, new(218, 199, 134)); }
        p.Rect(12, 78, 3, fenceY - 76, new(80, 120, 72)); p.Rect(width - 15, 78, 3, fenceY - 76, new(80, 120, 72));
        foreach (var actor in new[] { battle.Player, battle.Enemy })
        {
            p.Ellipse(actor.Position.X, actor.Position.Y, 10, 3, new(72, 111, 64));
            if (actor.State == BrainState.Preparing && actor.Active is { } active)
            {
                var c = ElementColor(active.Definition.Element);
                p.Ring(actor.Position.X, actor.Position.Y, 12 + actor.PhaseTime * 10, c);
                if (active.Definition.Category != MoveCategory.Attribute)
                    for (int i = 2; i < 7; i++)
                        p.Rect((int)(actor.Position.X + actor.IntendedAim.X * i * 6), (int)(actor.Position.Y + actor.IntendedAim.Y * i * 6) - 1, 2, 2, c);
            }
        }
    }

    public void Entities(Battle battle, IReadOnlyDictionary<string, SpriteSet> sprites,
        IEnumerable<(float Y, Action Draw)>? extraDraws = null, Func<string, float>? flash = null)
    {
        var draws = new List<(float Y, Action Draw)>();
        foreach (var obstacle in battle.World.Obstacles)
        {
            var box = obstacle;
            draws.Add((box.Bottom, () => Rock(box)));
        }
        foreach (var actor in new[] { battle.Player, battle.Enemy })
        {
            var creature = actor;
            draws.Add((creature.Position.Y, () =>
            {
                var head = sprites[creature.SpeciesId].Draw(batch, creature, flash?.Invoke(creature.CombatantId) ?? 0);
                if (creature == battle.Player && !creature.Defeated)
                {
                    int x = (int)head.X, y = (int)head.Y - 9;
                    p.Rect(x - 2, y, 5, 1, Teal); p.Rect(x - 1, y + 1, 3, 1, Teal); p.Rect(x, y + 2, 1, 1, Teal);
                }
                if (creature.Effects.Count > 0 && !creature.Defeated)
                    p.Text("-", (int)head.X + 8, (int)head.Y - 4, new(228, 154, 184));
            }));
        }
        if (extraDraws != null) draws.AddRange(extraDraws);
        foreach (var item in draws.OrderBy(x => x.Y)) item.Draw();
    }

    private void Rock(Box box)
    {
        int x = (int)box.X, y = (int)box.Y;
        p.Ellipse(x + box.Width / 2, box.Bottom, box.Width / 2 + 3, 3, new(65, 105, 67));
        p.Rect(x + 2, y - 6, (int)box.Width - 4, (int)box.Height + 5, new(86, 109, 105));
        p.Rect(x, y - 2, (int)box.Width, (int)box.Height - 1, new(86, 109, 105));
        p.Rect(x + 3, y - 5, (int)box.Width - 7, 3, new(163, 178, 147));
        p.Rect(x + 3, y - 2, 4, 4, new(135, 157, 135));
        p.Rect(x + (int)box.Width - 5, y + 2, 3, (int)box.Height - 4, new(66, 92, 89));
        p.Rect(x + 1, (int)box.Bottom - 2, (int)box.Width - 2, 3, new(86, 134, 76));
    }

    public static Color ElementColor(Element element) => element switch
    { Element.Water => new(132, 222, 237), Element.Ground => new(213, 171, 101), _ => new(240, 216, 152) };

    public void AimMarker(Battle battle, V? pointer)
    {
        if (battle.ControlMode != PlayerControlMode.Manual || battle.Finished || pointer is not { } point) return;
        var actor = battle.Player;
        float halfAngle = battle.Accuracy.HalfAngleRadians(actor.Stage(AttributeKind.Accuracy));
        var aim = point - actor.Position;
        if (halfAngle > 0 && aim.LengthSquared() > 1 && actor.Moves.Any(slot => slot.Definition.Category == MoveCategory.Projectile))
        {
            var ray = V.Normalize(aim) * Math.Min(aim.Length(), 62);
            var edge = new Color(248, 228, 132, 145);
            DrawEdge(V.Transform(ray, Matrix3x2.CreateRotation(-halfAngle)));
            DrawEdge(V.Transform(ray, Matrix3x2.CreateRotation(halfAngle)));
            p.Text("ACC", (int)point.X + 7, (int)point.Y + 7, edge);

            void DrawEdge(V offset) => p.Line(actor.Position.X, actor.Position.Y, actor.Position.X + offset.X, actor.Position.Y + offset.Y, edge);
        }
        int x = (int)MathF.Round(point.X), y = (int)MathF.Round(point.Y);
        var color = battle.Player.Active == null ? Teal : new Color(240, 216, 152);
        p.Rect(x - 5, y, 3, 1, color); p.Rect(x + 3, y, 3, 1, color);
        p.Rect(x, y - 5, 1, 3, color); p.Rect(x, y + 3, 1, 3, color);
        p.Rect(x, y, 1, 1, Cream);
    }
}
