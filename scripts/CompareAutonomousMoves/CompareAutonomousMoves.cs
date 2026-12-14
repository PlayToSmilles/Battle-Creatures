#:project ../../src/LivingEmerald.Core/LivingEmerald.Core.csproj
#:property PublishAot=false
#:property RestoreLockedMode=true
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
using LivingEmerald.Core;

if (args.Length is < 1 or > 2)
    throw new ArgumentException("Informe o caminho de um novo JSON e, opcionalmente, o modo. Execute na raiz do repositorio.");
string mode = args.Length == 2 ? args[1] : "";

var (moves, accuracy) = MoveData.LoadProfile(Path.Combine("assets", "moves.json"));
var catalog = SpeciesData.Load(Path.Combine("assets", "species.json"), moves);
var participants = catalog.Species.Select(species => (species,
    AnimationClip.Load(SpeciesData.ResolveAsset("assets", species.AnimationPath)))).ToArray();

// Arena padrao de 480 x 270. BattleSimulation alterna os lados para cada semente.
var arena = new SimulationArena(new(24, 82, 432, 118), [new(78, 100, 18, 13), new(382, 159, 20, 13)],
    480 * .34f, 270 * .53f, 480 * .66f, 270 * .46f);
var json = new JsonSerializerOptions
{
    WriteIndented = true,
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    Converters = { new JsonStringEnumConverter() }
};
if (mode == "--scratch-profile")
{
    moves["scratch"] = moves["scratch"] with { Range = 58 };
    using var profileOutput = new FileStream(args[0], FileMode.CreateNew);
    MoveData.WriteProfile(profileOutput, moves.Values, accuracy);
    return;
}
if (mode == "--fixtures")
{
    using var fixtureOutput = new FileStream(args[0], FileMode.CreateNew);
    JsonSerializer.Serialize(fixtureOutput, new
    {
        dash = DashFixtures(),
        contactOrder = new[] { ContactOrder(false), ContactOrder(true) }
    }, json);
    return;
}
if (mode is "--balance" or "--aggressive" or "--aggressive-other" or "--renewal" or "--scratch" or "--scratch-reference" or
    "--candidate" or "--combined" or "--holdout" or "--holdout-candidate" or "--holdout-combined" or
    "--mirror-canonical" or "--mirror-obstacles" or "--mirror-starts" or
    "--mirror-symmetric" or "--mirror-open")
{
    using var balanceOutput = new FileStream(args[0], FileMode.CreateNew);
    JsonSerializer.Serialize(balanceOutput, RunBalanceStudy(), json);
    return;
}
if (mode != "" && mode != "--profiles") throw new ArgumentException($"Modo desconhecido: {mode}");

var results = new List<BattleSimulationResult>();
if (args.Length == 1)
{
    var settings = new SimulationSettings(6, 258, 40);
    for (int first = 0; first < participants.Length; first++)
        for (int second = first; second < participants.Length; second++)
            results.Add(new BattleSimulation(settings, arena, moves, participants[first], participants[second], accuracy).Run());
}
else
{
    // Espelho com o rival padrao: mesmas capacidades, com ataque fisico, projetil e status.
    var mirror = participants.Single(entry => entry.species.Id == catalog.EnemyId);
    var profiles = Enum.GetValues<BehaviorProfile>();
    for (int first = 0; first < profiles.Length; first++)
        for (int second = first + 1; second < profiles.Length; second++)
        {
            var settings = new SimulationSettings(4, 258, 40, profiles[first], profiles[second]);
            results.Add(new BattleSimulation(settings, arena, moves, mirror, mirror, accuracy).Run());
        }
}

using var output = new FileStream(args[0], FileMode.CreateNew);
JsonSerializer.Serialize(output, results, json);

