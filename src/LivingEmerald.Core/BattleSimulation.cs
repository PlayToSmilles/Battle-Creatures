using System.Numerics;
using System.Text.Json.Serialization;

namespace LivingEmerald.Core;

public sealed record SimulationSettings(int Battles, int InitialSeed, int LimitSeconds,
    BehaviorProfile FirstProfile = BehaviorProfile.Balanced, BehaviorProfile SecondProfile = BehaviorProfile.Balanced,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] BalanceTrial BalanceTrial = BalanceTrial.None)
{
    public const int MaxBattles = 10_000;
    public const int MaxLimitSeconds = 600;

    public void Validate()
    {
        if (Battles is < 1 or > MaxBattles)
            throw new InvalidDataException($"Batalhas de 1 a {MaxBattles}.");
        if (LimitSeconds is < 1 or > MaxLimitSeconds)
            throw new InvalidDataException($"Limite de 1 a {MaxLimitSeconds} segundos.");
        _ = BehaviorPreferences.For(FirstProfile, BalanceTrial);
        _ = BehaviorPreferences.For(SecondProfile, BalanceTrial);
    }
}

public sealed record SimulationArena(Box Bounds, Box[] Obstacles, float LeftX, float LeftY, float RightX, float RightY)
{
    [JsonIgnore]
    public Vector2 Left => new(LeftX, LeftY);
    [JsonIgnore]
    public Vector2 Right => new(RightX, RightY);
}

public sealed record SimulationParticipant(SpeciesDefinition Species, AnimationClip[] Animations);
public enum SimulationWinner { First, Second, Draw }

public sealed record SimulatedBattle(int Seed, bool FirstOnLeft, int Ticks, SimulationWinner Winner, int FirstHP, int SecondHP)
{
    public double Seconds => Ticks / (double)Battle.UpdatesPerSecond;
    public bool ReachedTimeLimit => Winner == SimulationWinner.Draw;
}

public sealed record SimulatedMove(string MoveId, bool Offensive, int Uses, int Hits, int Misses, long Damage,
    int ImmuneContacts = 0, int EffectsApplied = 0)
{
    public double? HitRate => Offensive && Hits + Misses > 0 ? Hits / (double)(Hits + Misses) : null;
}

public sealed record SimulationStats(string Id, string Name, int Battles, int Wins, int Losses, int Draws, double? AverageRemainingHP,
    long DamageDealt, long DamageTaken, SimulatedMove[] Moves, int Dodges = 0, int NavigationRecoveries = 0)
{
    public double? WinRate => Battles > 0 ? Wins / (double)Battles : null;
}

public sealed record BattleSimulationResult(SimulationSettings Settings, SimulationArena Arena, SimulationParticipant First,
    SimulationParticipant Second, MoveDefinition[] Moves, SimulatedBattle[] Battles, bool Cancelled,
    SimulationStats[] Combatants, SimulationStats[] Species, ProjectileAccuracySettings Accuracy)
{
    public int Draws => Battles.Count(b => b.Winner == SimulationWinner.Draw);
    public int TimeLimits => Battles.Count(b => b.ReachedTimeLimit);
    public double? AverageSeconds => Battles.Length > 0 ? Battles.Average(b => b.Seconds) : null;
    public int UpdatesPerSecond => Battle.UpdatesPerSecond;
    public int FormatVersion => 7;
}

public readonly record struct SimulationCombatantSample(string CombatantId, bool Moving, bool Retreating, bool Idle,
    bool Exposed, int EmptySlots, bool OffensivePpExhausted, AiDecision? Decision);

// Events are a read-only view for the duration of the callback. Samples are ordered by entrant, regardless of side.
public readonly record struct SimulationSample(int BattleIndex, int Tick, bool Advanced, SimulationCombatantSample First,
    SimulationCombatantSample Second, IReadOnlyList<CombatEvent> Events);

// Orchestrates independent instances of the production Battle, with no graphics or real-time waits.
public sealed class BattleSimulation
{
    private readonly SimulationSettings settings;
    private readonly ProjectileAccuracySettings accuracy;
    private readonly SimulationArena arena;
    private readonly WorldGeometry world;
    private readonly Dictionary<string, MoveDefinition> moves;
    private readonly (SpeciesDefinition Species, Dictionary<string, AnimationClip> Animations) first, second;

