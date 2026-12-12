using LivingEmerald.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LivingEmerald.Game.VisualEffects;
using NVector2 = System.Numerics.Vector2;

namespace LivingEmerald.Game;

internal sealed class SpriteSet : IDisposable
{
    private readonly Dictionary<string, Sheet> sheets = [];
    private readonly Dictionary<string, (string Animation, double Clock)> playback = [];
    private readonly Rectangle previewSource;
    internal static readonly string[] RequiredAnimations = ["Idle", "Walk", "Attack", "Shoot", "Hurt", "Faint", "Charge"];
    public Dictionary<string, AnimationClip> Clips { get; }
    public HashSet<string> ObservedAnimations { get; } = [];
    public HashSet<int> ObservedDirections { get; } = [];
    internal sealed record SheetCheck(string Name, string ResourceName, int Width, int Height, int Frames,
        int Directions, int HeadFallbacks, int CenterFallbacks);
    internal List<SheetCheck> ResourceChecks { get; } = [];

    public SpriteSet(GraphicsDevice device, string folder, string animationPath)
    {
        Clips = AnimationClip.Load(animationPath);
        try
        {
            foreach (string name in RequiredAnimations)
            {
                if (!Clips.TryGetValue(name, out var clip)) throw new InvalidDataException("Missing required animation: " + name);
                var texture = Texture2D.FromFile(device, SpeciesData.ResolveAsset(folder, clip.ResourceName + "-Anim.png"));
                try
                {
                    using var shadow = Texture2D.FromFile(device, SpeciesData.ResolveAsset(folder, clip.ResourceName + "-Shadow.png"));
                    using var offsets = Texture2D.FromFile(device, SpeciesData.ResolveAsset(folder, clip.ResourceName + "-Offsets.png"));
                    int rows = ValidateDimensions(clip, texture.Width, texture.Height, shadow.Width, shadow.Height, offsets.Width, offsets.Height);
                    var shadowPixels = new Color[shadow.Width * shadow.Height]; shadow.GetData(shadowPixels);
                    var offsetPixels = new Color[offsets.Width * offsets.Height]; offsets.GetData(offsetPixels);
                    var markers = ReadAnchors(clip, rows, shadowPixels, offsetPixels);
                    ResourceChecks.Add(new(name, clip.ResourceName, clip.Width, clip.Height, clip.Ticks.Length,
                        rows, markers.HeadFallbacks, markers.CenterFallbacks));
                    var pixels = new Color[texture.Width * texture.Height]; texture.GetData(pixels);
                    if (name == "Idle") previewSource = VisibleFrame(pixels, texture.Width, clip.Width, clip.Height);
                    var silhouette = new Texture2D(device, texture.Width, texture.Height); silhouette.SetData(FlashPixels(pixels));
                    sheets[name] = new(texture, silhouette, clip, rows, markers.Feet, markers.Heads, markers.Centers);
                }
                catch { texture.Dispose(); throw; }
            }
        }
        catch { Dispose(); throw; }
    }

    internal static int ValidateDimensions(AnimationClip clip, int width, int height,
        int shadowWidth, int shadowHeight, int offsetWidth, int offsetHeight)
    {
        if (clip.Width <= 0 || clip.Height <= 0 || width != (long)clip.Width * clip.Ticks.Length ||
            height <= 0 || height % clip.Height != 0)
            throw new InvalidDataException("Spritesheet does not match XML: " + clip.Name);
        int rows = height / clip.Height;
        if (rows != 1 && rows != 8) throw new InvalidDataException("Unsupported direction layout: " + clip.Name);
        if (shadowWidth != width || shadowHeight != height || offsetWidth != width || offsetHeight != height)
            throw new InvalidDataException("Offset/shadow dimensions mismatch: " + clip.Name);
        return rows;
    }

    internal sealed record SheetAnchors(Vector2[,] Feet, Vector2[,] Heads, Vector2[,] Centers, int HeadFallbacks, int CenterFallbacks);

    internal static SheetAnchors ReadAnchors(AnimationClip clip, int rows, Color[] shadow, Color[] offsets)
    {
        int width = checked(clip.Width * clip.Ticks.Length), size = checked(width * clip.Height * rows);
        if (rows is not (1 or 8) || shadow.Length != size || offsets.Length != size)
            throw new InvalidDataException("Invalid marker pixel buffer: " + clip.Name);
        var feet = new Vector2[rows, clip.Ticks.Length];
        var heads = new Vector2[rows, clip.Ticks.Length];
        var centers = new Vector2[rows, clip.Ticks.Length];
        int headFallbacks = 0, centerFallbacks = 0;
        for (int row = 0; row < rows; row++)
            for (int frame = 0; frame < clip.Ticks.Length; frame++)
            {
                Vector2 foot = new(clip.Width / 2f, clip.Height / 2f), head = foot, center = foot;
                bool foundFoot = false, foundHead = false, foundCenter = false;
                for (int y = 0; y < clip.Height; y++)
                    for (int x = 0; x < clip.Width; x++)
                    {
                        int index = (row * clip.Height + y) * width + frame * clip.Width + x;
                        var s = shadow[index]; var p = offsets[index];
                        if (s.A == 255 && s.R == 255 && s.G == 255 && s.B == 255) { foot = new(x, y); foundFoot = true; }
                        if (p.A == 255 && p.R == 0 && p.G == 0 && p.B == 0) { head = new(x, y); foundHead = true; }
                        if (p.A == 255 && p.G == 255) { center = new(x, y); foundCenter = true; }
                    }
                if (!foundFoot) throw new InvalidDataException($"Missing PMD foot/shadow marker: {clip.Name}, row {row}, frame {frame}");
                if (!foundHead) headFallbacks++;
                if (!foundCenter) centerFallbacks++;
                feet[row, frame] = foot; heads[row, frame] = foundHead ? head : center; centers[row, frame] = center;
            }
        return new(feet, heads, centers, headFallbacks, centerFallbacks);
    }

