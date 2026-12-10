using System.Numerics;

namespace LivingEmerald.Core;

public sealed class Battle
{
    private readonly Dictionary<string, MoveDefinition> definitions;
    private readonly Dictionary<string, AnimationClip> mudkipAnimations, squirtleAnimations;
    private readonly Vector2 playerStart, enemyStart;
    private readonly int seed;
    private readonly PlayerControlMode initialControl;
    private Vector2 manualMovement;
    private Vector2? manualAim, manualOrderAim;
    private Random random;
    public WorldGeometry World { get; }
    public Fighter Player { get; private set; } = null!;
    public Fighter Enemy { get; private set; } = null!;
    public List<Projectile> Projectiles { get; } = [];
    public List<CombatEvent> Events { get; } = [];
    public float Time { get; private set; }
    public int Hits { get; private set; }
    public int Misses { get; private set; }
    public string Message { get; private set; } = "Escolha um golpe. Mudkip se move sozinho.";
    public bool Finished => Player.Defeated || Enemy.Defeated;
    public PlayerControlMode ControlMode { get; private set; }
    public PlayerControlMode? PendingControlMode { get; private set; }
    public bool ImpactPhysicsEnabled { get; }
    public float HitstopRemaining { get; private set; }
    public float AdvancedTime { get; private set; }
    public bool PausedThisUpdate { get; private set; }

    public Battle(WorldGeometry world, Dictionary<string, MoveDefinition> moves,
        Dictionary<string, AnimationClip> mudkip, Dictionary<string, AnimationClip> squirtle,
        Vector2 playerPosition, Vector2 enemyPosition, int randomSeed = 258,
        PlayerControlMode initialControl = PlayerControlMode.Manual, bool impactPhysicsEnabled = true)
    {
        World = world; definitions = moves; mudkipAnimations = mudkip; squirtleAnimations = squirtle;
        playerStart = playerPosition; enemyStart = enemyPosition; seed = randomSeed;
        this.initialControl = initialControl; ImpactPhysicsEnabled = impactPhysicsEnabled;
        random = new Random(seed); Reset();
    }

    public void Reset()
    {
        Player = new("Mudkip", "0258", playerStart, Vector2.UnitX,
            new[] { "tackle", "water-gun", "mud-slap", "growl" }.Select(id => definitions[id]), mudkipAnimations);
        Enemy = new("Squirtle", "0007", enemyStart, -Vector2.UnitX,
            new[] { "tackle", "water-gun", "bubble", "tail-whip" }.Select(id => definitions[id]), squirtleAnimations);
        Time = 0; Hits = 0; Misses = 0; Projectiles.Clear(); Events.Clear(); random = new(seed);
        ControlMode = initialControl; PendingControlMode = null; manualMovement = Vector2.Zero;
        manualAim = null; manualOrderAim = null;
        HitstopRemaining = 0; AdvancedTime = 0; PausedThisUpdate = false;
        Message = ControlMode == PlayerControlMode.Manual ? "WASD/setas para mover. 1-4 para atacar." : "Escolha um golpe. Mudkip se move sozinho.";
    }

    public void SetManualMovement(Vector2 direction) => manualMovement = WorldGeometry.NormalizeMovement(direction);
    public void SetManualAim(Vector2 direction)
    {
        var normalized = WorldGeometry.NormalizeMovement(direction);
        if (normalized != Vector2.Zero) manualAim = normalized;
    }

    public void ToggleControl()
    {
        var requested = (PendingControlMode ?? ControlMode) == PlayerControlMode.Manual ? PlayerControlMode.Autonomous : PlayerControlMode.Manual;
        if (Player.Active != null || HitstopRemaining > 1e-6f)
        {
            PendingControlMode = requested == ControlMode ? null : requested;
            Message = PendingControlMode == null ? "Troca de controle cancelada." : "Troca agendada para apos a recuperacao.";
        }
        else ChangeControl(requested);
    }