object RunBalanceStudy()
{
    const int limitSeconds = 120;
    bool holdout = mode is "--holdout" or "--holdout-candidate" or "--holdout-combined";
    int initialSeed = holdout ? 701 : 258;
    bool mirror = mode.StartsWith("--mirror-", StringComparison.Ordinal);
    bool scratch = mode is "--scratch" or "--scratch-reference";
    bool profileSubset = mode is "--aggressive" or "--aggressive-other" or "--renewal";
    var trial = mode switch
    {
        "--aggressive" or "--aggressive-other" or "--candidate" or "--holdout-candidate" => BalanceTrial.AggressiveEffects,
        "--renewal" => BalanceTrial.SaturatedRenewal,
        "--combined" or "--holdout-combined" => BalanceTrial.AggressiveEffects | BalanceTrial.SaturatedRenewal,
        _ => BalanceTrial.None
    };
    if (mode == "--scratch") moves["scratch"] = moves["scratch"] with { Range = 58 };
    if (mode is "--mirror-starts" or "--mirror-symmetric" or "--mirror-open")
        arena = arena with { LeftY = (arena.LeftY + arena.RightY) / 2, RightY = (arena.LeftY + arena.RightY) / 2 };
    if (mode == "--mirror-obstacles")
        arena = arena with { Obstacles = arena.Obstacles.Select(Reflect).ToArray() };
    if (mode == "--mirror-symmetric")
        arena = arena with { Obstacles = [arena.Obstacles[0], Reflect(arena.Obstacles[0])] };
    if (mode == "--mirror-open")
        arena = arena with { Obstacles = [] };

    var groups = new List<BalanceBatch>();
    if (!profileSubset)
        for (int first = 0; first < participants.Length; first++)
            for (int second = first; second < participants.Length; second++)
            {
                if (mirror && first != second || scratch &&
                    participants[first].species.Name != "Torchic" && participants[second].species.Name != "Torchic") continue;
                Run("species", first, second, new(holdout ? 10 : 100, initialSeed, limitSeconds));
            }

    if (!mirror && !scratch)
    {
        var profiles = Enum.GetValues<BehaviorProfile>();
        for (int species = 0; species < participants.Length; species++)
        {
            bool firstSample = participants[species].species.Name is "Squirtle" or "Treecko";
            if (mode == "--aggressive" && !firstSample || (mode is "--aggressive-other" or "--renewal") && firstSample) continue;
            for (int first = 0; first < profiles.Length; first++)
                for (int second = first + 1; second < profiles.Length; second++)
                {
                    if (mode == "--renewal" && profiles[second] != BehaviorProfile.Strategic) continue;
                    Run("profiles", species, species, new(holdout ? 10 : 40, initialSeed, limitSeconds,
                        profiles[first], profiles[second], trial));
                }
        }
    }

    var fighters = participants.Select(entry => new Fighter(entry.species.Id, entry.species,
        default, System.Numerics.Vector2.UnitX, moves, entry.Item2)).ToArray();
    var potential = from actor in fighters
        from slot in actor.Moves
        from target in fighters
        let move = slot.Definition
        select new
        {
            attacker = actor.SpeciesId, defender = target.SpeciesId, moveId = move.Id,
            effectiveness = move.Power == 0 ? (float?)null : ElementEffectiveness.Against(move.Element, target.Element, target.SecondaryElement),
            damage = Damage.Calculate(actor, target, move),
            executionSeconds = move.ExecutionDuration(actor.Animations[move.Animation]),
            commitmentSeconds = move.Windup + move.ExecutionDuration(actor.Animations[move.Animation]) + move.Recovery
        };
    return new { studyVersion = 1, groups, potential };

    Box Reflect(Box box) => box with { X = arena.Bounds.X * 2 + arena.Bounds.Width - box.X - box.Width };

