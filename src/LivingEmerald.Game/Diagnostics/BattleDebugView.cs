using System.Globalization;
using LivingEmerald.Core;
using Microsoft.Xna.Framework;
using Vector2 = System.Numerics.Vector2;

namespace LivingEmerald.Game;

[Flags]
internal enum DebugLayer
{
    None = 0, Fighters = 1 << 0, Obstacles = 1 << 1, Range = 1 << 2, Projectiles = 1 << 3,
    Trajectory = 1 << 4, Aim = 1 << 5, Movement = 1 << 6, Anchors = 1 << 7, State = 1 << 8,
    Phase = 1 << 9, Ai = 1 << 10, Speed = 1 << 11, Slots = 1 << 12
}

internal sealed class BattleDebugView(PixelCanvas canvas, int width, int height)
{
    internal static string AttributeReadout(Fighter actor, AttributeKind kind, ProjectileAccuracySettings? accuracy = null)
    {
        int stage = actor.Stage(kind);
        float remaining = actor.EffectRemaining(kind);
        string values = kind == AttributeKind.Accuracy
            ? Invariant($"    - {(accuracy ?? ProjectileAccuracySettings.Default).HalfAngleDegrees(stage),4:0.#}G")
            : Invariant($"{actor.BaseAttribute(kind),5:0.#} {actor.Effective(kind),5:0.#}");
        return Invariant($"{StatEffect.Label(kind)} {values} {stage,3:+0;-0;0} {remaining,4:0.0}S");
    }

    private static readonly Color intendedAimColor = new(185, 215, 231, 190);
    internal static readonly (DebugLayer Layer, string Label, Color Color)[] Options =
    [
        (DebugLayer.Fighters, "CIRCULOS DOS COMBATENTES", new(97, 233, 253)),
        (DebugLayer.Obstacles, "LIMITES E OBSTACULOS", new(255, 161, 123)),
        (DebugLayer.Range, "ALCANCE DO GOLPE", new(248, 228, 132)),
        (DebugLayer.Projectiles, "POSICAO E RAIO DOS TIROS", new(210, 255, 161)),
        (DebugLayer.Trajectory, "DIRECAO E TRAJETORIA DOS TIROS", new(163, 221, 111)),
        (DebugLayer.Aim, "DIRECAO COMPROMETIDA", new(254, 195, 89)),
        (DebugLayer.Movement, "VETORES DE MOVIMENTO", new(163, 203, 255)),
        (DebugLayer.Anchors, "ANCORAS DOS SPRITES", new(249, 157, 235)),
        (DebugLayer.State, "ESTADO DO COMBATENTE", BattlefieldView.Cream),
        (DebugLayer.Phase, "FASE DO ATAQUE", BattlefieldView.Cream),
        (DebugLayer.Ai, "ESTADO E GOLPES DA IA", BattlefieldView.Cream),
        (DebugLayer.Speed, "VELOCIDADE EFETIVA", BattlefieldView.Cream),
        (DebugLayer.Slots, "PP E RECARGAS", BattlefieldView.Cream)
    ];

    public void DrawWorld(Battle battle, IReadOnlyDictionary<string, SpriteSet> sprites, DebugLayer layers, int slot)
    {
        if (layers.HasFlag(DebugLayer.Obstacles))
        {
            Outline(battle.World.Bounds, ColorOf(DebugLayer.Obstacles));
            foreach (var box in battle.World.Obstacles) Outline(box, ColorOf(DebugLayer.Obstacles));
        }
        if (layers.HasFlag(DebugLayer.Range))
            Circle(battle.Player.Position, battle.Player.Moves[slot].Definition.Range, ColorOf(DebugLayer.Range));
        DrawActor(battle.Player, sprites, layers);
        DrawActor(battle.Enemy, sprites, layers);
        if ((layers & (DebugLayer.Projectiles | DebugLayer.Trajectory)) == 0) return;
        foreach (var shot in battle.Projectiles)
        {
            if (layers.HasFlag(DebugLayer.Trajectory))
            {
                var end = battle.ProjectProjectilePath(shot);
                var color = ColorOf(DebugLayer.Trajectory);
                Line(shot.Position, end, color, dashed: true);
                if (Vector2.DistanceSquared(shot.IntendedDirection, shot.Direction) > 1e-6f)
                    Line(shot.Position, shot.Position + shot.IntendedDirection * 25, intendedAimColor, dashed: true);
                Arrow(shot.Position, shot.Direction * Math.Min(11, Vector2.Distance(shot.Position, end)), color);
                Cross(end, 2, color);
            }
            if (layers.HasFlag(DebugLayer.Projectiles))
            {
                Circle(shot.Position, shot.Move.ProjectileRadius, ColorOf(DebugLayer.Projectiles));
                Dot(shot.Position, ColorOf(DebugLayer.Projectiles));
            }
        }
    }

