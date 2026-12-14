using System.Text.Json;
using LivingEmerald.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Pointer = System.Numerics.Vector2;

namespace LivingEmerald.Game;

internal sealed partial class DeveloperLabPanel
{
    internal enum InputResult { Pass, Consumed, Apply, RunSimulation }
    private enum Control
    {
        None, Gear, Previous, Next, SectionPrevious, SectionNext, FieldPrevious, FieldNext,
        Value, Apply, RestoreMove, Restore, Save, Load, Export, Close,
        MovesTab, SpeciesTab, ValuePrevious, ValueNext, DebugTab, DebugSlotPrevious, DebugSlotNext, DebugClear, SimulationTab, SimulationRun, SimulationExport, DebugFirst
    }

    private static readonly Control[] focusOrder =
        [Control.Next, Control.SectionNext, Control.FieldNext, Control.Value, Control.Apply,
            Control.RestoreMove, Control.Restore, Control.Save, Control.Load, Control.Export, Control.Close];
    private static readonly Control[] buttons =
        [Control.Apply, Control.RestoreMove, Control.Restore, Control.Save, Control.Load, Control.Export, Control.Close];
    private readonly Control[] focusStops, debugFocusStops;
    private readonly MoveDefinition[] original;
    private Dictionary<(string Id, Field Field), string> draft = [];
    private Dictionary<string, MoveDefinition> active;
    private readonly DeveloperLabFiles profiles;
    private readonly HashSet<Keys> blockedKeys = [];
    private int selectedIndex;
    private Control focus = Control.Next, armed, hovered;
    private bool mouseDown, replaceOnType, statusIsError;
    private string editStart = "", status = "";

    public DeveloperLabPanel(Dictionary<string, MoveDefinition> moves, DeveloperLabFiles? profiles = null,
        SpeciesCatalog? species = null, ProjectileAccuracySettings? accuracy = null)
    {
        original = moves.Values.ToArray();
        if (original.Length == 0) throw new InvalidDataException("O editor precisa de pelo menos um golpe.");
        active = moves;
        originalAccuracy = activeAccuracy = accuracy ?? ProjectileAccuracySettings.Default;
        ReadAccuracyDraft(activeAccuracy);
        this.profiles = profiles ?? new();
        originalSpecies = activeSpecies = species;
        focusStops = species == null ? [.. focusOrder, Control.MovesTab, Control.DebugTab]
            : [.. focusOrder, Control.MovesTab, Control.SpeciesTab, Control.DebugTab, Control.SimulationTab];
        debugFocusStops = DebugFocusStops(species != null);
        if (species != null)
        {
            draftPlayer = species.PlayerId; draftEnemy = species.EnemyId;
            simulationFirst = species.PlayerId;
            simulationSecond = species.EnemyId;
        }
        SelectMove(0);
    }

    public bool IsOpen { get; private set; }
    private MoveDefinition Selected => original[selectedIndex];
    private string ValueText
    {
        get => simulationTab ? SimulationValue : speciesTab ? SpeciesValue :
            AccuracySection ? accuracyDraft[fieldIndex] : GetText(Selected, SelectedField);
        set
        {
            if (simulationTab) SimulationValue = value;
            else if (speciesTab) SpeciesValue = value;
            else if (AccuracySection) accuracyDraft[fieldIndex] = value;
            else draft[(Selected.Id, SelectedField)] = value;
        }
    }

    private string GetText(MoveDefinition move, Field field) =>
        draft.TryGetValue((move.Id, field), out var value) ? value : field.Read(move);