    void Run(string campaign, int first, int second, SimulationSettings settings)
    {
        var trace = new MatchTrace(participants[first].species, participants[second].species, moves, scratch);
        var result = new BattleSimulation(settings, arena, moves, participants[first], participants[second], accuracy).Run(observe: trace.Record);
        groups.Add(new(campaign, result, trace.Duels, trace.FirstDecisions, trace.SecondDecisions));
        Console.Error.WriteLine($"{campaign} {participants[first].species.Name} {participants[second].species.Name} " +
            $"{settings.FirstProfile}/{settings.SecondProfile} ({result.Battles.Length})");
    }
}

IEnumerable<object> DashFixtures()
{
    var attacker = participants.Single(entry => entry.species.Name == "Torchic");
    var defender = participants.Single(entry => entry.species.Name == "Squirtle");
    var origin = new Vector2(180, 140);
    var directions = new[] { Vector2.UnitX, Vector2.UnitY, Vector2.Normalize(Vector2.One) };
    foreach (string moveId in new[] { "scratch", "peck" })
    foreach (float range in moveId == "scratch" ? new[] { moves[moveId].Range, 58f } : new[] { moves[moveId].Range })
    foreach (float distance in new[] { range, range + 1, 56f, 58f }.Distinct())
    foreach (var direction in directions)
    {
        var configured = new Dictionary<string, MoveDefinition>(moves) { [moveId] = moves[moveId] with { Range = range } };
        var move = configured[moveId];
        var clip = attacker.Item2[move.Animation];
        var battle = new Battle(new(new(0, 0, 480, 270), []), configured, attacker, defender,
            origin, origin + direction * distance, accuracy: accuracy);
        var slot = Array.IndexOf(attacker.species.MoveIds.ToArray(), moveId);
        var measuredDistance = Vector2.Distance(battle.Player.Position, battle.Enemy.Position);
        bool inRange = Battle.InRange(battle.Player, battle.Enemy, move);
        battle.SetManualAim(direction);
        if (!battle.Order(slot)) throw new InvalidOperationException("Falha na ordem do teste de investida.");
        float? contactAt = null, contactDistance = null, traveledOnContact = null;
        float travel = 0;
        // The opposing AI's first decision is at .8 s. End this probe before it moves.
        for (int tick = 0; tick < 47; tick++)
        {
            battle.Events.Clear();
            battle.Update(Battle.FixedStepSeconds);
            travel = Math.Max(travel, Vector2.Distance(origin, battle.Player.Position));
            if (!battle.Events.Any(e => e.Kind == "hit" && e.MoveId == moveId && e.SourceCombatantId == "player")) continue;
            contactAt = battle.Time;
            contactDistance = Vector2.Distance(battle.Player.Position, battle.Enemy.Position);
            traveledOnContact = travel;
        }
        yield return new { moveId, range, distance, measuredDistance, angle = Math.Atan2(direction.Y, direction.X) * 180 / Math.PI,
            inRange, contactAt, contactDistance, traveledOnContact, travel, clip.HitTime, clip.Ticks, clip.RushFrame, clip.ReturnFrame };
    }
}

object ContactOrder(bool reverse)
{
    var participant = participants[0];
    var battle = new Battle(new(new(0, 0, 480, 270), []), moves, participant, participant, new(180, 140), new(240, 140));
    battle.Player.TakeDamage(battle.Player.MaxHP - 1);
    battle.Enemy.TakeDamage(battle.Enemy.MaxHP - 1);
    var shot = moves["water-gun"];
    // Equal-distance lethal contacts in the same tick, with no movement or RNG beforehand.
    var leftShot = new Projectile(battle.Player, shot, battle.Enemy.Position - Vector2.UnitX * 12, Vector2.UnitX);
    var rightShot = new Projectile(battle.Enemy, shot, battle.Player.Position + Vector2.UnitX * 12, -Vector2.UnitX);
    battle.Projectiles.AddRange(reverse ? [rightShot, leftShot] : [leftShot, rightShot]);
    battle.Update(Battle.FixedStepSeconds);
    return new { reverse, leftHp = battle.Player.HP, rightHp = battle.Enemy.HP,
        impacts = battle.Events.Count(e => e.Kind == "hit") };
}