    private void DrawActor(Fighter actor, IReadOnlyDictionary<string, SpriteSet> sprites, DebugLayer layers)
    {
        if (layers.HasFlag(DebugLayer.Fighters))
        {
            Circle(actor.Position, actor.Radius, ColorOf(DebugLayer.Fighters));
            Dot(actor.Position, ColorOf(DebugLayer.Fighters));
        }
        if (layers.HasFlag(DebugLayer.Aim) && actor.Active != null)
        {
            if (Vector2.DistanceSquared(actor.IntendedAim, actor.Aim) > 1e-6f)
                Line(actor.CastOrigin, actor.CastOrigin + actor.IntendedAim * 25, intendedAimColor, dashed: true);
            Arrow(actor.CastOrigin, actor.Aim * 22, ColorOf(DebugLayer.Aim));
        }
        if (layers.HasFlag(DebugLayer.Movement))
            Arrow(actor.Position, actor.Velocity * .25f, ColorOf(DebugLayer.Movement));
        if (layers.HasFlag(DebugLayer.Ai) && actor.Active == null && actor.LastAiPosition is { } plan && plan.Direction != Vector2.Zero)
        {
            Arrow(actor.Position, plan.Direction * 16, BattlefieldView.Teal);
            Cross(plan.Goal, 2, BattlefieldView.Teal);
        }
        if (!layers.HasFlag(DebugLayer.Anchors)) return;
        var anchors = sprites[actor.SpeciesId].CurrentAnchors(actor);
        // SpriteSet rounds the rendered feet to a logical pixel. VFX anchors retain fractional positions.
        var foot = new Vector2(MathF.Round(anchors.Foot.X), MathF.Round(anchors.Foot.Y));
        var head = foot + (anchors.Head - anchors.Foot);
        var body = foot + (anchors.Body - anchors.Foot);
        var color = ColorOf(DebugLayer.Anchors);
        Cross(foot, 2, color);
        Line(head - new Vector2(2, 0), head + new Vector2(2, 0), color);
        canvas.Rect((int)body.X - 1, (int)body.Y - 1, 3, 3, color);
    }

    public void DrawReadouts(Battle battle, DebugLayer layers, int slot, Rectangle visible)
    {
        if (layers.HasFlag(DebugLayer.Range))
        {
            var move = battle.Player.Moves[slot].Definition;
            Label(Invariant($"ALCANCE {slot + 1} {move.Name} {move.Range:0.#} PX"),
                visible.Left + 4, height - 80, visible.Width - 8, ColorOf(DebugLayer.Range));
        }
        var textLayers = DebugLayer.State | DebugLayer.Phase | DebugLayer.Ai | DebugLayer.Speed | DebugLayer.Slots;
        if ((layers & textLayers) == 0 || visible.Width < 100) return;
        int y = Math.Max(42, visible.Top + 4);
        int column = visible.Width / 2;
        DrawReadout(battle.Player, "JOGADOR", battle.ControlMode == PlayerControlMode.Manual, layers, visible.Left + 4, y, column - 8);
        DrawReadout(battle.Enemy, "RIVAL", false, layers, visible.Left + column + 4, y, column - 8);
    }