    public InputResult RouteInput(Rectangle visible, Pointer pointer, ButtonState button, KeyboardState keyboard,
        IReadOnlySet<Keys> presses, Queue<char> text, bool windowActive)
    {
        bool down = button == ButtonState.Pressed;
        Control click = Control.None;
        hovered = windowActive ? Locate(visible, pointer) : Control.None;
        if (!windowActive) armed = Control.None;
        else if (down && !mouseDown) armed = hovered;
        else if (!down && mouseDown)
        {
            if (armed == hovered) click = armed;
            armed = Control.None;
        }
        mouseDown = down;

        bool toggle = windowActive && (click == Control.Gear || presses.Contains(Keys.F1) && !Blocks(Keys.F1));
        if (!IsOpen && !toggle && windowActive) return InputResult.Pass;

        ReleaseKeys(keyboard);
        blockedKeys.UnionWith(keyboard.GetPressedKeys());
        if (toggle)
        {
            if (!SimulationRunning) IsOpen = !IsOpen;
            Focus(TabStart);
            armed = Control.None;
            return InputResult.Consumed;
        }
        if (!windowActive) return InputResult.Consumed;

        if (presses.Contains(Keys.Escape))
        {
            if (SimulationRunning)
            {
                CancelSimulation();
            }
            else if (focus == Control.Value)
            {
                ValueText = editStart;
                SetStatus("");
                Focus(simulationTab ? Control.SectionNext : Control.FieldNext);
            }
            else IsOpen = false;
            armed = Control.None;
            return InputResult.Consumed;
        }
        if (Panel(visible).IsEmpty) return InputResult.Consumed;

        bool wasEditing = focus == Control.Value;
        if (wasEditing) ReadEdit(presses, text);
        if (click != Control.None)
        {
            if (click == Control.DebugSlotPrevious)
            {
                Focus(Control.DebugSlotNext);
                Navigate(-1);
                return InputResult.Consumed;
            }
            switch (click)
            {
                case Control.Previous:
                case Control.SectionPrevious:
                case Control.FieldPrevious:
                case Control.ValuePrevious:
                case Control.ValueNext:
                    Focus(click switch
                    {
                        Control.Previous => Control.Next,
                        Control.SectionPrevious => Control.SectionNext,
                        Control.FieldPrevious => Control.FieldNext,
                        _ => Control.Value
                    });
                    Navigate(click == Control.ValueNext ? 1 : -1);
                    return InputResult.Consumed;
                default:
                    Focus(click);
                    if (click != Control.Value) return Activate();
                    if (!wasEditing) ReadEdit(presses, text);
                    break;
            }
        }
        if (presses.Contains(Keys.Tab))
        {
            int step = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift) ? -1 : 1;
            var stops = simulationTab ? simulationFocusStops : debugTab ? debugFocusStops : focusStops;
            Focus(stops[Wrap(Array.IndexOf(stops, focus) + step, stops.Length)]);
            return InputResult.Consumed;
        }
        if (presses.Contains(Keys.Enter)) return Activate();

