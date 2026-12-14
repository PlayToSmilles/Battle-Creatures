using LivingEmerald.Core;
using LivingEmerald.Game.VisualEffects;
using NVector2 = System.Numerics.Vector2;

namespace LivingEmerald.Game;

// Coordinates and lifetime only. Never writes into Battle, Fighter or Projectile.
internal sealed class CombatEffects(PixelCanvas canvas, IReadOnlyDictionary<string, SpriteSet> sprites)
{
    private readonly EffectTimeline timeline = new();
    private readonly EffectPainter painter = new(canvas);
    private readonly Dictionary<Projectile, ShotVisual> shots = [];
    private readonly Dictionary<string, float> dustClocks = [];
    public ImpactFeedback Feedback { get; } = new();
    public int BurstCount => timeline.Bursts.Count;
    public int MarkCount => timeline.Marks.Count;
    public int ShotCount => shots.Count;
    public bool FreshDamage => timeline.Bursts.Any(e => e.Kind == "number" && e.Age < .22f);
    public int PeakBursts { get; private set; }
    public int PeakMarks { get; private set; }
    private SpriteSet Sprites(Fighter actor) => sprites[actor.SpeciesId];
    internal static void ValidatePresentation(IEnumerable<MoveDefinition> moves)
    {
        foreach (var move in moves)
        {
            if (move.Presentation is not { } style || !EffectPainter.Supports(style.VisualStyle, move.Category))
                throw new InvalidDataException($"{move.Name}: estilo visual ausente, desconhecido ou sem projetil.");
            if (!CombatAudio.Supports(style.SoundSet))
                throw new InvalidDataException($"{move.Name}: conjunto sonoro desconhecido.");
        }
    }
    public void Clear() { timeline.Clear(); shots.Clear(); dustClocks.Clear(); Feedback.Clear(); }

    public void Add(CombatEvent e, Battle battle)
    {
        Feedback.Add(e);
        var source = e.SourceCombatantId == battle.Player.CombatantId ? battle.Player : battle.Enemy;
        var target = e.TargetCombatantId == battle.Player.CombatantId ? battle.Player :
            e.TargetCombatantId == battle.Enemy.CombatantId ? battle.Enemy : source == battle.Player ? battle.Enemy : battle.Player;
        var definition = source.Moves.FirstOrDefault(m => m.Definition.Id == e.MoveId)?.Definition;
        var anchors = definition == null || e.Kind == "prepare" ? Sprites(source).CurrentAnchors(source) :
            Sprites(source).HitAnchors(e.Kind is "launch" or "wave" ? e.Position : source.Position, definition.Animation, e.Direction);
        var origin = e.Presentation?.VisualStyle == "tail" ? anchors.Body - e.Direction * 6 : anchors.Head + e.Direction * 3;
        var impact = e.Kind is "hit" or "stat" ? (e.Outcome == "attribute" || e.Kind == "stat" ? Sprites(target).CurrentAnchors(target).Head : Sprites(target).CurrentAnchors(target).Body) : e.Position + new NVector2(0, -7);
        if (e.Kind == "launch" && e.Shot is { } shot)
        {
            // Same frame as the real spawn. A fixed render offset places its origin at the head;
            // every subsequent displacement is exactly that of the logical projectile.
            var logicalOrigin = e.Position + e.Direction * (source.Radius + shot.Move.ProjectileRadius + 1);
            shots[shot] = new(origin - logicalOrigin);
        }
        if (e.Kind == "miss" && e.Shot is { } missed && shots.TryGetValue(missed, out var visual)) impact = e.Position + visual.Offset;
        timeline.Add(e, origin, impact);
        PeakBursts = Math.Max(PeakBursts, BurstCount); PeakMarks = Math.Max(PeakMarks, MarkCount);
    }
    public void Update(float dt, Battle battle)
    {
        timeline.Update(dt);
        foreach (var shot in shots.Values) shot.Age += battle.AdvancedTime;
        foreach (var actor in new[] { battle.Player, battle.Enemy })
        {
            if (battle.AdvancedTime <= 0) continue;
            bool rushing = actor.IsManualDodging || actor.State == BrainState.Executing && actor.Active?.Definition.Category == MoveCategory.PhysicalDash;
            if (!rushing || actor.Velocity.LengthSquared() <= 1)
            { dustClocks[actor.CombatantId] = 0; continue; }
            float clock = dustClocks.GetValueOrDefault(actor.CombatantId) - dt;
            if (clock <= 0)
            {
                timeline.Dust(actor.Position, actor.IsManualDodging ? actor.ManualDodgeDirection : actor.Aim,
                    actor.IsManualDodging ? "" : actor.Active!.Definition.Id);
                clock = .045f;
            }
            dustClocks[actor.CombatantId] = clock;
        }
        PeakBursts = Math.Max(PeakBursts, BurstCount); PeakMarks = Math.Max(PeakMarks, MarkCount);
    }
    public void FinishFrame(Battle battle)
    {
        // Expiration events still need the launch offset during Add; prune only after all events.
        foreach (var key in shots.Keys.Where(p => !battle.Projectiles.Contains(p)).ToArray()) shots.Remove(key);
    }
    public void DrawGround()
    {
        foreach (var mark in timeline.Marks) painter.Mark(mark);
        foreach (var dust in timeline.Bursts.Where(e => e.Kind == "dust")) painter.Dust(dust);
    }
    public IEnumerable<(float Y, Action Draw)> WorldDraws(Battle battle)
    {
        foreach (var shot in battle.Projectiles.OrderBy(p => p.Position.Y))
        {
            if (!shots.TryGetValue(shot, out var visual)) continue;
            yield return (shot.Position.Y, () => painter.Shot(shot.Move.Presentation!.VisualStyle, shot.Position + visual.Offset, shot.Direction, visual.Age, shot.Move.ProjectileRadius));
        }
        foreach (var actor in new[] { battle.Player, battle.Enemy })
            if (actor.State == BrainState.Executing && actor.Active?.Definition.Category == MoveCategory.PhysicalDash && actor.Velocity.LengthSquared() > 1)
                yield return (actor.Position.Y - .01f, () => painter.Speed(Sprites(actor).CurrentAnchors(actor).Body, actor.Aim));
    }
    public void DrawOverlays()
    {
        foreach (var e in timeline.Bursts.Where(e => e.Kind != "dust")) painter.Burst(e);
    }
    private sealed class ShotVisual(NVector2 offset) { public NVector2 Offset { get; } = offset; public float Age { get; set; } }
}
