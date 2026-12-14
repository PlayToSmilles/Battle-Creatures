using System.Numerics;

namespace LivingEmerald.Core;

public sealed class Battle
{
    public const int UpdatesPerSecond = 60;
    public const float FixedStepSeconds = 1f / UpdatesPerSecond;
    internal const float DashSpeed = 230;
    internal const float DashContactTolerance = 1.5f;
    private readonly Dictionary<string, MoveDefinition> definitions;
    private readonly (SpeciesDefinition Species, Dictionary<string, AnimationClip> Animations) player, enemy;
    private readonly Vector2 playerStart, enemyStart;
    private readonly int seed;
    private readonly PlayerControlMode initialControl;
    private readonly bool autoSelectPlayer;
    private readonly BehaviorProfile playerProfile, enemyProfile;
    private readonly BalanceTrial balanceTrial;
    private Vector2 manualMovement;
    private Vector2? manualAim, manualOrderAim;
    private Random random;
    private bool captureAiDecisions;
    public WorldGeometry World { get; }
    public ProjectileAccuracySettings Accuracy { get; }
    public Fighter Player { get; private set; } = null!;
    public Fighter Enemy { get; private set; } = null!;
    public List<Projectile> Projectiles { get; } = [];
    public List<CombatEvent> Events { get; } = [];
    public float Time { get; private set; }
    public int Hits { get; private set; }
    public int Misses { get; private set; }
    public string Message { get; private set; } = "";
    public bool Finished => Player.Defeated || Enemy.Defeated;
    public PlayerControlMode ControlMode { get; private set; }
    public PlayerControlMode? PendingControlMode { get; private set; }
    public bool ImpactPhysicsEnabled { get; }
    public float HitstopRemaining { get; private set; }
    public float AdvancedTime { get; private set; }
    public bool PausedThisUpdate { get; private set; }
    public bool CaptureAiDecisions
    {
        get => captureAiDecisions;
        set
        {
            if (captureAiDecisions && !value)
            {
                Player.LastAiDecision = Enemy.LastAiDecision = null;
                Player.LastAiPosition = Enemy.LastAiPosition = null;
            }
            captureAiDecisions = value;
        }
    }
    public bool CanManualDodge => ControlMode == PlayerControlMode.Manual && CanDodge(Player, autonomous: false);
    internal bool CanDodge(Fighter actor, bool autonomous) => !Finished && HitstopRemaining <= 1e-6f &&
        actor.Active == null && !actor.IsDodging && actor.KnockbackRemaining <= 0 && actor.DodgeCooldown <= 0 &&
        (actor.PendingSlot == null || autonomous && actor.AutomaticOrder);

    public Battle(WorldGeometry world, Dictionary<string, MoveDefinition> moves,
        (SpeciesDefinition Species, Dictionary<string, AnimationClip> Animations) player,
        (SpeciesDefinition Species, Dictionary<string, AnimationClip> Animations) enemy,
        Vector2 playerPosition, Vector2 enemyPosition, int randomSeed = 258,
        PlayerControlMode initialControl = PlayerControlMode.Manual, bool impactPhysicsEnabled = true, bool autoSelectPlayer = false,
        ProjectileAccuracySettings? accuracy = null, BehaviorProfile playerProfile = BehaviorProfile.Balanced,
        BehaviorProfile enemyProfile = BehaviorProfile.Balanced, BalanceTrial balanceTrial = BalanceTrial.None)
    {
        World = world; definitions = moves; this.player = player; this.enemy = enemy;
        playerStart = playerPosition; enemyStart = enemyPosition; seed = randomSeed;
        this.initialControl = initialControl; ImpactPhysicsEnabled = impactPhysicsEnabled;
        this.autoSelectPlayer = autoSelectPlayer;
        this.playerProfile = playerProfile; this.enemyProfile = enemyProfile; this.balanceTrial = balanceTrial;
        Accuracy = (accuracy ?? ProjectileAccuracySettings.Default).Validate();
        random = new Random(seed); Reset();
    }