        if (presses.Contains(Keys.Left)) Navigate(-1);
        if (presses.Contains(Keys.Right)) Navigate(1);
        return InputResult.Consumed;
    }

    public void ReleaseKeys(KeyboardState keyboard) => blockedKeys.RemoveWhere(key => keyboard.IsKeyUp(key));

    public bool Blocks(Keys key) => blockedKeys.Contains(key);
    public bool Blocks(char character) => character switch
    {
        '\t' => Blocks(Keys.Tab),
        (char)27 => Blocks(Keys.Escape),
        >= '0' and <= '9' => Blocks((Keys)((int)Keys.D0 + character - '0')) ||
                            Blocks((Keys)((int)Keys.NumPad0 + character - '0')),
        >= 'a' and <= 'z' => Blocks((Keys)((int)Keys.A + character - 'a')),
        _ => false
    };

    public Battle? Apply(Func<Dictionary<string, MoveDefinition>, SpeciesCatalog?, ProjectileAccuracySettings,
        (BehaviorProfile Player, BehaviorProfile Enemy), Battle> createBattle)
    {
        try
        {
            var candidate = BuildCandidate();
            var normalized = ReadDraft(candidate);
            var species = BuildSpeciesCandidate(candidate);
            var accuracy = BuildAccuracy();
            var battle = createBattle(candidate, species, accuracy, draftProfiles);
            activeAccuracy = accuracy;
            ReadAccuracyDraft(accuracy);
            active = candidate;
            draft = normalized;
            activeSpecies = species;
            activeProfiles = draftProfiles;
            if (species != null) ReadSpeciesDraft(species);
            IsOpen = false;
            SetStatus("");
            Focus(Control.Next);
            return battle;
        }
        catch (InvalidDataException error)
        {
            SetStatus(error.Message, error: true);
        }
        catch (FormatException error)
        {
            SetStatus(error.Message, error: true);
        }
        catch (Exception error) when (error is ArgumentException or KeyNotFoundException)
        {
            SetStatus("Falha ao reiniciar a batalha.", error: true);
        }
        return null;
    }

    private Dictionary<string, MoveDefinition> BuildCandidate()
    {
        var candidate = new List<MoveDefinition>(original.Length);
        for (int i = 0; i < original.Length; i++)
        {
            var move = original[i];
            foreach (var field in EditableFields(original[i]))
            {
                if (!draft.TryGetValue((move.Id, field), out var value) || value == field.Read(original[i])) continue;
                try
                {
                    var changed = field.Edit(move, value);
                    if (field.Read(changed) != field.Read(move)) move = changed;
                }
                catch (FormatException error)
                {
                    SelectField(i, field);
                    Focus(Control.FieldNext);
                    Focus(Control.Value);
                    throw new InvalidDataException($"{field.Label}: {error.Message}", error);
                }
            }
            candidate.Add(move);
        }
        return MoveData.ValidateCatalog(candidate);
    }

    private Dictionary<(string Id, Field Field), string> ReadDraft(IReadOnlyDictionary<string, MoveDefinition> catalog)
    {
        if (catalog.Count != original.Length) throw new InvalidDataException("Perfil de outro catalogo: preserve o arquivo e exporte os golpes atuais.");
        var edits = new Dictionary<(string Id, Field Field), string>();
        foreach (var move in original)
        {
            if (!catalog.TryGetValue(move.Id, out var loaded)) throw new InvalidDataException($"Golpe ausente: {move.Id}.");
            var reconstructed = move;
            foreach (var field in EditableFields(move))
            {
                string value = field.Read(loaded);
                if (value == field.Read(move)) continue;
                reconstructed = field.Edit(reconstructed, value);
                edits.Add((move.Id, field), value);
            }
            if (reconstructed != loaded)
                throw new InvalidDataException($"{move.Name}: o perfil altera dados fixos do golpe.");
        }
        return edits;
    }

    private void UseProfile(Control action)
    {
        try
        {
            if (speciesTab)
            {
                switch (action)
                {
                    case Control.Load:
                        ReadSpeciesDraft(profiles.LoadSpecies(active));
                        SetStatus("Perfil de especies no rascunho.");
                        break;
                    case Control.Save:
                        profiles.SaveSpecies(BuildSpeciesCandidate(active)!, active);
                        SetStatus("Perfil de especies salvo.");
                        break;
                    case Control.Export:
                        string path = profiles.ExportSpecies(BuildSpeciesCandidate(active)!, active);
                        SetStatus("Exportado em exports/ " + Path.GetFileName(path));
                        break;
                }
                return;
            }
            switch (action)
            {
                case Control.Load:
                    var profile = profiles.LoadMoveProfile();
                    draft = ReadDraft(profile.Moves);
                    ReadAccuracyDraft(profile.Accuracy);
                    SetStatus("Perfil no rascunho. Aplique para testar.");
                    break;
                case Control.Save:
                    profiles.Save(BuildCandidate().Values, BuildAccuracy());
                    SetStatus("Rascunho salvo no perfil local.");
                    break;
                case Control.Export:
                    string path = profiles.Export(BuildCandidate().Values, BuildAccuracy());
                    SetStatus("Exportado em exports/ " + Path.GetFileName(path));
                    break;
            }
        }
        catch (FileNotFoundException) { SetStatus("Nenhum perfil local salvo.", error: true); }
        catch (DirectoryNotFoundException) { SetStatus("Nenhum perfil local salvo.", error: true); }
        catch (JsonException) { SetStatus("O perfil salvo contem JSON invalido.", error: true); }
        catch (Exception error) when (error is InvalidDataException or IOException or UnauthorizedAccessException or FormatException)
        {
            SetStatus(error is InvalidDataException ? error.Message : "Falha ao acessar o arquivo do perfil.", error: true);
        }
    }

    private Control TabStart => simulationTab ? Control.SectionNext : debugTab ? Control.DebugFirst : Control.Next;

    private InputResult Activate()
    {
        if (SimulationRunning && focus != Control.SimulationRun) return InputResult.Consumed;
        if (debugTab && DebugOptionIndex(focus) is int option)
        {
            Layers ^= BattleDebugView.Options[option].Layer;
            return InputResult.Consumed;
        }
        switch (focus)
        {
            case Control.Next:
            case Control.SectionNext:
            case Control.FieldNext:
                Navigate(1);
                break;
            case Control.Value:
                Focus(simulationTab ? Control.SimulationRun : Control.Apply);
                break;
            case Control.Apply:
                return InputResult.Apply;
            case Control.RestoreMove:
                if (speciesTab) { RestoreSpecies(all: false); break; }
                if (AccuracySection) { ReadAccuracyDraft(originalAccuracy); SetStatus("Precisao restaurada no rascunho."); break; }
                foreach (var field in EditableFields(Selected)) draft.Remove((Selected.Id, field));
                SetStatus("Golpe restaurado no rascunho.");
                break;
            case Control.Restore:
                if (speciesTab) { RestoreSpecies(all: true); break; }
                draft.Clear();
                ReadAccuracyDraft(originalAccuracy);
                SetStatus("Padroes restaurados no rascunho.");
                break;
            case Control.Save:
            case Control.Load:
            case Control.Export:
                UseProfile(focus);
                break;
            case Control.Close:
                IsOpen = false;
                armed = Control.None;
                break;
            case Control.SimulationRun:
                if (!SimulationRunning) return InputResult.RunSimulation;
                CancelSimulation();
                break;
            case Control.SimulationExport:
                ExportSimulation();
                break;
            case Control.DebugClear:
                Layers = DebugLayer.None;
                break;
            case Control.DebugSlotNext:
                Navigate(1);
                break;
            case Control.MovesTab:
            case Control.SpeciesTab:
            case Control.DebugTab:
            case Control.SimulationTab:
                simulationTab = focus == Control.SimulationTab;
                speciesTab = focus == Control.SpeciesTab;
                debugTab = focus == Control.DebugTab;
                SetStatus("");
                Focus(TabStart);
                break;
        }
        return InputResult.Consumed;
    }

    private void Navigate(int step)
    {
        if (simulationTab) { NavigateSimulation(step); return; }
        if (debugTab)
        {
            if (focus == Control.DebugSlotNext) DebugSlot = Wrap(DebugSlot + step, 4);
            return;
        }
        if (speciesTab) { NavigateSpecies(step); return; }
        switch (focus)
        {
            case Control.Value when !AccuracySection && SelectedField.Choices is {} choices:
                ValueText = choices[Wrap(Array.IndexOf(choices, ValueText) + step, choices.Length)];
                SetStatus("");
                break;
            case Control.Next: SelectMove(Wrap(selectedIndex + step, original.Length)); break;
            case Control.SectionNext: SelectSection(Wrap(sectionIndex + step, sections.Length + 1)); break;
            case Control.FieldNext: fieldIndex = Wrap(fieldIndex + step, AccuracySection ? accuracyFields.Length : fields.Length); break;
        }
    }

    private static int Wrap(int index, int count) => (index + count) % count;

    private void SetStatus(string message, bool error = false)
    {
        status = message;
        statusIsError = error;
    }

    private void Focus(Control control)
    {
        if (focus == control) return;
        focus = control;
        if (control != Control.Value) return;
        editStart = ValueText;
        replaceOnType = true;
    }

    private void EditBackspace()
    {
        ValueText = replaceOnType || ValueText.Length == 0 ? "" : ValueText[..^1];
        replaceOnType = false;
        SetStatus("");
    }

    private void ReadEdit(IReadOnlySet<Keys> presses, Queue<char> text)
    {
        if (simulationTab ? SimulationRunning || SimulationSelectsValue : ValueChoice) return;
        if (presses.Contains(Keys.Back) && !text.Contains('\b')) EditBackspace();
        foreach (var character in text)
        {
            if (character == '\b') EditBackspace();
            else if (character is >= ' ' and <= '~')
            {
                if (replaceOnType) ValueText = "";
                replaceOnType = false;
                if (ValueText.Length < 22) ValueText += character;
                SetStatus("");
            }
        }
    }

    private static Rectangle Gear(Rectangle visible) => new(visible.Right - 23, visible.Top + 4, 19, 17);
    private static Rectangle Panel(Rectangle visible) => visible.Width < 214 || visible.Height < 200
        ? Rectangle.Empty : new(visible.Right - Math.Min(268, visible.Width - 4), visible.Top + 24, Math.Min(264, visible.Width - 8), 176);

    private static Rectangle Bounds(Rectangle panel, Control control)
    {
        if (DebugOptionIndex(control) is int option)
            return new(panel.X + 9, panel.Y + 14 + option * 10, panel.Width - 18, 10);
        int half = (panel.Width - 22) / 2;
        if (panel.Width < 240)
        {
            var compressed = control switch
            {
                Control.SimulationTab => new Rectangle(panel.Right - 168, panel.Y + 1, 26, 12),
                Control.DebugTab => new Rectangle(panel.Right - 141, panel.Y + 1, 35, 12),
                Control.MovesTab => new Rectangle(panel.Right - 105, panel.Y + 1, 41, 12),
                Control.SpeciesTab => new Rectangle(panel.Right - 63, panel.Y + 1, 57, 12),
                _ => Rectangle.Empty
            };
            if (!compressed.IsEmpty) return compressed;
        }
        return control switch
        {
            Control.SimulationTab => new(panel.Right - 203, panel.Y + 1, 28, 12),
            Control.SimulationRun => new(panel.X + 9, panel.Y + 133, panel.Width - 18, 13),
            Control.SimulationExport => new(panel.X + 9, panel.Y + 162, half, 12),
            Control.DebugTab => new(panel.Right - 173, panel.Y + 1, 40, 12),
            Control.DebugSlotPrevious => new(panel.X + 9, panel.Y + 146, 19, 12),
            Control.DebugSlotNext => new(panel.Right - 28, panel.Y + 146, 19, 12),
            Control.DebugClear => new(panel.X + 9, panel.Y + 162, half, 12),
            Control.MovesTab => new(panel.Right - 131, panel.Y + 1, 54, 12),
            Control.SpeciesTab => new(panel.Right - 75, panel.Y + 1, 69, 12),
            Control.Previous => new(panel.X + 9, panel.Y + 15, 19, 14),
            Control.Next => new(panel.Right - 28, panel.Y + 15, 19, 14),
            Control.SectionPrevious => new(panel.X + 9, panel.Y + 48, 19, 12),
            Control.SectionNext => new(panel.Right - 28, panel.Y + 48, 19, 12),
            Control.FieldPrevious => new(panel.X + 9, panel.Y + 62, 19, 12),
            Control.FieldNext => new(panel.Right - 28, panel.Y + 62, 19, 12),
            Control.Value => new(panel.X + 9, panel.Y + 86, panel.Width - 18, 14),
            Control.ValuePrevious => new(panel.Right - 52, panel.Y + 86, 19, 14),
            Control.ValueNext => new(panel.Right - 30, panel.Y + 86, 19, 14),
            Control.Apply => new(panel.X + 9, panel.Y + 120, panel.Width - 18, 12),
            Control.RestoreMove => new(panel.X + 9, panel.Y + 134, half, 12),
            Control.Restore => new(panel.Right - 9 - half, panel.Y + 134, half, 12),
            Control.Save => new(panel.X + 9, panel.Y + 148, half, 12),
            Control.Load => new(panel.Right - 9 - half, panel.Y + 148, half, 12),
            Control.Export => new(panel.X + 9, panel.Y + 162, half, 12),
            Control.Close => new(panel.Right - 9 - half, panel.Y + 162, half, 12),
            _ => Rectangle.Empty
        };
    }

    private Control Locate(Rectangle visible, Pointer pointer)
    {
        var point = new Point((int)MathF.Floor(pointer.X), (int)MathF.Floor(pointer.Y));
        if (!visible.Contains(point)) return Control.None;
        if (Gear(visible).Contains(point)) return Control.Gear;
        var panel = Panel(visible);
        if (!IsOpen || !panel.Contains(point)) return Control.None;
        if (Bounds(panel, Control.MovesTab).Contains(point)) return Control.MovesTab;
        if (originalSpecies != null && Bounds(panel, Control.SpeciesTab).Contains(point)) return Control.SpeciesTab;
        if (Bounds(panel, Control.DebugTab).Contains(point)) return Control.DebugTab;
        if (originalSpecies != null && Bounds(panel, Control.SimulationTab).Contains(point)) return Control.SimulationTab;
        if (simulationTab)
        {
            if (Bounds(panel, Control.SectionPrevious).Contains(point)) return Control.SectionPrevious;
            if (SimulationSelectsValue)
            {
                if (Bounds(panel, Control.ValuePrevious).Contains(point)) return Control.ValuePrevious;
                if (Bounds(panel, Control.ValueNext).Contains(point)) return Control.ValueNext;
            }
            foreach (var control in simulationFocusStops)
                if (Bounds(panel, control).Contains(point)) return control;
            return Control.None;
        }
        if (debugTab)
        {
            if (Bounds(panel, Control.DebugSlotPrevious).Contains(point)) return Control.DebugSlotPrevious;
            foreach (var control in debugFocusStops)
                if (Bounds(panel, control).Contains(point)) return control;
            return Control.None;
        }
        if (Bounds(panel, Control.Previous).Contains(point)) return Control.Previous;
        if (Bounds(panel, Control.SectionPrevious).Contains(point)) return Control.SectionPrevious;
        if (Bounds(panel, Control.FieldPrevious).Contains(point)) return Control.FieldPrevious;
        if (ValueChoice)
        {
            if (Bounds(panel, Control.ValuePrevious).Contains(point)) return Control.ValuePrevious;
            if (Bounds(panel, Control.ValueNext).Contains(point)) return Control.ValueNext;
        }
        foreach (var control in focusOrder)
            if (Bounds(panel, control).Contains(point)) return control;
        return Control.None;
    }

    public void Draw(PixelCanvas canvas, Rectangle visible, Action<string, Rectangle> preview, MoveDefinition debugMove,
        string? audioStatus = null, Battle? liveBattle = null)
    {
        var gear = Gear(visible);
        Color ink = BattlefieldView.Ink, cream = BattlefieldView.Cream, teal = BattlefieldView.Teal;
        canvas.Panel(gear.X, gear.Y, gear.Width, gear.Height, ink, IsOpen || hovered == Control.Gear ? teal : cream);
        int x = gear.X + 4, y = gear.Y + 3;
        Color icon = IsOpen ? teal : cream;
        canvas.Rect(x + 2, y + 2, 7, 7, icon);
        canvas.Rect(x + 4, y, 3, 11, icon);
        canvas.Rect(x, y + 4, 11, 3, icon);
        canvas.Rect(x + 1, y + 1, 2, 2, icon); canvas.Rect(x + 8, y + 1, 2, 2, icon);
        canvas.Rect(x + 1, y + 8, 2, 2, icon); canvas.Rect(x + 8, y + 8, 2, 2, icon);
        canvas.Rect(x + 4, y + 4, 3, 3, ink);
        if (!IsOpen) return;
        DrawEditor(canvas, visible, preview, debugMove);
        if (liveBattle != null && Panel(visible).X - visible.X >= 200)
            DrawLiveAttributes(canvas, visible, liveBattle, audioStatus);
        else if (audioStatus != null && Panel(visible).X - visible.X >= 200)
        {
            canvas.Panel(visible.X + 12, visible.Y + 82, 184, 18, ink, teal);
            canvas.Text(audioStatus, visible.X + 18, visible.Y + 87, cream);
        }
    }

    private void DrawEditor(PixelCanvas canvas, Rectangle visible, Action<string, Rectangle> preview, MoveDefinition debugMove)
    {
        var panel = Panel(visible);
        Color ink = BattlefieldView.Ink, cream = BattlefieldView.Cream, teal = BattlefieldView.Teal;
        Color fill = new(32, 57, 61), warning = new(237, 143, 117);
        if (panel.IsEmpty)
        {
            canvas.Text(visible.Width >= 108 ? "PAUSA  F1 FECHA" : "PAUSA", visible.X + 4, visible.Y + 7, teal);
            if (visible.Width >= 108) canvas.Text("AUMENTE A JANELA", visible.X + 4, visible.Y + 24, cream);
            return;
        }

        canvas.Panel(panel.X, panel.Y, panel.Width, panel.Height, ink, teal);
        canvas.Text("PAUSA", panel.X + 4, panel.Y + 4, teal);
        if (SpeciesPending || AccuracyPending || original.Any(move => EditableFields(move).Any(field => GetText(move, field) != field.Read(active[move.Id]))))
        {
            if (originalSpecies == null && panel.Width >= 258)
                canvas.Text("PENDENTE", panel.X + 37, panel.Y + 4, teal);
            else canvas.Rect(panel.X + 3, panel.Y + 13, 3, 3, teal);
        }
        Button(Control.DebugTab, "DEBUG");
        Button(Control.MovesTab, "GOLPES");
        if (originalSpecies != null)
        {
            Button(Control.SpeciesTab, "ESPECIES");
            Button(Control.SimulationTab, "SIM");
        }
        if (simulationTab)
        {
            DrawSimulationControls();
            return;
        }
        if (debugTab)
        {
            DrawDebugControls();
            return;
        }

        void DrawSimulationControls()
        {
            Text($"1 {BattleDebugView.ProfileLabel(simulationProfiles.First)} / 2 {BattleDebugView.ProfileLabel(simulationProfiles.Second)}", 15, teal);
            Text($"1 {SimulationSpecies(simulationFirst).Name} / 2 {SimulationSpecies(simulationSecond).Name}", 24, cream);
            Text($"{simulationNumbers[0]} LUTAS / LIM {simulationNumbers[2]}S / SEM {simulationNumbers[1]}", 34, cream);
            Selector(Control.SectionPrevious, Control.SectionNext, simulationFields[simulationField]);
            var field = Bounds(panel, Control.Value);
            canvas.Panel(field.X, field.Y, field.Width, field.Height, fill, focus == Control.Value ? teal : cream);
            canvas.Text(Clip(SimulationValue, (field.Width - 60) / 6), field.X + 5, field.Y + 3, cream);
            if (SimulationSelectsValue)
            {
                Button(Control.ValuePrevious, "<");
                Button(Control.ValueNext, ">");
            }
            else if (focus == Control.Value)
            {
                if (replaceOnType) canvas.Rect(field.X + 4, field.Y + 10, Math.Max(5, SimulationValue.Length * 6), 1, teal);
                else canvas.Rect(field.X + 5 + Math.Min(SimulationValue.Length, (field.Width - 60) / 6) * 6, field.Y + 10, 5, 1, teal);
            }
            Text(SimulationSummary, 64, teal);
            Text(SimulationDetails, 74, cream);
            if (simulationResult is { } result)
            {
                var first = result.Combatants[0];
                var second = result.Combatants[1];
                Text(FormattableString.Invariant($"HP MEDIO 1/{first.AverageRemainingHP:0.0}  2/{second.AverageRemainingHP:0.0}"), 104, cream);
                Text($"DANO REAL 1/{first.DamageDealt}  2/{second.DamageDealt}", 114, cream);
                Text($"LIMITES {result.TimeLimits}  /  GOLPES NO JSON", 124, cream);
            }
            Button(Control.SimulationRun, SimulationRunning ? "CANCELAR SIMULACAO" : "INICIAR SIMULACAO");
            Text(status, 150, statusIsError ? warning : cream);
            Button(Control.SimulationExport, "EXPORTAR JSON");
            Button(Control.Close, "FECHAR");
        }

        void DrawDebugControls()
        {
            for (int i = 0; i < BattleDebugView.Options.Length; i++)
            {
                var option = BattleDebugView.Options[i];
                var control = Control.DebugFirst + i;
                var box = Bounds(panel, control);
                bool highlighted = focus == control || hovered == control;
                bool enabled = Layers.HasFlag(option.Layer);
                if (highlighted) canvas.Rect(box.X, box.Y, box.Width, box.Height, fill);
                canvas.Panel(box.X + 1, box.Y + 1, 8, 8, ink, option.Color);
                if (enabled) canvas.Rect(box.X + 3, box.Y + 3, 4, 4, option.Color);
                canvas.Text(Clip(option.Label, (box.Width - 13) / 6), box.X + 13, box.Y + 1, enabled ? option.Color : cream);
            }
            Selector(Control.DebugSlotPrevious, Control.DebugSlotNext, $"SLOT {DebugSlot + 1} / {debugMove.Name}");
            Button(Control.DebugClear, "DESLIGAR TUDO");
            Button(Control.Close, "FECHAR");
        }

        if (speciesTab)
        {
            Selector(Control.Previous, Control.Next, Clip(SpeciesText(SelectedSpecies, attributes[0]), 18));
            preview(SelectedSpecies.Id, new(panel.Right - 54, panel.Y + 13, 23, 17));
            Text($"{SelectedSpecies.Id} / {SelectedSpecies.SpriteDirectory}", 31, cream);
            Text(SelectedSpecies.AnimationPath, 39, cream);
        }
        else
        {
            Selector(Control.Previous, Control.Next, Selected.Name);
            if (AccuracySection)
            {
                Text("COMPARTILHADO POR TODOS OS PROJETEIS", 31, cream);
                Text("ANGULOS MAXIMOS DO DESVIO", 39, cream);
            }
            else
            {
                Text($"{Selected.Id} / {Selected.Element} / {Selected.Animation}", 31, cream);
                Text(Selected.Debuff is { } effect ? $"{Selected.Category} / EFEITO {effect}" : Selected.Category.ToString(), 39, cream);
            }
        }
        Selector(Control.SectionPrevious, Control.SectionNext, speciesTab ? SpeciesSectionName :
            AccuracySection ? "PRECISAO GLOBAL" : sections[sectionIndex].Name);
        Selector(Control.FieldPrevious, Control.FieldNext, speciesTab ? SpeciesFieldName :
            AccuracySection ? accuracyFields[fieldIndex] : SelectedField.Label);

        string origin = "ORIG " + (speciesTab ? DisplayValue(SpeciesComparison(originalSpecies!, SelectedSpecies, default)) :
            AccuracySection ? AccuracyText(originalAccuracy, fieldIndex) : SelectedField.Read(Selected));
        string activeLabel = "ATIVO " + (speciesTab ? DisplayValue(SpeciesComparison(activeSpecies!, ActiveSpecies, activeProfiles)) :
            AccuracySection ? AccuracyText(activeAccuracy, fieldIndex) : SelectedField.Read(active[Selected.Id]));
        canvas.Text(Clip(origin, (panel.Width - 24) / 12), panel.X + 10, panel.Y + 76, cream);
        canvas.Text(Clip(activeLabel, (panel.Width - 24) / 12), panel.Center.X + 2, panel.Y + 76, teal);
        var entry = Bounds(panel, Control.Value);
        canvas.Panel(entry.X, entry.Y, entry.Width, entry.Height, fill, statusIsError && focus == Control.Value ? warning :
            focus == Control.Value ? teal : cream);
        string text = DisplayValue(ValueText);
        canvas.Text(text, entry.X + 5, entry.Y + 3, cream);
        if (ValueChoice)
        {
            Button(Control.ValuePrevious, "<");
            Button(Control.ValueNext, ">");
        }
        else
        {
            if (focus == Control.Value && replaceOnType && text.Length > 0)
            {
                canvas.Rect(entry.X + 4, entry.Y + 2, text.Length * 6 + 2, 10, new(70, 111, 95));
                canvas.Text(text, entry.X + 5, entry.Y + 3, cream);
            }
            canvas.Text("RASCUNHO", entry.Right - 53, entry.Y + 3, teal);
            if (focus == Control.Value && !replaceOnType)
                canvas.Rect(entry.X + 5 + text.Length * 6, entry.Y + 11, 5, 1, teal);
        }

        string message = status.Length == 0 ? "Aplicar reinicia a batalha." : status;
        int capacity = (panel.Width - 20) / 6;
        int split = message.Length <= capacity ? message.Length : message.LastIndexOf(' ', capacity);
        if (split <= 0) split = capacity;
        Text(message[..split], 102, statusIsError ? warning : cream);
        if (split < message.Length) Text(message[split..].TrimStart(), 110, statusIsError ? warning : cream);

        foreach (var button in buttons)
            Button(button, button switch
            {
                Control.Apply => "APLICAR E REINICIAR",
                Control.RestoreMove => speciesTab ? "RESTAURAR ESPECIE" : AccuracySection ? "RESTAURAR MIRA" : "RESTAURAR GOLPE",
                Control.Restore => "RESTAURAR TUDO",
                Control.Save => "SALVAR PERFIL",
                Control.Load => "CARREGAR PERFIL",
                Control.Export => "EXPORTAR JSON",
                _ => "FECHAR"
            });

        void Text(string value, int y, Color color) =>
            canvas.Text(Clip(value, (panel.Width - 20) / 6), panel.X + 10, panel.Y + y, color);

        void Selector(Control previous, Control next, string label)
        {
            Button(previous, "<");
            Button(next, ">");
            label = Clip(label, (panel.Width - 62) / 6);
            canvas.Text(label, panel.Center.X - label.Length * 3, Bounds(panel, previous).Y + 2, cream);
        }

        void Button(Control control, string label)
        {
            var box = Bounds(panel, control);
            bool focused = focus == control || hovered == control ||
                control == Control.MovesTab && !speciesTab && !debugTab && !simulationTab || control == Control.SpeciesTab && speciesTab ||
                control == Control.DebugTab && debugTab || control == Control.SimulationTab && simulationTab;
            canvas.Panel(box.X, box.Y, box.Width, box.Height, fill, focused ? teal : new Color(70, 111, 95));
            canvas.Text(label, box.Center.X - label.Length * 3, box.Y + 2, focused ? teal : cream);
        }
    }

    private static string Clip(string text, int capacity) => text.Length > capacity ? text[..capacity] : text;
}