    private void DrawReadout(Fighter actor, string role, bool manual, DebugLayer layers, int x, int y, int width)
    {
        Row(role + " / " + actor.Name, BattlefieldView.Teal);
        if (layers.HasFlag(DebugLayer.State))
            Row(Invariant($"{actor.State} / HP {actor.HP}/{actor.MaxHP}"));
        if (layers.HasFlag(DebugLayer.Phase))
            Row(actor.Active is { } active ? Invariant($"{Phase(actor.State)} {actor.PhaseTime:0.00}S / {active.Definition.Name}") : "SEM ATAQUE ATIVO");
        if (layers.HasFlag(DebugLayer.Ai))
        {
            string navigation = actor.IsDodging ? "ESQUIVA" : actor.EscapeTime > 0 ? "DESVIO" : actor.State.ToString();
            string order = actor.PendingSlot is int pending ? $" / FILA {pending + 1}" : "";
            Row(manual ? "CONTROLE MANUAL" + order : $"{ProfileLabel(actor.Profile)} / {navigation}{order}");
            if (!manual && actor.LastAiPosition is { } plan)
            {
                if (actor.Active == null)
                    Row(Invariant($"{PositionKind(plan.Kind)} {plan.Goal.X:0},{plan.Goal.Y:0} {PositionReason(plan.Reason)} R {plan.ExposureCost:0.00}"));
                if (plan.ContactSeconds is float time)
                    Row(Invariant($"{plan.ThreatMove} {time:0.00}S {DefenseReason(plan.Defense)}"));
            }
            if (!manual && actor.LastAiDecision is { } decision)
            {
                string selected = decision.SelectedSlot is int chosen ? Invariant($"{chosen + 1}") : "-";
                Row(Invariant($"{decision.Time:0.0}S / ESCOLHA {selected}{(decision.Retained ? " MANTEVE FILA" : "")}"));
                Row(Invariant($"PESO EFEITO {decision.EffectWeight:0.00} APROX {decision.ApproachCost:0.00}"));
                for (int i = 0; i < decision.Moves.Count; i++)
                {
                    var option = decision.Moves[i];
                    string effect = option.ExpectedEffect > 0 ? Invariant($" EF {option.ExpectedEffect:0.0}") : "";
                    Row(Invariant($"{i + 1} {actor.Moves[i].Definition.Name} {option.Score:0.0}{effect} {AiReason(option.Reason)}"),
                        i == decision.SelectedSlot ? BattlefieldView.Teal : null);
                }
                if (decision.SelectedSlot is int slot && decision.Moves[slot].ExploitedDefense is { } defense)
                    Row($"APROVEITA {StatEffect.Label(defense)} REDUZIDA", BattlefieldView.Teal);
            }
        }
        if (layers.HasFlag(DebugLayer.Speed))
            Row(Invariant($"VEL {actor.Velocity.Length():0.0} PX/S"));
        if (layers.HasFlag(DebugLayer.Slots))
        {
            Row(Slot(0) + "   " + Slot(1));
            Row(Slot(2) + "   " + Slot(3));
        }

        void Row(string value, Color? color = null)
        {
            Label(value, x, y, width, color ?? BattlefieldView.Cream);
            y += 9;
        }

        string Slot(int i)
        {
            var move = actor.Moves[i];
            return Invariant($"{i + 1} {move.PP}/{move.Definition.PP} {move.Cooldown:0.0}S");
        }
    }

    private static string Phase(BrainState state) => state switch
    {
        BrainState.Preparing => "PREP",
        BrainState.Executing => "EXEC",
        BrainState.Recovering => "RECUP",
        _ => state.ToString()
    };

    private static string AiReason(AiMoveReason reason) => reason switch
    {
        AiMoveReason.Ready => "PRONTO",
        AiMoveReason.Approach => "DISTANTE",
        AiMoveReason.BlockedLine => "OBSTACULO",
        AiMoveReason.NoPP => "SEM PP",
        AiMoveReason.Cooldown => "RECARGA",
        AiMoveReason.Immune => "IMUNE",
        _ => "SEM BENEFICIO"
    };