    private void ChangeControl(PlayerControlMode mode)
    {
        ControlMode = mode; PendingControlMode = null;
        Player.PendingSlot = null; Player.DodgeTime = 0; Player.EscapeTime = 0; Player.BlockedTime = 0;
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
        if (Player.Active != null) { Message = "Mudkip esta executando uma ordem."; return false; }
        if (!Player.Moves[slot].Available)
        {
            Message = Player.Moves[slot].PP == 0 ? "Sem PP para esse golpe." : "Golpe em recarga.";
            return false;
        }
        // Exactly one pending order, replaceable before preparation; never an unlimited queue.
        Player.PendingSlot = slot;
        manualOrderAim = ControlMode == PlayerControlMode.Manual
            ? manualAim ?? (manualMovement != Vector2.Zero ? manualMovement : Player.Facing) : null;
        Message = "Ordem recebida: " + Player.Moves[slot].Definition.Name;
        return true;
    }

    public static bool InRange(Fighter a, Fighter b, MoveDefinition move) => Vector2.Distance(a.Position, b.Position) <= move.Range;

    public void Update(float dt)
    {
        if (dt <= 0 || dt > .1f) throw new ArgumentOutOfRangeException(nameof(dt));
        AdvancedTime = 0; PausedThisUpdate = HitstopRemaining > 1e-6f;
        if (PausedThisUpdate) { HitstopRemaining = Math.Max(0, HitstopRemaining - dt); return; }
        AdvancedTime = dt;
        Time += dt;
        Player.Tick(dt); Enemy.Tick(dt);
        if (Finished) { Projectiles.Clear(); return; }
        if (ControlMode == PlayerControlMode.Manual) UpdateManual(dt);
        else AutonomousController.Think(this, Player, Enemy, false, dt, random);
        AutonomousController.Think(this, Enemy, Player, true, dt, random);
        UpdateAction(Player, Enemy, dt);
        if (!Finished) UpdateAction(Enemy, Player, dt);
        UpdateProjectiles(dt);
        if (!Finished) { Player.MovePush(World, Enemy, dt); Enemy.MovePush(World, Player, dt); }
        if (PendingControlMode is { } mode && Player.Active == null) ChangeControl(mode);
        if (Finished)
        {
            Player.ClearPush(); Enemy.ClearPush(); Projectiles.Clear();
            Message = Enemy.Defeated ? "Vitoria! R para uma nova batalha." : "Derrota. R para tentar novamente.";
            Events.Add(new("finish", (Enemy.Defeated ? Enemy : Player).Position, Element.Normal, Message));
        }
    }

