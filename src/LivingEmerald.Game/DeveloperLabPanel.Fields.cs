using System.Globalization;
using LivingEmerald.Core;

namespace LivingEmerald.Game;

internal sealed partial class DeveloperLabPanel
{
    private sealed record Field(string Label, Func<MoveDefinition, string> Read,
        Func<MoveDefinition, string, MoveDefinition> Edit, Func<MoveDefinition, bool>? Available = null, string[]? Choices = null)
    {
        public bool IsAvailable(MoveDefinition move) => Available?.Invoke(move) != false;
    }

    private sealed record Section(string Name, params Field[] Fields);

    private static readonly Section[] fieldGroups =
    [
        new("BASICOS",
            Integer("POTENCIA", m => m.Power, (m, v) => m with { Power = v }),
            Number("ALCANCE  PX", m => m.Range, (m, v) => m with { Range = v }),
            Integer("PP MAXIMO", m => m.PP, (m, v) => m with { PP = v }),
            Number("RECARGA  S", m => m.Cooldown, (m, v) => m with { Cooldown = v }),
            new("CATEGORIA DE DANO", m => m.DamageCategory.ToString(),
                (m, v) => m with { DamageCategory = Enum.Parse<DamageCategory>(v) }, Choices: Enum.GetNames<DamageCategory>())),
        new("TEMPORIZACAO",
            Number("PREPARACAO  S", m => m.Windup, (m, v) => m with { Windup = v }),
            Number("EXECUCAO  S", m => m.Execution, (m, v) => m with { Execution = v }),
            Number("RECUPERACAO  S", m => m.Recovery, (m, v) => m with { Recovery = v })),
        new("PROJETEIS",
            Number("VELOCIDADE  PX/S", m => m.ProjectileSpeed, (m, v) => m with { ProjectileSpeed = v }, Projectile),
            Number("RAIO  PX", m => m.ProjectileRadius, (m, v) => m with { ProjectileRadius = v }, Projectile)),
        new("MOVIMENTO",
            Number("MULT. PREPARACAO", m => m.Movement?.Preparation ?? 0,
                (m, v) => m with { Movement = (m.Movement ?? new()) with { Preparation = v } }),
            Number("MULT. EXECUCAO", m => m.Movement?.Execution ?? 0,
                (m, v) => m with { Movement = (m.Movement ?? new()) with { Execution = v } }, m => m.Category != MoveCategory.PhysicalDash),
            Number("MULT. RECUPERACAO", m => m.Movement?.Recovery ?? 0,
                (m, v) => m with { Movement = (m.Movement ?? new()) with { Recovery = v } })),
        new("IMPACTO",
            Number("KNOCKBACK  PX", m => m.Impact?.Knockback ?? 0,
                (m, v) => m with { Impact = (m.Impact ?? new()) with { Knockback = v } }, Damaging),
            Number("HITSTOP  MS", m => m.Impact?.HitstopMs ?? 0,
                (m, v) => m with { Impact = (m.Impact ?? new()) with { HitstopMs = v } }, Damaging),
            Number("FLASH  MS", m => m.Impact?.FlashMs ?? 0,
                (m, v) => m with { Impact = (m.Impact ?? new()) with { FlashMs = v } }, Damaging),
            Number("SHAKE  PX", m => m.Impact?.Shake ?? 0,
                (m, v) => m with { Impact = (m.Impact ?? new()) with { Shake = v } }, Damaging)),
        new("EFEITOS TEMPORARIOS",
            Number("DURACAO  S", m => m.DebuffDuration, (m, v) => m with { DebuffDuration = v }),
            Integer("DELTA DE ESTAGIO", m => m.StageDelta, (m, v) => m with { StageDelta = v }),
            new("ATRIBUTO AFETADO", m => m.Debuff?.ToString() ?? "None",
                (m, v) => v == "None" ? m with { Debuff = null, StageDelta = 0, DebuffDuration = 0, DebuffChance = 100 } :
                    m with { Debuff = Enum.Parse<AttributeKind>(v) },
                Choices: ["None", .. Enum.GetNames<AttributeKind>()]),
            Number("CHANCE  0 A 100", m => m.DebuffChance, (m, v) => m with { DebuffChance = v }))
    ];

    private static bool Damaging(MoveDefinition move) => move.DamageCategory != DamageCategory.Status;
    private static bool Projectile(MoveDefinition move) => move.Category == MoveCategory.Projectile;
    private bool ValueChoice => speciesTab ? CurrentChoice != Choice.None : !AccuracySection && SelectedField.Choices != null;

    private static Field Number(string label, Func<MoveDefinition, float> read, Func<MoveDefinition, float, MoveDefinition> edit,
        Func<MoveDefinition, bool>? available = null) =>
        new(label, m => read(m).ToString("R", CultureInfo.InvariantCulture), (m, text) =>
        {
            return edit(m, ParseNumber(text));
        }, available);

    private static Field Integer(string label, Func<MoveDefinition, int> read, Func<MoveDefinition, int, MoveDefinition> edit,
        Func<MoveDefinition, bool>? available = null) =>
        new(label, m => read(m).ToString(CultureInfo.InvariantCulture), (m, text) =>
        {
            return edit(m, ParseInteger(text));
        }, available);

    private static float ParseNumber(string text) =>
        float.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float value) && float.IsFinite(value)
            ? value : throw new FormatException("Informe um numero finito.");

    private static int ParseInteger(string text) =>
        int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
            ? value : throw new FormatException("Informe um numero inteiro.");

    private static IEnumerable<Field> EditableFields(MoveDefinition move) =>
        fieldGroups.SelectMany(section => section.Fields).Where(field => field.IsAvailable(move));

    private Section[] sections = [];
    private Field[] fields = [];
    private int sectionIndex, fieldIndex;

    private void SelectMove(int index)
    {
        selectedIndex = index;
        sections = fieldGroups.Where(section => section.Fields.Any(field => field.IsAvailable(Selected))).ToArray();
        SelectSection(0);
    }

    private void SelectSection(int index)
    {
        sectionIndex = index;
        if (!AccuracySection) fields = sections[index].Fields.Where(field => field.IsAvailable(Selected)).ToArray();
        fieldIndex = 0;
    }

    private Field SelectedField => fields[fieldIndex];

    private void SelectField(int index, Field field)
    {
        SelectMove(index);
        SelectSection(Array.FindIndex(sections, section => section.Fields.Contains(field)));
        fieldIndex = Array.IndexOf(fields, field);
    }
}