sealed record BalanceBatch(string Campaign, BattleSimulationResult Result, IReadOnlyList<DuelTrace> Duels,
    IReadOnlyList<MoveDecisions> FirstDecisions, IReadOnlyList<MoveDecisions> SecondDecisions);

sealed class MatchTrace(SpeciesDefinition first, SpeciesDefinition second, IReadOnlyDictionary<string, MoveDefinition> moves,
    bool traceDashes)
{
    public List<DuelTrace> Duels { get; } = [];
    public MoveDecisions[] FirstDecisions { get; } = first.MoveIds.Select(id => new MoveDecisions(id)).ToArray();
    public MoveDecisions[] SecondDecisions { get; } = second.MoveIds.Select(id => new MoveDecisions(id)).ToArray();
    private AiDecision? lastFirst, lastSecond;

    public void Record(SimulationSample sample)
    {
        if (sample.Tick == 1)
        {
            Duels.Add(new()
            {
                Dash = traceDashes ? new(first.MoveIds, second.MoveIds) : null
            });
            lastFirst = lastSecond = null;
        }
        var duel = Duels[^1];
        duel.Dash?.Record(sample);
        duel.First.Sample(sample.First, sample.Advanced);
        duel.Second.Sample(sample.Second, sample.Advanced);
        RecordDecision(sample.First.Decision, FirstDecisions, ref lastFirst);
        RecordDecision(sample.Second.Decision, SecondDecisions, ref lastSecond);
        foreach (var e in sample.Events)
        {
            var fromFirst = e.SourceCombatantId == sample.First.CombatantId;
            var source = fromFirst ? duel.First : duel.Second;
            var target = fromFirst ? duel.Second : duel.First;
            if (e.Kind == "prepare" && moves[e.MoveId].Power > 0) source.OffensiveStarts.Add(sample.Tick);
            if (e.Kind == "stat" && e.Stat is { Attribute: AttributeKind.Defense, Kind: StatChangeKind.Expired })
                target.DefenseOpening = false;
            if (e.Kind == "stat" && e.Stat is { Attribute: AttributeKind.Attack, Kind: StatChangeKind.Expired })
                target.AttackReduction = false;
            if (e.Kind != "hit") continue;
            if (e.HpLost > 0 && moves[e.MoveId].DamageCategory == DamageCategory.Physical)
            {
                if (source.DefenseOpening)
                {
                    source.DefenseOpening = false;
                    source.DefenseOpeningsUsed++;
                }
                if (target.AttackReduction)
                {
                    target.AttackReduction = false;
                    target.AttackReductionsTested++;
                }
            }
            if (e.Stat is { Attribute: AttributeKind.Defense } change)
            {
                source.DefenseOpening = change.Stage < 0;
                if (source.DefenseOpening) source.DefenseOpenings++;
            }
            if (e.Stat is { Attribute: AttributeKind.Attack } attack)
            {
                source.AttackReduction = attack.Stage < 0;
                if (source.AttackReduction) source.AttackReductions++;
            }
            foreach (var move in fromFirst ? FirstDecisions : SecondDecisions)
            {
                if (move.MoveId != e.MoveId) continue;
                if (e.Effectiveness > 1) move.EffectiveHits++;
                if (e.Effectiveness is > 0 and < 1) move.ResistedHits++;
                if (e.Stat?.Kind == StatChangeKind.Renewed) move.RenewedEffects++;
                break;
            }
        }
    }

    private static void RecordDecision(AiDecision? decision, MoveDecisions[] bySlot, ref AiDecision? last)
    {
        if (decision == null || ReferenceEquals(decision, last)) return;
        last = decision;
        for (int i = 0; i < bySlot.Length; i++)
        {
            var count = bySlot[i];
            var move = decision.Moves[i];
            count.Reasons[move.Reason] = count.Reasons.GetValueOrDefault(move.Reason) + 1;
            if (decision.SelectedSlot == i) count.Selections++;
            if (move.ExpectedEffect > 0) count.BeneficialEffects++;
        }
    }
}

