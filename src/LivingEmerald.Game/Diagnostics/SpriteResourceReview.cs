using System.Text.Json;
using LivingEmerald.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LivingEmerald.Game.Diagnostics;

// Opt-in contact sheets: the real SpriteSet/PNG/anchors, without species registration or a Battle.
internal static class SpriteResourceReview
{
    internal static void Capture(GraphicsDevice device, SpriteBatch batch, PixelCanvas canvas,
        string assets, string capture, string? report)
    {
        string folder = Path.GetDirectoryName(capture)!;
        Directory.CreateDirectory(folder);
        string prefix = Path.Combine(folder, Path.GetFileNameWithoutExtension(capture));
        var results = new List<object>();
        string[] directions = ["S", "SE", "E", "NE", "N", "NW", "W", "SW"];
        foreach (string id in new[] { "0258", "0007", "0252", "0255" })
        {
            string spriteFolder = SpeciesData.ResolveAsset(assets, "sprites/" + id);
            using var sprites = new SpriteSet(device, spriteFolder, SpeciesData.ResolveAsset(spriteFolder, "AnimData.xml"));
            var images = new List<string>();
            if (id is "0252" or "0255")
            {
                const int cell = 96, margin = 104, top = 64;
                Render("directions", margin + SpriteSet.RequiredAnimations.Length * cell, top + 8 * cell, () =>
                {
                    for (int column = 0; column < SpriteSet.RequiredAnimations.Length; column++)
                    {
                        string name = SpriteSet.RequiredAnimations[column];
                        var clip = sprites.Clips[name];
                        int x = margin + column * cell;
                        canvas.Text(name, x, 30, Color.White);
                        canvas.Text(">" + clip.ResourceName, x, 42, Color.LightGray);
                        for (int direction = 0; direction < 8; direction++)
                        {
                            int y = top + direction * cell;
                            if (column == 0) canvas.Text(directions[direction], 12, y + 32, Color.White);
                            Draw(name, clip.HitFrame ?? 0, direction, new(x + 40, y + 76));
                        }
                    }
                });
                int longest = SpriteSet.RequiredAnimations.Max(name => sprites.Clips[name].Ticks.Length);
                Render("frames", margin + longest * cell, top + SpriteSet.RequiredAnimations.Length * cell, () =>
                {
                    for (int row = 0; row < SpriteSet.RequiredAnimations.Length; row++)
                    {
                        string name = SpriteSet.RequiredAnimations[row];
                        var clip = sprites.Clips[name];
                        int y = top + row * cell;
                        canvas.Text(name, 8, y + 24, Color.White);
                        canvas.Text(">" + clip.ResourceName, 8, y + 36, Color.LightGray);
                        for (int frame = 0; frame < clip.Ticks.Length; frame++)
                        {
                            int x = margin + frame * cell;
                            canvas.Text($"{frame} / {clip.Ticks[frame]}T", x, y + 3,
                                clip.HitFrame == frame ? Color.Yellow : Color.LightGray);
                            Draw(name, frame, 2, new(x + 40, y + 76));
                        }
                    }
                });

                void Draw(string name, int frame, int direction, Vector2 foot)
                {
                    var anchors = sprites.DrawFrame(batch, name, frame, direction, foot);
                    canvas.Line(foot.X - 7, foot.Y, foot.X + 7, foot.Y, Color.Lime);
                    canvas.Line(foot.X, foot.Y - 4, foot.X, foot.Y + 4, Color.Lime);
                    canvas.Rect((int)anchors.Head.X - 1, (int)anchors.Head.Y - 1, 3, 3, Color.Cyan);
                    canvas.Rect((int)anchors.Center.X - 1, (int)anchors.Center.Y - 1, 3, 3, Color.Orange);
                }

                void Render(string kind, int width, int height, Action draw)
                {
                    string path = $"{prefix}.{id}.{kind}.png";
                    if (File.Exists(path)) throw new IOException("Preserving existing review: " + path);
                    using var target = new RenderTarget2D(device, width, height);
                    device.SetRenderTarget(target); device.Clear(new Color(32, 43, 55));
                    batch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.NonPremultiplied);
                    canvas.Text($"{id} / {kind} / GREEN FEET - CYAN HEAD - ORANGE CENTER", 8, 8, Color.White);
                    draw(); batch.End(); device.SetRenderTarget(null);
                    using var output = new FileStream(path, FileMode.CreateNew);
                    target.SaveAsPng(output, width, height); images.Add(Path.GetFileName(path));
                }
            }
            results.Add(new { species = id, sheets = sprites.ResourceChecks, images,
                logicalShoot = sprites.Clips["Shoot"].Name, physicalShoot = sprites.Clips["Shoot"].ResourceName });
        }
        string jsonPath = report ?? prefix + ".json";
        Directory.CreateDirectory(Path.GetDirectoryName(jsonPath)!);
        using var json = new FileStream(jsonPath, FileMode.CreateNew);
        JsonSerializer.Serialize(json, new { mode = "sprite-review", canonicalBattleCreated = false, results },
            new JsonSerializerOptions { WriteIndented = true });
    }
}