    internal void TryStart(Fighter actor, Fighter target, Vector2? directedAim = null)
    {
        if (actor.PendingSlot is not int index || actor.Active != null) return;
        var slot = actor.Moves[index];
        if (!slot.Available) { actor.PendingSlot = null; return; }
        if (directedAim == null && (!InRange(actor, target, slot.Definition) || !World.ClearLine(actor.Position, target.Position, 3))) return;
        actor.PendingSlot = null; actor.Active = slot; actor.PhaseTime = 0;
        actor.State = BrainState.Preparing;
        actor.Aim = WorldGeometry.NormalizeMovement(directedAim ?? target.Position - actor.Position);
        actor.Facing = actor.Aim; actor.CastOrigin = actor.Position;
        actor.Released = false; actor.Contacted = false;
        actor.Velocity = Vector2.Zero; slot.PP--; slot.Cooldown = slot.Definition.Cooldown;
        Events.Add(new("prepare", actor.Position, slot.Definition.Element, slot.Definition.Name,
            slot.Definition.Id, actor.SpeciesId, actor.Aim));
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
                // Aim remains the visible direction chosen at preparation; no homing.
            }
            return;
        }
        if (actor.State == BrainState.Recovering)
        {
            if (actor.PhaseTime >= move.Recovery) { actor.Active = null; actor.State = BrainState.Idle; actor.PhaseTime = 0; }
            return;
        }
        var clip = actor.Animations[move.Animation];
        float execution = Math.Max(move.Execution, (float)clip.Duration);
        float hitTime = (float)clip.HitTime;
        if (actor.PhaseTime >= hitTime && !actor.Released)
        {
            actor.Released = true;
            if (move.Category == MoveCategory.Projectile)
            {
                var shot = new Projectile(actor, move, actor.Position + actor.Aim * (actor.Radius + move.ProjectileRadius + 1), actor.Aim);
                Projectiles.Add(shot);
                Events.Add(new("launch", actor.Position, move.Element, MoveId: move.Id,
                    SourceId: actor.SpeciesId, Direction: actor.Aim, Shot: shot));
            }
            else if (move.Category == MoveCategory.Attribute)
            {
                Events.Add(new("wave", actor.Position, move.Element, move.Name, move.Id, actor.SpeciesId, actor.Aim));
                if (InRange(actor, target, move) && World.ClearLine(actor.Position, target.Position, 1)) ApplyHit(actor, target, move);
                else Miss(actor.Position, move, actor, "range");
            }
        }
        if (move.Category == MoveCategory.PhysicalDash)
        {
            float rushTime = clip.Ticks.Take(clip.RushFrame ?? 0).Sum() / 60f;
            float returnTime = clip.Ticks.Take(clip.ReturnFrame ?? clip.Ticks.Length).Sum() / 60f;
            if (actor.PhaseTime >= rushTime && actor.PhaseTime <= returnTime + .12f)
            {
                var before = actor.Position;
                actor.Position = World.Move(actor.Position, actor.ConstrainMovement(actor.Aim * 230 * dt), actor.Radius, target.Position, target.Radius);
                actor.Velocity = (actor.Position - before) / dt;
                if (!actor.Contacted && actor.PhaseTime >= hitTime &&
                    Vector2.Distance(actor.Position, target.Position) <= actor.Radius + target.Radius + 1.5f)
                { actor.Contacted = true; ApplyHit(actor, target, move); }
            }
        }
        if (actor.PhaseTime >= execution)
        {
            if (move.Category == MoveCategory.PhysicalDash && !actor.Contacted) Miss(actor.Position, move, actor, "miss");
            actor.State = BrainState.Recovering; actor.PhaseTime = 0; actor.Velocity = Vector2.Zero;
        }
    }

    private void UpdateProjectiles(float dt)
    {
        foreach (var p in Projectiles)
        {
            if (Finished) break;
            var target = p.Owner == Player ? Enemy : Player;
            var next = p.Position + p.Direction * p.Move.ProjectileSpeed * dt;
            // Test along the entire segment; obstacles stop the shot before it can hit a target behind them.
            int steps = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(p.Position, next) / 1.5f));
            for (int i = 1; i <= steps; i++)
            {
                var point = Vector2.Lerp(p.Position, next, i / (float)steps);
                if (World.Blocked(point, p.Move.ProjectileRadius)) { p.Expired = true; Miss(point, p.Move, p.Owner, "obstacle", p); break; }
                if (WorldGeometry.SegmentHitsCircle(p.Position, point, target.Position, target.Radius + p.Move.ProjectileRadius))
                { p.Expired = true; ApplyHit(p.Owner, target, p.Move, p); break; }
            }
            p.Position = next; p.Distance += p.Move.ProjectileSpeed * dt;
            if (!p.Expired && p.Distance >= p.Move.Range) { p.Expired = true; Miss(p.Position, p.Move, p.Owner, "expired", p); }
        }
        Projectiles.RemoveAll(p => p.Expired);
    }

    private void ApplyHit(Fighter actor, Fighter target, MoveDefinition move, Projectile? shot = null)
    {
        int damage = Damage.Calculate(actor, target, move);
        int previousHP = target.HP;
        if (damage > 0) target.TakeDamage(damage);
        int lostHP = previousHP - target.HP;
        var direction = shot?.Direction ?? actor.Aim;
        if (lostHP > 0 && ImpactPhysicsEnabled && move.Impact is { } impact)
        {
            target.Push(direction, impact.Knockback);
            HitstopRemaining = Math.Max(HitstopRemaining, impact.HitstopSeconds);
        }
        if (!target.Defeated && move.Debuff is { } stat) target.ApplyEffect(stat, move.DebuffMultiplier, move.DebuffDuration);
        Hits++;
        string attribute = move.Debuff switch { AttributeKind.Attack => "ATAQUE", AttributeKind.Defense => "DEFESA", _ => "VELOCIDADE" };
        Events.Add(new("hit", target.Position, move.Element, damage > 0 ? "-" + damage : attribute + " -",
            move.Id, actor.SpeciesId, direction, move.Category == MoveCategory.Attribute ? "attribute" : "pokemon", shot,
            lostHP, target.SpeciesId, move.Impact));
    }
    private void Miss(Vector2 p, MoveDefinition move, Fighter actor, string outcome, Projectile? shot = null)
    {
        Misses++;
        Events.Add(new("miss", p, move.Element, MoveId: move.Id, SourceId: actor.SpeciesId,
            Direction: shot?.Direction ?? actor.Aim, Outcome: outcome, Shot: shot));
    }
}