    public void Reset()
    {
        Player = new("player", player.Species, playerStart, Vector2.UnitX, definitions, player.Animations, playerProfile, balanceTrial);
        Enemy = new("enemy", enemy.Species, enemyStart, -Vector2.UnitX, definitions, enemy.Animations, enemyProfile, balanceTrial);
        Time = 0; Hits = 0; Misses = 0; Projectiles.Clear(); Events.Clear(); random = new(seed);
        ControlMode = initialControl; PendingControlMode = null; manualMovement = Vector2.Zero;
        manualAim = null; manualOrderAim = null;
        HitstopRemaining = 0; AdvancedTime = 0; PausedThisUpdate = false;
        Message = ControlMode == PlayerControlMode.Manual ? "WASD/setas para mover. 1-4 para atacar." : $"Escolha um golpe. {Player.Name} se move sozinho.";
    }

    public void SetManualMovement(Vector2 direction) => manualMovement = WorldGeometry.NormalizeMovement(direction);
    public bool TryManualDodge()
    {
        if (!CanManualDodge) return false;
        var direction = manualMovement != Vector2.Zero ? manualMovement : WorldGeometry.NormalizeMovement(Player.Facing);
        if (!TryDodge(Player, direction, autonomous: false)) return false;
        Message = "Esquiva!";
        return true;
    }

    internal bool TryDodge(Fighter actor, Vector2 direction, bool autonomous)
    {
        if (direction == Vector2.Zero || !CanDodge(actor, autonomous)) return false;
        actor.PendingSlot = null; actor.AutomaticOrder = false;
        actor.BeginDodge(direction);
        Events.Add(new("dodge", actor.Position, Element.Normal, SourceId: actor.SpeciesId,
            Direction: direction, SourceCombatantId: actor.CombatantId));
        return true;
    }

    internal void AdvanceDodge(Fighter actor, Fighter other, float dt)
    {
        // Clip the last update to the remaining duration; never carry unused distance past a wall.
        float step = Math.Min(dt, actor.DodgeRemaining);
        World.MoveFighter(actor, other, actor.DodgeDirection, ManualDodgeSettings.Speed * (step / dt), dt);
        actor.Facing = actor.DodgeDirection;
        actor.DodgeRemaining = Math.Max(0, actor.DodgeRemaining - dt);
        if (actor.DodgeRemaining < 1e-6f) { actor.DodgeRemaining = 0; actor.State = BrainState.Idle; }
    }
    public void SetManualAim(Vector2 direction)
    {
        var normalized = WorldGeometry.NormalizeMovement(direction);
        if (normalized != Vector2.Zero) manualAim = normalized;
    }

    public void ToggleControl()
    {
        var requested = (PendingControlMode ?? ControlMode) == PlayerControlMode.Manual ? PlayerControlMode.Autonomous : PlayerControlMode.Manual;
        if (Player.Active != null || Player.IsManualDodging || HitstopRemaining > 1e-6f)
        {
            PendingControlMode = requested == ControlMode ? null : requested;
            Message = PendingControlMode == null ? "Troca de controle cancelada." : "Troca agendada para apos a recuperacao.";
        }
        else ChangeControl(requested);
    }

    private void ChangeControl(PlayerControlMode mode)
    {
        ControlMode = mode; PendingControlMode = null;
        Player.PendingSlot = null; Player.AutomaticOrder = false; Player.EscapeTime = 0; Player.BlockedTime = 0;
        Player.PositionPlan = default; Player.PositionUntil = Player.DefendUntil = 0; Player.LastAiPosition = null;
        manualOrderAim = null;
        Player.Velocity = Vector2.Zero;
        if (!Player.Defeated) Player.State = BrainState.Idle;
        Message = mode == PlayerControlMode.Manual ? "Controle manual. WASD/setas para mover." : "Controle autonomo. Escolha um golpe.";
        Events.Add(new("control", Player.Position, Element.Normal, mode.ToString()));
    }

    private void UpdateManual(float dt)
    {
        Player.Velocity = Vector2.Zero;
        if (Player.Defeated) return;
        if (Player.IsManualDodging)
        {
            AdvanceDodge(Player, Enemy, dt);
            return;
        }
        if (Player.Active != null)
        {
            World.MoveFighter(Player, Enemy, manualMovement, Player.MoveSpeed, dt);
            return; // Keep action state and committed facing; only voluntary translation changes.
        }
        if (manualMovement != Vector2.Zero) Player.Facing = manualMovement;
        if (Player.PendingSlot != null) { TryStart(Player, Enemy, directedAim: manualOrderAim ?? Player.Facing); return; }
        World.MoveFighter(Player, Enemy, manualMovement, Player.MoveSpeed, dt);
        Player.State = Player.Velocity.LengthSquared() > 1 ? BrainState.Moving : BrainState.Idle;
    }