    public BattleSimulation(SimulationSettings settings, SimulationArena arena, IReadOnlyDictionary<string, MoveDefinition> moves,
        (SpeciesDefinition Species, Dictionary<string, AnimationClip> Animations) first,
        (SpeciesDefinition Species, Dictionary<string, AnimationClip> Animations) second, ProjectileAccuracySettings? accuracy = null)
    {
        settings.Validate();
        this.settings = settings;
        this.accuracy = (accuracy ?? ProjectileAccuracySettings.Default).Validate();
        this.arena = arena with { Obstacles = [.. arena.Obstacles] };
        world = new(arena.Bounds, this.arena.Obstacles);
        this.moves = new(moves);
        this.first = Snapshot(first);
        this.second = Snapshot(second);

        float largest = Math.Max(first.Species.Radius, second.Species.Radius);
        if (world.Blocked(arena.Left, largest) || world.Blocked(arena.Right, largest) ||
            Vector2.Distance(arena.Left, arena.Right) < first.Species.Radius + second.Species.Radius)
            throw new InvalidDataException("As especies nao cabem nas posicoes iniciais dos dois lados.");
    }

    public BattleSimulationResult Run(CancellationToken cancellation = default, Action<int>? onBattleCompleted = null,
        Action<SimulationSample>? observe = null)
    {
        var rows = new List<SimulatedBattle>(settings.Battles);
        var firstStats = new Statistics("first", first.Species.Name);
        var secondStats = new Statistics("second", second.Species.Name);

        for (int i = 0; i < settings.Battles && !cancellation.IsCancellationRequested; i++)
        {
            bool firstOnLeft = i % 2 == 0;
            int seed = unchecked(settings.InitialSeed + i / 2);
            var battle = new Battle(world, moves, firstOnLeft ? first : second, firstOnLeft ? second : first,
                arena.Left, arena.Right, seed, PlayerControlMode.Autonomous, autoSelectPlayer: true, accuracy: accuracy,
                playerProfile: firstOnLeft ? settings.FirstProfile : settings.SecondProfile,
                enemyProfile: firstOnLeft ? settings.SecondProfile : settings.FirstProfile, balanceTrial: settings.BalanceTrial);
            var leftEvents = new Statistics("", "");
            var rightEvents = new Statistics("", "");
            var eventView = observe != null ? battle.Events.AsReadOnly() : null;
            battle.CaptureAiDecisions = observe != null;
            int ticks = 0;

            while (!battle.Finished && ticks < settings.LimitSeconds * Battle.UpdatesPerSecond && !cancellation.IsCancellationRequested)
            {
                battle.Update(Battle.FixedStepSeconds);
                ticks++;
                if (observe != null)
                {
                    var left = Observe(battle, battle.Player, battle.Enemy);
                    var right = Observe(battle, battle.Enemy, battle.Player);
                    observe(new(i, ticks, battle.AdvancedTime > 0, firstOnLeft ? left : right, firstOnLeft ? right : left, eventView!));
                }
                foreach (var e in battle.Events)
                {
                    bool fromLeft = e.SourceCombatantId == battle.Player.CombatantId;
                    var source = fromLeft ? leftEvents : rightEvents;
                    if (e.Kind == "dodge") { source.Dodges++; continue; }
                    if (e.MoveId.Length == 0) continue;
                    var target = fromLeft ? rightEvents : leftEvents;
                    source.Record(e, moves[e.MoveId]);
                    target.DamageTaken += e.HpLost ?? 0;
                }
                battle.Events.Clear();
            }
            if (!battle.Finished && ticks < settings.LimitSeconds * Battle.UpdatesPerSecond) break;

            var a = firstOnLeft ? battle.Player : battle.Enemy;
            var b = firstOnLeft ? battle.Enemy : battle.Player;
            leftEvents.NavigationRecoveries = battle.Player.NavigationRecoveries;
            rightEvents.NavigationRecoveries = battle.Enemy.NavigationRecoveries;
            var winner = b.Defeated ? SimulationWinner.First : a.Defeated ? SimulationWinner.Second : SimulationWinner.Draw;
            var row = new SimulatedBattle(seed, firstOnLeft, ticks, winner, a.HP, b.HP);
            firstStats.Finish(firstOnLeft ? leftEvents : rightEvents, a.HP, winner is SimulationWinner.First, winner is SimulationWinner.Draw);
            secondStats.Finish(firstOnLeft ? rightEvents : leftEvents, b.HP, winner is SimulationWinner.Second, winner is SimulationWinner.Draw);
            rows.Add(row);
            onBattleCompleted?.Invoke(rows.Count);
        }

        var species = new Dictionary<string, Statistics>();
        CountSpecies(first.Species, firstStats);
        CountSpecies(second.Species, secondStats);
        return new(settings, arena with { Obstacles = [.. arena.Obstacles] }, Export(first), Export(second),
            moves.Values.OrderBy(m => m.Id, StringComparer.Ordinal).ToArray(), rows.ToArray(), rows.Count != settings.Battles,
            [firstStats.Export(), secondStats.Export()], species.Values.Select(s => s.Export()).ToArray(), accuracy);

        void CountSpecies(SpeciesDefinition definition, Statistics stats)
        {
            if (!species.TryGetValue(definition.Id, out var aggregate))
                species.Add(definition.Id, aggregate = new(definition.Id, definition.Name));
            aggregate.Merge(stats);
        }
    }

