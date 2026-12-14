using System.Text.Json;
using LivingEmerald.Core;
using Microsoft.Xna.Framework.Graphics;
using LivingEmerald.Game.VisualEffects;
using V = System.Numerics.Vector2;

namespace LivingEmerald.Game.Diagnostics;

// Opt-in visual QA fixtures. Each case runs the unchanged Battle.Update/Order rules.
// Only initial positions, seed and normal player input differ between cases.
internal sealed class VisualReview(string capturePath, WorldGeometry world,
    Dictionary<string, MoveDefinition> moves, SpeciesCatalog species,
    IReadOnlyDictionary<string, SpriteSet> sprites, bool impactReview = false, bool movementReview = false,
    ProjectileAccuracySettings? accuracy = null, bool newMovesReview = false)
{
    private readonly string root = Path.Combine(Path.GetDirectoryName(capturePath)!, "sequences");
    private readonly List<object> results = [], events = [];
    private readonly List<object> samples = [];
    private readonly HashSet<int> requestedFrames = [];
    private int index = -1, frame;
    private int imageCount;
    private int clearChecks;
    private int resetAt = -1, resetChecks;
    private ReviewCase Current => Cases[index];
    public bool Finished { get; private set; }
    public string CaseName => index >= 0 && index < Cases.Length ? Current.Name : "finished";
    public V? Pointer => !Finished && index >= 0 && Current.AimProbe ? new(300, 130) : null;

    internal static SpeciesCatalog ExperimentalSpecies(SpeciesCatalog canonical)
    {
        // Neutral test attributes copied from the approved fixture, not proposed creature balance.
        var template = canonical.Species.First(s => s.Id == canonical.PlayerId);
        var treecko = template with { Id = "0252", Name = "Treecko", Element = Element.Grass, SecondaryElement = null,
            MoveIds = ["pound", "leafage", "quick-attack", "leer"], SpriteDirectory = "sprites/0252", AnimationPath = "sprites/0252/AnimData.xml" };
        var torchic = template with { Id = "0255", Name = "Torchic", Element = Element.Fire, SecondaryElement = null,
            MoveIds = ["scratch", "ember", "peck", "growl"], SpriteDirectory = "sprites/0255", AnimationPath = "sprites/0255/AnimData.xml" };
        return canonical with { Species = [.. canonical.Species.Where(s => s.Id is not ("0252" or "0255")), treecko, torchic] };
    }

    public Battle BeginFrame(Battle previous, CombatEffects effects)
    {
        if (index < 0 || frame >= Current.Frames)
        {
            if (index >= 0) results.Add(new { name = Current.Name, frames = frame, previous.Player.HP,
                enemyHP = previous.Enemy.HP, previous.Hits, previous.Misses, images = imageCount,
                remainingBursts = effects.BurstCount, remainingMarks = effects.MarkCount });
            index++;
            if (index == Cases.Length) { Finished = true; return previous; }
            effects.Clear(); resetAt = Current.FixedResetAt;
            if (effects.BurstCount != 0 || effects.MarkCount != 0 || effects.ShotCount != 0) throw new InvalidOperationException("VFX reset failed");
            clearChecks++; frame = 0; imageCount = 0; requestedFrames.Clear();
            string playerId = Current.PlayerSpecies ?? species.PlayerId;
            previous = new(world, moves,
                (species.Species.First(s => s.Id == playerId), sprites[playerId].Clips),
                (species.Species.First(s => s.Id == species.EnemyId), sprites[species.EnemyId].Clips),
                Current.Player, Current.Enemy, Current.Seed,
                Current.Autonomous ? PlayerControlMode.Autonomous : PlayerControlMode.Manual, accuracy: accuracy);
            if ((impactReview || movementReview) && (world.Blocked(Current.Player, previous.Player.Radius) || world.Blocked(Current.Enemy, previous.Enemy.Radius) ||
                V.Distance(Current.Player, Current.Enemy) < previous.Player.Radius + previous.Enemy.Radius))
                throw new InvalidOperationException("Invalid impact review spawn: " + Current.Name);
            if (Current.EnemyHP < previous.Enemy.MaxHP) previous.Enemy.TakeDamage(previous.Enemy.MaxHP - Current.EnemyHP);
        }
        frame++;
        if (frame == resetAt)
        {
            previous.Reset(); effects.Clear(); resetChecks++;
            if (previous.HitstopRemaining != 0 || previous.Player.KnockbackRemaining != 0 || previous.Enemy.KnockbackRemaining != 0 ||
                effects.BurstCount != 0 || effects.MarkCount != 0 || effects.ShotCount != 0 || effects.Feedback.FlashCount != 0 || effects.Feedback.Shaking)
                throw new InvalidOperationException("Impact reset failed");
            events.Add(new { scenario = Current.Name, frame, Kind = "reset", MoveId = Current.Focus });
        }
        return previous;
    }
    public void Drive(Battle battle)
    {
        var movement = frame >= Current.MovementFrom && frame < Current.MovementUntil ? Current.MovementInput : V.Zero;
        battle.SetManualMovement(Current.EvadeAt > 0 && frame / 60f >= Current.EvadeAt ? Current.Evade : movement);
        if (frame == Current.OrderAt && Current.Slot is int slot)
        { battle.SetManualAim(Current.Aim); battle.Order(slot); }
        if (Current.Repeat && frame > 100 && !battle.Finished && battle.Player.Active == null && battle.Player.PendingSlot == null)
        {
            battle.SetManualAim(battle.Enemy.Position - battle.Player.Position);
            foreach (int candidate in new[] { 1, 2, 0 }) if (battle.Order(candidate)) break;
        }
    }
    public void Observe(CombatEvent e, Battle battle)
    {
        if (e.MoveId.Length == 0) return;
        var actor = e.SourceCombatantId == battle.Player.CombatantId ? battle.Player : battle.Enemy;
        var move = actor.Moves.First(m => m.Definition.Id == e.MoveId).Definition;
        var clip = actor.Animations[move.Animation];
        events.Add(new { scenario = Current.Name, frame, e.Kind, e.MoveId, e.SourceId, e.Outcome, e.Text,
            e.HpLost, e.Effectiveness, e.TargetId, e.SourceCombatantId, e.TargetCombatantId,
            x = e.Position.X, y = e.Position.Y, dx = e.Direction.X, dy = e.Direction.Y,
            phaseTime = actor.PhaseTime, hitTime = clip.HitTime, hitFrame = clip.HitFrame,
            bodyFrame = clip.FrameAt(actor.PhaseTime, false), playerHP = battle.Player.HP, enemyHP = battle.Enemy.HP });
        if (newMovesReview)
        {
            if (e.MoveId == Current.Focus && e.SourceCombatantId == battle.Player.CombatantId && e.Kind is "execute" or "launch" or "wave" or "hit")
                foreach (int offset in new[] { 0, 6, 12 }) requestedFrames.Add(frame + offset);
        }
        else if ((e.MoveId == Current.Focus || (movementReview && e.Kind == "hit")) &&
            (e.Kind is "prepare" or "launch" or "hit" or "miss" or "wave"))
            foreach (int offset in new[] { 0, 1, 2, 3, 4, 5, 6, 9, 12, 18, 24, 40 }) requestedFrames.Add(frame + offset);
        if (Current.ResetOnHit && resetAt < 0 && e.Kind == "hit" && e.HpLost > 0) resetAt = frame + 2;
    }
    public void Sample(Battle battle, ImpactFeedback feedback, SpriteSet playerSprites, SpriteSet enemySprites, V? pointer)
    {
        if (!impactReview && !movementReview && !newMovesReview) return;
        var p = playerSprites.Pose(battle.Player); var e = enemySprites.Pose(battle.Enemy);
        samples.Add(new { scenario = Current.Name, frame, battle.Time, battle.AdvancedTime, battle.HitstopRemaining, battle.PausedThisUpdate,
            player = new { x = battle.Player.Position.X, y = battle.Player.Position.Y, battle.Player.HP, battle.Player.PhaseTime,
                state = battle.Player.State.ToString(), move = battle.Player.Active?.Definition.Id, battle.Player.MovementMultiplier,
                speed = battle.Player.MoveSpeed, vx = battle.Player.Velocity.X, vy = battle.Player.Velocity.Y,
                intendedAimX = battle.Player.IntendedAim.X, intendedAimY = battle.Player.IntendedAim.Y,
                aimX = battle.Player.Aim.X, aimY = battle.Player.Aim.Y, facingX = battle.Player.Facing.X, facingY = battle.Player.Facing.Y,
                battle.Player.KnockbackRemaining, animation = p.Animation, bodyFrame = p.Frame, flash = feedback.Flash(battle.Player.CombatantId) },
            enemy = new { x = battle.Enemy.Position.X, y = battle.Enemy.Position.Y, battle.Enemy.HP, battle.Enemy.PhaseTime,
                state = battle.Enemy.State.ToString(), move = battle.Enemy.Active?.Definition.Id, battle.Enemy.MovementMultiplier,
                speed = battle.Enemy.MoveSpeed, vx = battle.Enemy.Velocity.X, vy = battle.Enemy.Velocity.Y,
                intendedAimX = battle.Enemy.IntendedAim.X, intendedAimY = battle.Enemy.IntendedAim.Y,
                aimX = battle.Enemy.Aim.X, aimY = battle.Enemy.Aim.Y, facingX = battle.Enemy.Facing.X, facingY = battle.Enemy.Facing.Y,
                battle.Enemy.KnockbackRemaining, animation = e.Animation, bodyFrame = e.Frame, flash = feedback.Flash(battle.Enemy.CombatantId) },
            shakeX = feedback.Offset.X, shakeY = feedback.Offset.Y, pointerX = pointer?.X, pointerY = pointer?.Y,
            projectiles = battle.Projectiles.Select(s => new { x = s.Position.X, y = s.Position.Y, s.Distance,
                move = s.Move.Id, owner = s.Owner.SpeciesId, combatant = s.Owner.CombatantId, dx = s.Direction.X, dy = s.Direction.Y, intendedDx = s.IntendedDirection.X, intendedDy = s.IntendedDirection.Y }).ToArray() });
    }
    public void Capture(RenderTarget2D target)
    {
        if (Finished || (newMovesReview ? !requestedFrames.Contains(frame) : frame % 6 != 0 && !requestedFrames.Contains(frame) && frame != 1)) return;
        string folder = Path.Combine(root, Current.Name); Directory.CreateDirectory(folder);
        using var stream = File.Create(Path.Combine(folder, frame.ToString("D4") + ".png"));
        target.SaveAsPng(stream, target.Width, target.Height); imageCount++;
    }
    public void Save()
    {
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "review.json"), JsonSerializer.Serialize(new
        {
            fixtureNotice = "Initial positions/seeds, optional initial enemy HP for lethal case, ordinary input, reset and synthetic screen-pointer probe; production damage/timing/PP/projectiles unchanged",
            completed = Finished, resetClearChecks = clearChecks, impactResetChecks = resetChecks,
            cases = Cases.Select(c => new { c.Name, c.Focus, c.Frames, playerX = c.Player.X, playerY = c.Player.Y,
                enemyX = c.Enemy.X, enemyY = c.Enemy.Y, c.Seed, c.Slot, aimX = c.Aim.X, aimY = c.Aim.Y, c.EnemyHP, c.ResetOnHit, c.Repeat, c.AimProbe,
                c.OrderAt, c.Autonomous, moveX = c.MovementInput.X, moveY = c.MovementInput.Y, c.MovementFrom, c.MovementUntil, c.FixedResetAt, c.PlayerSpecies }),
            results, events, samples
        }, new JsonSerializerOptions { WriteIndented = true }));
    }

    private sealed record ReviewCase(string Name, string Focus, V Player, V Enemy, int? Slot = null,
        V Aim = default, int Seed = 258, int Frames = 210, float EvadeAt = 0, V Evade = default,
        int EnemyHP = 160, bool ResetOnHit = false, bool Repeat = false, bool AimProbe = false,
        V MovementInput = default, int MovementFrom = 1, int MovementUntil = int.MaxValue, int OrderAt = 1,
        bool Autonomous = false, int FixedResetAt = -1, string? PlayerSpecies = null);
    private ReviewCase[] Cases => newMovesReview ? NewMoveCases : movementReview ? MovementCases : impactReview ? ImpactCases : VfxCases;
    private static readonly ReviewCase[] NewMoveCases =
    [
        new("pound", "pound", new(170,135), new(208,135), 0, V.UnitX, Frames:150, PlayerSpecies:"0252"),
        new("leafage", "leafage", new(170,135), new(220,135), 1, V.UnitX, Frames:150, PlayerSpecies:"0252"),
        new("quick-attack", "quick-attack", new(170,135), new(208,135), 2, V.UnitX, Frames:150, PlayerSpecies:"0252"),
        new("leer", "leer", new(170,135), new(220,135), 3, V.UnitX, Frames:150, PlayerSpecies:"0252"),
        new("scratch", "scratch", new(170,135), new(208,135), 0, V.UnitX, Frames:150, PlayerSpecies:"0255"),
        new("ember", "ember", new(170,135), new(220,135), 1, V.UnitX, Frames:150, PlayerSpecies:"0255"),
        new("peck", "peck", new(170,135), new(208,135), 2, V.UnitX, Frames:150, PlayerSpecies:"0255")
    ];
    private static readonly ReviewCase[] MovementCases =
    [
        new("water-retreat", "water-gun", new(220,135), new(300,135), 1, V.UnitX, Frames: 180, MovementInput: -V.UnitX),
        new("water-strafe", "water-gun", new(170,145), new(260,130), 1, V.UnitX, Frames: 180, MovementInput: -V.UnitY),
        new("mud-diagonal", "mud-slap", new(180,150), new(280,130), 2, V.UnitX, Frames: 180, MovementInput: new(-1,-1)),
        new("growl-running", "growl", new(160,160), new(230,135), 3, new(1,-1), Frames: 180, MovementInput: V.UnitX),
        new("tackle-input", "tackle", new(170,150), new(208,150), 0, V.UnitX, Frames: 180, MovementInput: -V.UnitY),
        new("bubble-moving", "bubble", new(230,130), new(170,130), Seed: 3, Frames: 288),
        new("tail-reposition", "tail-whip", new(210,100), new(165,145), Seed: 0, Frames: 210),
        new("obstacle-executing", "water-gun", new(121,106), new(240,160), 1, V.UnitX, Frames: 180, MovementInput: -V.UnitX),
        new("knockback-action", "growl", new(230,130), new(170,130), 3, -V.UnitX, Seed: 3, Frames: 240, OrderAt: 140),
        new("hitstop-moving", "growl", new(230,130), new(170,130), 3, -V.UnitX, Seed: 3, Frames: 240,
            OrderAt: 140, MovementInput: -V.UnitX, MovementFrom: 140),
        new("recovery-facing", "water-gun", new(170,145), new(260,110), 1, V.UnitX, Frames: 150, MovementInput: -V.UnitY),
        new("autonomous-mudkip", "water-gun", new(170,145), new(280,130), 1, Frames: 210, Autonomous: true),
        new("reset-action", "water-gun", new(220,135), new(300,135), 1, V.UnitX, Frames: 120,
            MovementInput: -V.UnitX, MovementUntil: 45, FixedResetAt: 45)
    ];
    private static readonly ReviewCase[] ImpactCases =
    [
        new("tackle-hit", "tackle", new(170, 135), new(208, 135), 0, V.UnitX),
        new("tackle-miss", "tackle", new(170, 135), new(260, 135), 0, -V.UnitX),
        new("tackle-diagonal", "tackle", new(170, 150), new(194, 126), 0, new(1, -1)),
        new("water-hit", "water-gun", new(150, 135), new(230, 135), 1, V.UnitX),
        new("water-miss", "water-gun", new(170, 155), new(110, 95), 1, V.UnitX),
        new("water-diagonal", "water-gun", new(170, 150), new(194, 126), 1, new(1, -1)),
        new("stone-impact", "tackle", new(338, 165), new(372, 165), 0, V.UnitX),
        new("edge-impact", "tackle", new(410, 135), new(444, 135), 0, V.UnitX),
        new("consecutive", "water-gun", new(170, 135), new(230, 135), 1, V.UnitX, Frames: 480, Repeat: true),
        new("lethal", "water-gun", new(170, 135), new(220, 135), 1, V.UnitX, EnemyHP: 3),
        new("growl", "growl", new(170, 155), new(210, 115), 3, new(1, -1)),
        new("tail-whip", "tail-whip", new(210, 100), new(165, 145), Seed: 0),
        new("reset-impact", "tackle", new(170, 135), new(208, 135), 0, V.UnitX, ResetOnHit: true),
        new("aim-shake", "tackle", new(170, 135), new(208, 135), 0, V.UnitX, AimProbe: true),
        new("mud-impact", "mud-slap", new(150, 135), new(220, 135), 2, V.UnitX),
        new("bubble-impact", "bubble", new(225, 95), new(155, 165), Seed: 3, Frames: 288)
    ];
    private static readonly ReviewCase[] VfxCases =
    [
        new("water-hit-east", "water-gun", new(150, 135), new(230, 135), 1, V.UnitX),
        new("water-hit-diagonal", "water-gun", new(170, 150), new(194, 126), 1, new(1, -1)),
        new("water-obstacle", "water-gun", new(345, 165), new(130, 110), 1, V.UnitX),
        new("water-expire", "water-gun", new(170, 155), new(80, 95), 1, V.UnitX),
        new("bubble-hit", "bubble", new(230, 130), new(170, 130), Seed: 3, Frames: 288),
        new("bubble-diagonal", "bubble", new(225, 95), new(155, 165), Seed: 3, Frames: 288),
        new("bubble-miss", "bubble", new(260, 145), new(170, 145), Seed: 3, Frames: 288, EvadeAt: 1.8f, Evade: -V.UnitY),
        new("mud-hit-east", "mud-slap", new(150, 135), new(220, 135), 2, V.UnitX),
        new("mud-diagonal", "mud-slap", new(170, 150), new(194, 126), 2, new(1, -1)),
        new("mud-obstacle", "mud-slap", new(345, 165), new(130, 110), 2, V.UnitX),
        new("mud-expire", "mud-slap", new(170, 155), new(80, 95), 2, V.UnitX),
        new("tackle-hit", "tackle", new(170, 135), new(208, 135), 0, V.UnitX),
        new("tackle-diagonal", "tackle", new(170, 150), new(194, 126), 0, new(1, -1)),
        new("tackle-miss", "tackle", new(170, 135), new(260, 135), 0, -V.UnitX),
        new("growl-hit", "growl", new(170, 135), new(225, 135), 3, V.UnitX),
        new("growl-diagonal", "growl", new(170, 155), new(210, 115), 3, new(1, -1)),
        new("growl-miss", "growl", new(170, 135), new(340, 135), 3, V.UnitX),
        new("tail-hit", "tail-whip", new(230, 130), new(170, 130), Seed: 0),
        new("tail-diagonal", "tail-whip", new(210, 100), new(165, 145), Seed: 0),
        new("tail-miss", "tail-whip", new(245, 135), new(170, 135), Seed: 0, EvadeAt: 1.45f, Evade: V.UnitX)
    ];
}