sealed class MoveDecisions(string moveId)
{
    public string MoveId { get; } = moveId;
    public Dictionary<AiMoveReason, int> Reasons { get; } = [];
    public int Selections { get; set; }
    public int BeneficialEffects { get; set; }
    public int EffectiveHits { get; set; }
    public int ResistedHits { get; set; }
    public int RenewedEffects { get; set; }
}

sealed class DuelTrace
{
    public CombatantTrace First { get; } = new();
    public CombatantTrace Second { get; } = new();
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DashTrace? Dash { get; init; }
}

sealed class DashTrace(IReadOnlyList<string> firstMoves, IReadOnlyList<string> secondMoves)
{
    public DashCombatantTrace First { get; } = new(firstMoves);
    public DashCombatantTrace Second { get; } = new(secondMoves);

    public void Record(SimulationSample sample)
    {
        First.Record(sample.First, sample.Tick);
        Second.Record(sample.Second, sample.Tick);
        foreach (var e in sample.Events)
        {
            if (e.SourceCombatantId == sample.First.CombatantId) First.Record(e, sample.Tick);
            if (e.SourceCombatantId == sample.Second.CombatantId) Second.Record(e, sample.Tick);
        }
    }
}

sealed class DashCombatantTrace(IReadOnlyList<string> moves)
{
    private AiDecision? decision;
    private string? selectedDash;
    private int selectionTick, dodgeTick;
    public int Launches { get; private set; }
    public List<DashStart> Starts { get; } = [];

    public void Record(SimulationCombatantSample sample, int tick)
    {
        if (ReferenceEquals(decision, sample.Decision)) return;
        decision = sample.Decision;
        string? next = decision?.SelectedSlot is int i && moves[i] is "scratch" or "peck" ? moves[i] : null;
        if (next == selectedDash) return;
        selectedDash = next;
        selectionTick = tick;
    }

    public void Record(CombatEvent e, int tick)
    {
        if (e.Kind == "dodge") dodgeTick = tick;
        if (e.Kind == "launch") Launches++;
        if (e.Kind == "prepare" && e.MoveId is "scratch" or "peck")
        {
            Starts.Add(new(e.MoveId, tick, selectedDash == e.MoveId ? tick - selectionTick : null,
                dodgeTick > 0 ? tick - dodgeTick : null));
            selectedDash = null;
        }
    }
}

sealed record DashStart(string MoveId, int Tick, int? TicksAfterSelection, int? TicksAfterDodge);

sealed class CombatantTrace
{
    public List<int> OffensiveStarts { get; } = [];
    public int AdvancedTicks { get; private set; }
    public int MovingTicks { get; private set; }
    public int RetreatingTicks { get; private set; }
    public int IdleTicks { get; private set; }
    public int ExposedTicks { get; private set; }
    public int FinalEmptySlots { get; private set; }
    public bool OffensivePpExhausted { get; private set; }
    public int DefenseOpenings { get; set; }
    public int DefenseOpeningsUsed { get; set; }
    public int AttackReductions { get; set; }
    public int AttackReductionsTested { get; set; }
    internal bool DefenseOpening { get; set; }
    internal bool AttackReduction { get; set; }

    public void Sample(SimulationCombatantSample sample, bool advanced)
    {
        FinalEmptySlots = sample.EmptySlots;
        OffensivePpExhausted |= sample.OffensivePpExhausted;
        if (!advanced) return;
        AdvancedTicks++;
        if (sample.Moving) MovingTicks++;
        if (sample.Retreating) RetreatingTicks++;
        if (sample.Idle) IdleTicks++;
        if (sample.Exposed) ExposedTicks++;
    }
}
