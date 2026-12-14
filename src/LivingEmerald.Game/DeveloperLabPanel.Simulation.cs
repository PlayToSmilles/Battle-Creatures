using System.Globalization;
using LivingEmerald.Core;

namespace LivingEmerald.Game;

internal sealed partial class DeveloperLabPanel
{
    private static readonly Control[] simulationFocusStops =
        [Control.SectionNext, Control.Value, Control.SimulationRun, Control.SimulationExport, Control.Close,
            Control.SimulationTab, Control.DebugTab, Control.MovesTab, Control.SpeciesTab];

    private static readonly string[] simulationFields =
        ["PRIMEIRO COMBATENTE", "SEGUNDO COMBATENTE", "QUANTIDADE DE BATALHAS", "SEMENTE INICIAL", "LIMITE EM SEGUNDOS",
            "PERFIL DO PRIMEIRO", "PERFIL DO SEGUNDO"];
    private const int FirstProfileField = 5;
    private const int SecondProfileField = FirstProfileField + 1;

    private readonly string[] simulationNumbers = ["100", "258", "60"];
    private string simulationFirst = "", simulationSecond = "";
    private (BehaviorProfile First, BehaviorProfile Second) simulationProfiles;
    private bool simulationTab;
    private int simulationField, completed, requested;
    private Task<BattleSimulationResult>? simulationTask;
    private CancellationTokenSource? simulationCancellation;
    private BattleSimulationResult? simulationResult;

    private bool SimulationRunning => simulationTask != null;
    private bool SimulationSpeciesChoice => simulationField < 2;
    private bool SimulationProfileChoice => simulationField >= FirstProfileField;
    private bool SimulationSelectsValue => SimulationSpeciesChoice || SimulationProfileChoice;

    private SpeciesDefinition SimulationSpecies(string id) => activeSpecies!.Species.First(s => s.Id == id);

    private string SimulationValue
    {
        get => simulationField switch
        {
            0 => SimulationSpecies(simulationFirst).Name,
            1 => SimulationSpecies(simulationSecond).Name,
            FirstProfileField => BattleDebugView.ProfileLabel(simulationProfiles.First),
            SecondProfileField => BattleDebugView.ProfileLabel(simulationProfiles.Second),
            _ => simulationNumbers[simulationField - 2]
        };
        set
        {
            if (!SimulationSelectsValue) simulationNumbers[simulationField - 2] = value;
        }
    }

    private void NavigateSimulation(int step)
    {
        if (SimulationRunning) return;
        if (focus == Control.SectionNext)
        {
            simulationField = Wrap(simulationField + step, simulationFields.Length);
            return;
        }
        if (focus != Control.Value || !SimulationSelectsValue) return;
        if (SimulationProfileChoice)
        {
            var choice = simulationField == FirstProfileField ? simulationProfiles.First : simulationProfiles.Second;
            var next = Enum.Parse<BehaviorProfile>(behaviorChoices[Wrap(Array.IndexOf(behaviorChoices, choice.ToString()) + step,
                behaviorChoices.Length)]);
            if (simulationField == FirstProfileField) simulationProfiles.First = next;
            else simulationProfiles.Second = next;
            return;
        }
        var roster = activeSpecies!.Species;
        string id = simulationField == 0 ? simulationFirst : simulationSecond;
        int index = roster.IndexOf(SimulationSpecies(id));
        id = roster[Wrap(index + step, roster.Length)].Id;
        if (simulationField == 0) simulationFirst = id;
        else simulationSecond = id;
    }

    internal void StartSimulation(Func<SimulationSettings, IReadOnlyDictionary<string, MoveDefinition>,
        SpeciesDefinition, SpeciesDefinition, ProjectileAccuracySettings, BattleSimulation> build)
    {
        if (SimulationRunning) return;
        try
        {
            if (!int.TryParse(simulationNumbers[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int count) ||
                !int.TryParse(simulationNumbers[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int seed) ||
                !int.TryParse(simulationNumbers[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int limit))
                throw new InvalidDataException("Use numeros inteiros de ate 32 bits.");
            var setup = new SimulationSettings(count, seed, limit, simulationProfiles.First, simulationProfiles.Second);
            var runner = build(setup, active, SimulationSpecies(simulationFirst), SimulationSpecies(simulationSecond), activeAccuracy);
            var cancellation = new CancellationTokenSource();
            simulationResult = null;
            simulationCancellation = cancellation;
            Volatile.Write(ref completed, 0);
            requested = count;
            simulationTask = Task.Run(() => runner.Run(cancellation.Token, n => Volatile.Write(ref completed, n)));
            SetStatus("");
        }
        catch (InvalidDataException error) { SetStatus(error.Message, error: true); }
    }

    internal void PollSimulation()
    {
        if (simulationTask is not { IsCompleted: true } work) return;
        try
        {
            simulationResult = work.GetAwaiter().GetResult();
            SetStatus(simulationResult.Cancelled ? "SIMULACAO CANCELADA." : "SIMULACAO CONCLUIDA.");
        }
        catch (Exception error) when (error is InvalidDataException or ArgumentException or InvalidOperationException or KeyNotFoundException)
        {
            SetStatus("FALHA DURANTE A SIMULACAO.", error: true);
        }
        finally
        {
            simulationCancellation!.Dispose();
            simulationCancellation = null;
            simulationTask = null;
        }
    }

    private void CancelSimulation()
    {
        simulationCancellation!.Cancel();
        SetStatus("CANCELANDO...");
    }

    private void ExportSimulation()
    {
        if (simulationResult is not { } result) { SetStatus("EXECUTE UMA SIMULACAO PRIMEIRO."); return; }
        try
        {
            profiles.ExportSimulation(result);
            SetStatus("JSON SALVO EM EXPORTS/.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            SetStatus("FALHA AO EXPORTAR O JSON.", error: true);
        }
    }

    private string SimulationSummary => SimulationRunning
        ? $"CONCLUIDAS {Volatile.Read(ref completed)}/{requested}"
        : simulationResult is { } result
            ? $"VITORIAS 1/{result.Combatants[0].Wins}  2/{result.Combatants[1].Wins}  EMP {result.Draws}"
            : "USA OS CATALOGOS ATIVOS.";

    private string SimulationDetails => simulationResult is { } result
        ? FormattableString.Invariant($"LUTAS {result.Battles.Length}/{result.Settings.Battles}  TEMPO MEDIO {result.AverageSeconds:0.0}S")
        : "";
}