    public bool Order(int slot)
    {
        if (slot < 0 || slot >= 4 || Finished) { Message = "Batalha encerrada. R para reiniciar."; return false; }
        if (Player.IsManualDodging) { Message = "Aguarde o fim da esquiva."; return false; }
        if (Player.Active != null) { Message = $"{Player.Name} esta executando uma ordem."; return false; }
        if (!Player.Moves[slot].Available)
        {
            Message = Player.Moves[slot].PP == 0 ? "Sem PP para esse golpe." : "Golpe em recarga.";
            return false;
        }
        // Exactly one pending order, replaceable before preparation; never an unlimited queue.
        Player.PendingSlot = slot; Player.AutomaticOrder = false;
        Player.PositionUntil = 0;
        manualOrderAim = ControlMode == PlayerControlMode.Manual
            ? manualAim ?? (manualMovement != Vector2.Zero ? manualMovement : Player.Facing) : null;
        Message = "Ordem recebida: " + Player.Moves[slot].Definition.Name;
        return true;
    }

    public static bool InRange(Fighter a, Fighter b, MoveDefinition move) => Vector2.Distance(a.Position, b.Position) <= move.Range;
    internal bool HasTargetLine(Fighter actor, Fighter target) => HasTargetLine(actor.Position, target.Position);
    internal bool HasTargetLine(Vector2 from, Vector2 to) => World.ClearLine(from, to, 3);

    public void Update(float dt)
    {
        if (dt <= 0 || dt > .1f) throw new ArgumentOutOfRangeException(nameof(dt));
        AdvancedTime = 0; PausedThisUpdate = HitstopRemaining > 1e-6f;
        if (PausedThisUpdate) { HitstopRemaining = Math.Max(0, HitstopRemaining - dt); return; }
        AdvancedTime = dt;
        Time += dt;
        Player.Tick(dt, Events); Enemy.Tick(dt, Events);
        if (Finished) { Player.CancelDodge(); Enemy.CancelDodge(); Projectiles.Clear(); return; }
        if (ControlMode == PlayerControlMode.Manual) UpdateManual(dt);
        else AutonomousController.Think(this, Player, Enemy, enemy: false, autoSelectPlayer, dt, random);
        AutonomousController.Think(this, Enemy, Player, enemy: true, autoSelect: true, dt, random);
        UpdateAction(Player, Enemy, dt);
        if (!Finished) UpdateAction(Enemy, Player, dt);
        UpdateProjectiles(dt);
        if (!Finished) { Player.MovePush(World, Enemy, dt); Enemy.MovePush(World, Player, dt); }
        if (PendingControlMode is { } mode && Player.Active == null && !Player.IsManualDodging) ChangeControl(mode);
        if (Finished)
        {
            Player.CancelDodge(); Enemy.CancelDodge();
            Player.ClearPush(); Enemy.ClearPush(); Projectiles.Clear();
            Message = Enemy.Defeated ? "Vitoria! R para uma nova batalha." : "Derrota. R para tentar novamente.";
            Events.Add(new("finish", (Enemy.Defeated ? Enemy : Player).Position, Element.Normal, Message));
        }
    }

    internal void TryStart(Fighter actor, Fighter target, Vector2? directedAim = null)
    {
        if (actor.PendingSlot is not int index || actor.Active != null || actor.IsManualDodging) return;
        var slot = actor.Moves[index];
        if (!slot.Available) { actor.PendingSlot = null; actor.AutomaticOrder = false; return; }
        if (directedAim == null && (!InRange(actor, target, slot.Definition) || !HasTargetLine(actor, target))) return;
        actor.PendingSlot = null; actor.AutomaticOrder = false;
        actor.Active = slot; actor.PhaseTime = 0;
        actor.State = BrainState.Preparing;
        actor.IntendedAim = WorldGeometry.NormalizeMovement(directedAim ?? target.Position - actor.Position);
        actor.Aim = actor.IntendedAim;
        if (slot.Definition.Category == MoveCategory.Projectile && actor.Aim != Vector2.Zero)
        {
            float halfAngle = Accuracy.HalfAngleRadians(actor.Stage(AttributeKind.Accuracy));
            if (halfAngle > 0)
                actor.Aim = Vector2.Transform(actor.IntendedAim, Matrix3x2.CreateRotation((float)(2 * random.NextDouble() - 1) * halfAngle));
        }
        actor.Facing = actor.Aim; actor.CastOrigin = actor.Position;
        actor.Released = false; actor.Contacted = false;
        actor.Velocity = Vector2.Zero; slot.PP--; slot.Cooldown = slot.Definition.Cooldown;
        Events.Add(new("prepare", actor.Position, slot.Definition.Element, slot.Definition.Name,
            slot.Definition.Id, actor.SpeciesId, actor.Aim, SourceCombatantId: actor.CombatantId, Presentation: slot.Definition.Presentation));
    }

