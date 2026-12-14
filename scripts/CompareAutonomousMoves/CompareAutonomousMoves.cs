#:project ../../src/LivingEmerald.Core/LivingEmerald.Core.csproj
#:property PublishAot=false
#:property RestoreLockedMode=true
using System.Text.Json;
using System.Text.Json.Serialization;
using LivingEmerald.Core;

if (args.Length is < 1 or > 2 || args.Length == 2 && args[1] is not ("--profiles" or "--balance"))
    throw new ArgumentException("Informe o caminho de um novo JSON e, opcionalmente, --profiles ou --balance. Execute na raiz do repositorio.");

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
if (args.Length == 2 && args[1] == "--balance")
{
    using var balanceOutput = new FileStream(args[0], FileMode.CreateNew);
    JsonSerializer.Serialize(balanceOutput, RunBalanceStudy(), json);
    return;
}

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
    const int initialSeed = 258, limitSeconds = 120;
    var groups = new List<BalanceBatch>();
    for (int first = 0; first < participants.Length; first++)
        for (int second = first; second < participants.Length; second++)
            Run("species", first, second, new(100, initialSeed, limitSeconds));

    var profiles = Enum.GetValues<BehaviorProfile>();
    for (int species = 0; species < participants.Length; species++)
        for (int first = 0; first < profiles.Length; first++)
            for (int second = first + 1; second < profiles.Length; second++)
                Run("profiles", species, species, new(40, initialSeed, limitSeconds, profiles[first], profiles[second]));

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

    void Run(string campaign, int first, int second, SimulationSettings settings)
    {
        var trace = new MatchTrace(participants[first].species, participants[second].species, moves);
        var result = new BattleSimulation(settings, arena, moves, participants[first], participants[second], accuracy).Run(observe: trace.Record);
        groups.Add(new(campaign, result, trace.Duels, trace.FirstDecisions, trace.SecondDecisions));
        Console.Error.WriteLine($"{campaign} {participants[first].species.Name} {participants[second].species.Name} " +
            $"{settings.FirstProfile}/{settings.SecondProfile} ({result.Battles.Length})");
    }
}

sealed record BalanceBatch(string Campaign, BattleSimulationResult Result, IReadOnlyList<DuelTrace> Duels,
    IReadOnlyList<MoveDecisions> FirstDecisions, IReadOnlyList<MoveDecisions> SecondDecisions);

sealed class MatchTrace(SpeciesDefinition first, SpeciesDefinition second, IReadOnlyDictionary<string, MoveDefinition> moves)
{
    public List<DuelTrace> Duels { get; } = [];
    public MoveDecisions[] FirstDecisions { get; } = first.MoveIds.Select(id => new MoveDecisions(id)).ToArray();
    public MoveDecisions[] SecondDecisions { get; } = second.MoveIds.Select(id => new MoveDecisions(id)).ToArray();
    private AiDecision? lastFirst, lastSecond;

    public void Record(SimulationSample sample)
    {
        if (sample.Tick == 1)
        {
            Duels.Add(new());
            lastFirst = lastSecond = null;
        }
        var duel = Duels[^1];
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
}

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