    internal static string ProfileLabel(BehaviorProfile profile) => profile switch
    {
        BehaviorProfile.Aggressive => "AGRESSIVO",
        BehaviorProfile.Cautious => "CAUTELOSO",
        BehaviorProfile.Strategic => "ESTRATEGICO",
        _ => "EQUILIBRADO"
    };

    private static string PositionKind(AiPositionKind kind) => kind switch
    {
        AiPositionKind.Approach => "APROXIMA", AiPositionKind.Retreat => "RECUA", AiPositionKind.Circle => "LATERAL",
        AiPositionKind.ClearLine => "BUSCA LINHA", AiPositionKind.Detour => "CONTORNA", AiPositionKind.Dodge => "ESQUIVA", _ => "MANTEM"
    };

    private static string PositionReason(AiPositionReason reason) => reason switch
    {
        AiPositionReason.Order => "ORDEM", AiPositionReason.Obstacle => "OBSTACULO", AiPositionReason.Threat => "AMEACA",
        AiPositionReason.NoSpace => "SEM ESPACO", AiPositionReason.NoOpportunity => "SEM GOLPE", _ => "VANTAGEM"
    };

    private static string DefenseReason(AiDefenseReason reason) => reason switch
    {
        AiDefenseReason.WalkingSuffices => "PASSO BASTA", AiDefenseReason.Dodge => "ESQUIVOU",
        AiDefenseReason.DodgeUnavailable => "ESQUIVA INDISP.", AiDefenseReason.NoSafeDodge => "SEM ROTA SEGURA",
        AiDefenseReason.ReactionMissed => "SEM REACAO", _ => ""
    };

    private void Label(string value, int x, int y, int maxWidth, Color color)
    {
        int length = Math.Clamp(maxWidth / 6, 0, value.Length);
        if (length == 0) return;
        canvas.Rect(x - 1, y - 1, length * 6 + 1, 9, new(21, 44, 49, 224));
        canvas.Text(value[..length], x, y, color);
    }

    private static string Invariant(FormattableString value) => value.ToString(CultureInfo.InvariantCulture);

    private static Color ColorOf(DebugLayer layer) => Options[System.Numerics.BitOperations.TrailingZeroCount((uint)layer)].Color;

    private void Outline(Box box, Color color)
    {
        canvas.Line(box.X, box.Y, box.Right, box.Y, color);
        canvas.Line(box.Right, box.Y, box.Right, box.Bottom, color);
        canvas.Line(box.Right, box.Bottom, box.X, box.Bottom, color);
        canvas.Line(box.X, box.Bottom, box.X, box.Y, color);
    }

    private void Circle(Vector2 center, float radius, Color color)
    {
        // With the center in the arena, a larger circle has no visible edge.
        if (radius <= MathF.Sqrt((float)width * width + (float)height * height))
            canvas.Arc(center.X, center.Y, radius, 0, MathF.Tau, color);
    }

    private void Arrow(Vector2 start, Vector2 delta, Color color)
    {
        if (delta.LengthSquared() < 1) return;
        var tip = start + delta;
        var back = -Vector2.Normalize(delta) * Math.Min(4, delta.Length() / 2);
        var side = new Vector2(-back.Y, back.X) * .65f;
        Line(start, tip, color);
        Line(tip, tip + back + side, color);
        Line(tip, tip + back - side, color);
    }

    private void Cross(Vector2 point, float radius, Color color)
    {
        var x = new Vector2(radius, 0);
        var y = new Vector2(0, radius);
        Line(point - x, point + x, color);
        Line(point - y, point + y, color);
    }

    private void Dot(Vector2 point, Color color) =>
        canvas.Rect((int)MathF.Round(point.X), (int)MathF.Round(point.Y), 1, 1, color);

    private void Line(Vector2 start, Vector2 end, Color color, bool dashed = false)
    {
        if (!dashed) { canvas.Line(start.X, start.Y, end.X, end.Y, color); return; }
        var delta = end - start;
        float length = delta.Length();
        if (length < 1) return;
        var direction = delta / length;
        for (int i = 0; i < length; i += 8)
            Line(start + direction * i, start + direction * Math.Min(i + 3, length), color);
    }
}