    private void UpdateAction(Fighter actor, Fighter target, float dt)
    {
        if (actor.Active is not { } slot || actor.Defeated || target.Defeated) return;
        var move = slot.Definition;
        actor.PhaseTime += dt;
        if (actor.State == BrainState.Preparing)
        {
            if (actor.PhaseTime >= move.Windup)
            {
                actor.State = BrainState.Executing; actor.PhaseTime = 0;
                if (move.Category == MoveCategory.PhysicalDash)
                    Events.Add(new("execute", actor.Position, move.Element, MoveId: move.Id,
                        SourceId: actor.SpeciesId, Direction: actor.Aim, SourceCombatantId: actor.CombatantId, Presentation: move.Presentation));
                // Aim remains the visible direction chosen at preparation; no homing.
            }
            return;
        }
        if (actor.State == BrainState.Recovering)
        {
            if (actor.PhaseTime >= move.Recovery) { actor.Active = null; actor.State = BrainState.Idle; actor.PhaseTime = 0; actor.PositionUntil = 0; }
            return;
        }
        var clip = actor.Animations[move.Animation];
        float execution = move.ExecutionDuration(clip);
        float hitTime = (float)clip.HitTime;
        if (actor.PhaseTime >= hitTime && !actor.Released)
        {
            actor.Released = true;
            if (move.Category == MoveCategory.Projectile)
            {
                var shot = new Projectile(actor, move, actor.Position + actor.Aim * (actor.Radius + move.ProjectileRadius + 1),
                    actor.Aim, actor.IntendedAim);
                Projectiles.Add(shot);
                Events.Add(new("launch", actor.Position, move.Element, MoveId: move.Id,
                    SourceId: actor.SpeciesId, Direction: actor.Aim, Shot: shot, SourceCombatantId: actor.CombatantId, Presentation: move.Presentation));
            }
            else if (move.Category == MoveCategory.Attribute)
            {
                Events.Add(new("wave", actor.Position, move.Element, move.Name, move.Id, actor.SpeciesId, actor.Aim,
                    SourceCombatantId: actor.CombatantId, Presentation: move.Presentation));
                if (InRange(actor, target, move) && World.ClearLine(actor.Position, target.Position, 1)) ApplyHit(actor, target, move);
                else Miss(actor.Position, move, actor, "range");
            }
        }
        if (move.Category == MoveCategory.PhysicalDash)
        {
            var (start, end) = DashWindow(clip);
            if (actor.PhaseTime >= start && actor.PhaseTime <= end)
            {
                var before = actor.Position;
                actor.Position = World.Move(actor.Position, actor.ConstrainMovement(actor.Aim * DashSpeed * dt), actor.Radius, target.Position, target.Radius);
                actor.Velocity = (actor.Position - before) / dt;
                if (!actor.Contacted && actor.PhaseTime >= hitTime &&
                    Vector2.Distance(actor.Position, target.Position) <= actor.Radius + target.Radius + DashContactTolerance)
                { actor.Contacted = true; ApplyHit(actor, target, move); }
            }
        }
        if (actor.PhaseTime >= execution)
        {
            if (move.Category == MoveCategory.PhysicalDash && !actor.Contacted) Miss(actor.Position, move, actor, "miss");
            actor.State = BrainState.Recovering; actor.PhaseTime = 0; actor.Velocity = Vector2.Zero;
        }
    }

