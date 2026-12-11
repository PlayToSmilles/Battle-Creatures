using System.Numerics;
using LivingEmerald.Core;
using Rectangle = Microsoft.Xna.Framework.Rectangle;

namespace LivingEmerald.Game.VisualEffects;

// Presentation clocks continue during hitstop. No access to mutable combat state.
internal sealed class ImpactFeedback
{
    private readonly Dictionary<string, (float Remaining, float Duration)> flashes = [];
    private float shakeTime, shakeAmplitude;
    private int shakeFrame;
    private const float ShakeDuration = .12f;
    public Vector2 Offset { get; private set; }
    public int FlashCount => flashes.Count;
    public bool Shaking => shakeTime > 0;
    public void Add(CombatEvent e)
    {
        if (e.Kind != "hit" || e.HpLost is not > 0 || e.Feedback is not { } impact) return;
        float duration = impact.FlashMs / 1000;
        if (duration > 0)
        {
            string target = e.TargetCombatantId.Length > 0 ? e.TargetCombatantId : e.TargetId;
            float previous = flashes.GetValueOrDefault(target).Remaining;
            flashes[target] = (Math.Max(previous, duration), Math.Max(previous, duration));
        }
        if (impact.Shake > 0)
        {
            shakeAmplitude = Math.Max(shakeAmplitude * (shakeTime / ShakeDuration), impact.Shake);
            shakeTime = ShakeDuration;
        }
    }
    public void Update(float dt)
    {
        foreach (var key in flashes.Keys.ToArray())
        {
            var flash = flashes[key]; float remaining = flash.Remaining - dt;
            if (remaining <= 0) flashes.Remove(key); else flashes[key] = (remaining, flash.Duration);
        }
        shakeTime = Math.Max(0, shakeTime - dt); shakeFrame++;
        // MidpointAwayFromZero makes 0.5 logical pixels visible as one pixel on its first pulse.
        float strength = shakeAmplitude * (Math.Min(ShakeDuration, shakeTime + dt) / ShakeDuration);
        int magnitude = (int)MathF.Round(strength, MidpointRounding.AwayFromZero);
        Offset = shakeTime <= 0 ? Vector2.Zero : new(magnitude * (shakeFrame % 2 == 0 ? 1 : -1),
            shakeFrame % 3 == 0 ? magnitude : 0);
        if (shakeTime <= 0) shakeAmplitude = 0;
    }
    public float Flash(string id) => flashes.TryGetValue(id, out var f) ? .85f * Math.Min(1, f.Remaining / f.Duration * 2) : 0;
    public void Clear() { flashes.Clear(); shakeTime = 0; shakeAmplitude = 0; Offset = Vector2.Zero; shakeFrame = 0; }
}

internal readonly record struct CombatViewport(int X, int Y, int Scale)
{
    public static CombatViewport Fit(int viewportWidth, int viewportHeight, int logicalWidth, int logicalHeight)
    {
        int scale = Math.Max(1, Math.Min(viewportWidth / logicalWidth, viewportHeight / logicalHeight));
        return new((viewportWidth - logicalWidth * scale) / 2, (viewportHeight - logicalHeight * scale) / 2, scale);
    }

    public Vector2 ScreenToLogical(Vector2 screen) => (screen - new Vector2(X, Y)) / Scale;

    public Rectangle VisibleArea(int viewportWidth, int viewportHeight, int logicalWidth, int logicalHeight) =>
        Rectangle.Intersect(new(0, 0, logicalWidth, logicalHeight),
            new(-X / Scale, -Y / Scale, viewportWidth / Scale, viewportHeight / Scale));

    public static Vector2 ScreenToWorld(Vector2 screen, int viewportWidth, int viewportHeight,
        int logicalWidth, int logicalHeight, Vector2 shake) =>
        Fit(viewportWidth, viewportHeight, logicalWidth, logicalHeight).ScreenToLogical(screen) - shake;
}
