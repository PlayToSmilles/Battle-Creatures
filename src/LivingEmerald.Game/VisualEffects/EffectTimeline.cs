using System.Numerics;
using LivingEmerald.Core;

namespace LivingEmerald.Game.VisualEffects;

// Pure presentation state: value snapshots only, never mutable simulation objects.
internal sealed class EffectTimeline
{
    public const int MaxBursts = 96, MaxMarks = 20;
    private readonly List<VisualEffect> bursts = [], marks = [];
    public IReadOnlyList<VisualEffect> Bursts => bursts;
    public IReadOnlyList<VisualEffect> Marks => marks;
    private int serial;
    public void Add(CombatEvent e, Vector2 origin, Vector2 impact)
    {
        string style = e.Presentation?.VisualStyle ?? "";
        if (e.Kind == "stat") AddBurst("stat", e, impact, .65f);
        else if (e.Kind == "prepare" && style == "voice") AddBurst("breath", e, origin, .24f);
        else if (e.Kind == "launch") AddBurst("muzzle", e, origin, .14f);
        else if (e.Kind == "wave") AddBurst(style == "tail" ? "arc" : style == "glare" ? "glare" : "sound", e, origin, style == "tail" ? .28f : .40f);
        else if (e.Kind == "hit")
        {
            if (e.Effectiveness is { } type && type != 1)
            {
                string text = type == 0 ? "IMUNE" : type > 1 ? "SUPER EFETIVO" : "POUCO EFETIVO";
                var point = type == 0 ? impact : impact + new Vector2(0, 15);
                AddBurst("effectiveness", e with { Text = text }, point, .65f);
            }
            if (e.Effectiveness == 0) return;

            if (e.Outcome == "attribute")
            {
                if (e.Stat is { } applied) AddBurst("stat", e with { Text = applied.Caption }, impact, .65f);
            }
            else
            {
                AddBurst("impact", e, impact, style == "rush" ? .18f : .32f);
                if (e.Stat is { } change)
                    AddBurst("stat", e with { Text = change.Caption }, impact + new Vector2(0, -12), .65f);
                if (e.HpLost == null || e.HpLost > 0)
                    AddBurst("number", e.HpLost is int hp ? e with { Text = "-" + hp } : e, impact, .65f);
            }
            if (style == "mud") AddMark(e);
        }
        else if (e.Kind == "miss" && e.Shot != null)
        {
            AddBurst(e.Outcome == "obstacle" ? "impact" : "fade", e, impact, .34f);
            if (style == "mud" && e.Outcome == "obstacle") AddMark(e);
        }
    }
    public void Dust(Vector2 foot, Vector2 direction, string moveId = "") =>
        AddBurst("dust", new("", foot, Element.Normal, MoveId: moveId, Direction: direction), foot, .25f);
    private void AddMark(CombatEvent e)
    {
        if (marks.Count == MaxMarks) marks.RemoveAt(0);
        marks.Add(new("mark", e.MoveId, e.Position, e.Direction, "", e.Outcome, 1.8f, serial++, style: e.Presentation?.VisualStyle ?? ""));
    }
    private void AddBurst(string kind, CombatEvent e, Vector2 point, float duration)
    {
        if (bursts.Count == MaxBursts) bursts.RemoveAt(0);
        bursts.Add(new(kind, e.MoveId, point, e.Direction, e.Text, e.Outcome, duration, serial++, e.Stat?.Stage ?? 0,
            e.Stat?.Kind == StatChangeKind.Changed, e.Presentation?.VisualStyle ?? ""));
    }
    public void Update(float dt)
    {
        foreach (var e in bursts) e.Age += dt;
        foreach (var e in marks) e.Age += dt;
        bursts.RemoveAll(e => e.Age >= e.Duration); marks.RemoveAll(e => e.Age >= e.Duration);
    }
    public void Clear() { bursts.Clear(); marks.Clear(); serial = 0; }
}
internal sealed class VisualEffect(string kind, string moveId, Vector2 position, Vector2 direction,
    string text, string outcome, float duration, int seed, int stage = 0, bool stageChanged = false, string style = "")
{
    public string Style { get; } = style;
    public string Kind { get; } = kind;
    public string MoveId { get; } = moveId;
    public Vector2 Position { get; } = position;
    public Vector2 Direction { get; } = direction;
    public string Text { get; } = text;
    public int Stage { get; } = stage;
    public bool StageChanged { get; } = stageChanged;
    public string Outcome { get; } = outcome;
    public float Duration { get; } = duration;
    public int Seed { get; } = seed;
    public float Age { get; internal set; }
    public float Progress => Math.Clamp(Age / Duration, 0, 1);
}
internal readonly record struct VisualAnchors(Vector2 Foot, Vector2 Head, Vector2 Body);