    public void Update(Fighter actor, double dt)
    {
        string animation = Animation(actor);
        var previous = playback.GetValueOrDefault(actor.CombatantId);
        playback[actor.CombatantId] = (animation, animation == previous.Animation ? previous.Clock + dt : 0);
    }

    public void ResetPose() => playback.Clear();

    public bool Supports(string animation) => sheets.ContainsKey(animation);

    public void DrawPreview(SpriteBatch batch, Rectangle box)
    {
        var idle = sheets["Idle"];
        float scale = Math.Min(1, Math.Min((float)box.Width / previewSource.Width, (float)box.Height / previewSource.Height));
        int width = (int)(previewSource.Width * scale), height = (int)(previewSource.Height * scale);
        batch.Draw(idle.Texture, new Rectangle(box.Center.X - width / 2, box.Center.Y - height / 2, width, height),
            previewSource, Color.White);
    }

    private static Rectangle VisibleFrame(Color[] pixels, int stride, int width, int height)
    {
        int left = width, top = height, right = -1, bottom = -1;
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                if (pixels[y * stride + x].A == 0) continue;
                left = Math.Min(left, x); top = Math.Min(top, y);
                right = Math.Max(right, x); bottom = Math.Max(bottom, y);
            }
        return right < 0 ? new(0, 0, width, height) : new(left, top, right - left + 1, bottom - top + 1);
    }

    internal static Color[] FlashPixels(Color[] original) => original.Select(c => new Color(255, 255, 255, (int)c.A)).ToArray();

    public (string Animation, int Frame) Pose(Fighter actor)
    {
        var (name, time) = Playback(actor);
        return (name, sheets[name].Clip.FrameAt(time, name is "Idle" or "Walk"));
    }

    private (string Name, double Time) Playback(Fighter actor)
    {
        string name = Animation(actor);
        return (name, name == actor.Active?.Definition.Animation && actor.State == BrainState.Executing ? actor.PhaseTime :
            actor.Defeated ? actor.DefeatedTime : playback.GetValueOrDefault(actor.CombatantId).Clock);
    }

    public Vector2 Draw(SpriteBatch batch, Fighter actor, float flash = 0)
    {
        var (name, frame) = Pose(actor);
        var sheet = sheets[name];
        int row = sheet.Rows == 1 ? 0 : actor.Direction;
        ObservedAnimations.Add(name); ObservedDirections.Add(row);
        var position = new Vector2(MathF.Round(actor.Position.X), MathF.Round(actor.Position.Y));
        return DrawFrame(batch, name, frame, row, position, flash).Head;
    }

    // Same sheet, alignment and drawing path for runtime and opt-in resource contact sheets.
    internal (Vector2 Foot, Vector2 Head, Vector2 Center) DrawFrame(SpriteBatch batch, string animation,
        int frame, int direction, Vector2 position, float flash = 0)
    {
        var sheet = sheets[animation];
        int row = sheet.Rows == 1 ? 0 : direction;
        var source = new Rectangle(frame * sheet.Clip.Width, row * sheet.Clip.Height, sheet.Clip.Width, sheet.Clip.Height);
        batch.Draw(sheet.Texture, position, source, Color.White, 0, sheet.Anchors[row, frame], 1, SpriteEffects.None, 0);
        if (flash > 0) batch.Draw(sheet.Silhouette, position, source, new Color(255, 255, 255, (int)(255 * flash)),
            0, sheet.Anchors[row, frame], 1, SpriteEffects.None, 0);
        return (position, position + sheet.Heads[row, frame] - sheet.Anchors[row, frame],
            position + sheet.Centers[row, frame] - sheet.Anchors[row, frame]);
    }

    public VisualAnchors CurrentAnchors(Fighter actor)
    {
        var (name, time) = Playback(actor);
        return Anchors(actor.Position, name, time, actor.Direction, name is "Idle" or "Walk");
    }
    public VisualAnchors HitAnchors(NVector2 foot, string animation, NVector2 direction)
    {
        int row = ((int)MathF.Round(MathF.Atan2(-direction.Y, direction.X) / (MathF.PI / 4)) + 10) % 8;
        return Anchors(foot, animation, Clips[animation].HitTime, row, false);
    }
    private VisualAnchors Anchors(NVector2 foot, string animation, double time, int direction, bool loop)
    {
        var sheet = sheets[animation];
        int row = sheet.Rows == 1 ? 0 : direction;
        int frame = sheet.Clip.FrameAt(time, loop);
        var head = sheet.Heads[row, frame] - sheet.Anchors[row, frame];
        var body = sheet.Centers[row, frame] - sheet.Anchors[row, frame];
        return new(foot, foot + new NVector2(head.X, head.Y), foot + new NVector2(body.X, body.Y));
    }

    internal static string Animation(Fighter actor) => actor.Defeated ? "Faint" :
        actor.State == BrainState.Executing && actor.Active != null ? actor.Active.Definition.Animation :
        actor.HurtTime > 0 ? "Hurt" : actor.State == BrainState.Preparing ? "Charge" : actor.Active != null ? "Idle" :
        actor.Velocity.LengthSquared() > 1 ? "Walk" : "Idle";

    public void Dispose() { foreach (var sheet in sheets.Values) { sheet.Texture.Dispose(); sheet.Silhouette.Dispose(); } }
    private sealed record Sheet(Texture2D Texture, Texture2D Silhouette, AnimationClip Clip, int Rows, Vector2[,] Anchors, Vector2[,] Heads, Vector2[,] Centers);
}