    private static SimulationCombatantSample Observe(Battle battle, Fighter actor, Fighter opponent)
    {
        bool moving = actor.Velocity.LengthSquared() > 1e-6f;
        bool retreating = moving && actor.Active == null && !actor.IsDodging && actor.PositionPlan.Kind == AiPositionKind.Retreat &&
            Vector2.Dot(actor.Velocity, actor.Position - opponent.Position) > 0;
        bool exposed = (opponent.State is BrainState.Preparing or BrainState.Executing) &&
            opponent.Active is { Definition.Power: > 0 } attack && Battle.InRange(opponent, actor, attack.Definition) &&
            ElementEffectiveness.Against(attack.Definition.Element, actor.Element, actor.SecondaryElement) > 0 && battle.HasTargetLine(opponent, actor);
        int empty = 0, offensive = 0, emptyOffensive = 0;
        foreach (var slot in actor.Moves)
        {
            if (slot.PP <= 0) empty++;
            if (slot.Definition.Power <= 0) continue;
            offensive++;
            if (slot.PP <= 0) emptyOffensive++;
        }
        return new(actor.CombatantId, moving, !actor.Defeated && retreating, actor.State == BrainState.Idle && !moving, exposed,
            empty, offensive > 0 && emptyOffensive == offensive, actor.LastAiDecision);
    }

    private static (SpeciesDefinition, Dictionary<string, AnimationClip>) Snapshot(
        (SpeciesDefinition Species, Dictionary<string, AnimationClip> Animations) entry) =>
        (entry.Species, entry.Animations.ToDictionary(clip => clip.Key, clip => clip.Value with { Ticks = [.. clip.Value.Ticks] }));

    private static SimulationParticipant Export((SpeciesDefinition Species, Dictionary<string, AnimationClip> Animations) entry) =>
        new(entry.Species, entry.Animations.Values.OrderBy(clip => clip.Name, StringComparer.Ordinal)
            .Select(clip => clip with { Ticks = [.. clip.Ticks] }).ToArray());

    private sealed class Statistics(string id, string name)
    {
        private int battles, wins, losses, draws;
        private long remainingHP, damageDealt;
        public long DamageTaken { get; set; }
        public int Dodges { get; set; }
        public int NavigationRecoveries { get; set; }
        private readonly Dictionary<string, SimulatedMove> moves = [];

        public void Record(CombatEvent e, MoveDefinition definition)
        {
            if (e.Kind is not ("prepare" or "hit" or "miss")) return;
            var tally = GetMove(definition.Id, definition.Power > 0);
            int damage = e.HpLost ?? 0;
            damageDealt += damage;
            moves[definition.Id] = tally with
            {
                Uses = tally.Uses + (e.Kind == "prepare" ? 1 : 0),
                Hits = tally.Hits + (e.Kind == "hit" ? 1 : 0),
                Misses = tally.Misses + (e.Kind == "miss" ? 1 : 0),
                ImmuneContacts = tally.ImmuneContacts + (e.Kind == "hit" && e.Effectiveness == 0 ? 1 : 0),
                EffectsApplied = tally.EffectsApplied + (e.Kind == "hit" && e.Stat != null ? 1 : 0),
                Damage = tally.Damage + damage
            };
        }

        private SimulatedMove GetMove(string moveId, bool offensive) =>
            moves.TryGetValue(moveId, out var tally) ? tally : new(moveId, offensive, 0, 0, 0, 0);

        public void Finish(Statistics events, int hp, bool won, bool draw)
        {
            battles++;
            if (draw) draws++;
            else if (won) wins++;
            else losses++;
            remainingHP += hp;
            Merge(events);
        }

        public void Merge(Statistics other)
        {
            battles += other.battles;
            wins += other.wins;
            losses += other.losses;
            draws += other.draws;
            remainingHP += other.remainingHP;
            damageDealt += other.damageDealt;
            DamageTaken += other.DamageTaken;
            Dodges += other.Dodges;
            NavigationRecoveries += other.NavigationRecoveries;
            foreach (var entry in other.moves.Values)
            {
                var tally = GetMove(entry.MoveId, entry.Offensive);
                moves[entry.MoveId] = tally with
                {
                    Uses = tally.Uses + entry.Uses, Hits = tally.Hits + entry.Hits, Misses = tally.Misses + entry.Misses,
                    ImmuneContacts = tally.ImmuneContacts + entry.ImmuneContacts,
                    EffectsApplied = tally.EffectsApplied + entry.EffectsApplied,
                    Damage = tally.Damage + entry.Damage
                };
            }
        }

        public SimulationStats Export() => new(id, name, battles, wins, losses, draws,
            battles > 0 ? remainingHP / (double)battles : null, damageDealt, DamageTaken,
            moves.Values.OrderBy(m => m.MoveId, StringComparer.Ordinal).ToArray(), Dodges, NavigationRecoveries);
    }
}