    internal static (float Start, float End) DashWindow(AnimationClip clip) =>
        (clip.Ticks.Take(clip.RushFrame ?? 0).Sum() / 60f, clip.Ticks.Take(clip.ReturnFrame ?? clip.Ticks.Length).Sum() / 60f + .12f);

    private void UpdateProjectiles(float dt)
    {
        foreach (var p in Projectiles)
        {
            if (Finished) break;
            var target = p.Owner == Player ? Enemy : Player;
            var next = p.Position + p.Direction * p.Move.ProjectileSpeed * dt;
            if (FirstProjectileContact(p, next, target) is { } contact)
            {
                p.Expired = true;
                if (contact.Blocked) Miss(contact.Point, p.Move, p.Owner, "obstacle", p);
                else ApplyHit(p.Owner, target, p.Move, p);
            }
            p.Position = next; p.Distance += p.Move.ProjectileSpeed * dt;
            if (!p.Expired && p.Distance >= p.Move.Range) { p.Expired = true; Miss(p.Position, p.Move, p.Owner, "expired", p); }
        }
        Projectiles.RemoveAll(p => p.Expired);
    }

    // Projection through the current scene, with both fighters held at their current positions.
    public Vector2 ProjectProjectilePath(Projectile shot)
    {
        var bounds = World.Bounds;
        float remaining = Math.Max(0, shot.Move.Range - shot.Distance);
        // A straight segment cannot stay in the arena beyond its diagonal.
        float diagonal = new Vector2(bounds.Width, bounds.Height).Length();
        var end = shot.Position + shot.Direction * Math.Min(remaining, diagonal + 2);
        var target = shot.Owner == Player ? Enemy : Player;
        return FirstProjectileContact(shot, end, target)?.Point ?? end;
    }

    internal (Vector2 Point, bool Blocked)? FirstProjectileContact(Projectile shot, Vector2 next, Fighter? target)
    {
        // Obstacles stop the shot before it can hit a target behind them.
        int steps = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(shot.Position, next) / 1.5f));
        for (int i = 1; i <= steps; i++)
        {
            var point = Vector2.Lerp(shot.Position, next, i / (float)steps);
            if (World.Blocked(point, shot.Move.ProjectileRadius)) return (point, true);
            if (target != null && WorldGeometry.SegmentHitsCircle(shot.Position, point, target.Position, target.Radius + shot.Move.ProjectileRadius))
                return (point, false);
        }
        return null;
    }

    private void ApplyHit(Fighter actor, Fighter target, MoveDefinition move, Projectile? shot = null)
    {
        int damage = Damage.Calculate(actor, target, move, out float? effectiveness);
        bool immune = effectiveness == 0;
        int previousHP = target.HP;
        if (damage > 0) target.TakeDamage(damage);
        int lostHP = previousHP - target.HP;
        var direction = shot?.Direction ?? actor.Aim;
        if (lostHP > 0 && ImpactPhysicsEnabled && move.Impact is { } impact)
        {
            target.Push(direction, impact.Knockback);
            HitstopRemaining = Math.Max(HitstopRemaining, impact.HitstopSeconds);
        }
        StatChange? change = !immune && !target.Defeated && move.Debuff is { } stat &&
            (move.DebuffChance >= 100 || move.DebuffChance > 0 && random.NextDouble() * 100 < move.DebuffChance)
            ? target.ApplyEffect(stat, move.StageDelta, move.DebuffDuration) : null;
        Hits++;
        Events.Add(new("hit", target.Position, move.Element, damage > 0 ? "-" + damage : change?.Caption ?? "",
            move.Id, actor.SpeciesId, direction, immune ? "immune" : move.Category == MoveCategory.Attribute ? "attribute" : "pokemon", shot,
            lostHP, target.SpeciesId, immune ? null : move.Impact, actor.CombatantId, target.CombatantId, change, effectiveness, move.Presentation));
    }
    private void Miss(Vector2 p, MoveDefinition move, Fighter actor, string outcome, Projectile? shot = null)
    {
        Misses++;
        Events.Add(new("miss", p, move.Element, MoveId: move.Id, SourceId: actor.SpeciesId,
            Direction: shot?.Direction ?? actor.Aim, Outcome: outcome, Shot: shot, SourceCombatantId: actor.CombatantId, Presentation: move.Presentation));
    }
}
