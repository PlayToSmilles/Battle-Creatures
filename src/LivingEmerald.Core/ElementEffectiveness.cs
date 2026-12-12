using static LivingEmerald.Core.Element;

namespace LivingEmerald.Core;

public static class ElementEffectiveness
{
    public static float Against(Element attacking, Element primary, Element? secondary = null) =>
        Single(attacking, primary) * (secondary is { } other ? Single(attacking, other) : 1);

    // Conventional Gen VI+ matchups. Each row lists the non-neutral defenders.
    private static float Single(Element attacking, Element defending)
    {
        if (!Enum.IsDefined(defending)) throw new ArgumentOutOfRangeException(nameof(defending));
        return attacking switch
        {
            Normal => defending switch
            {
                Ghost => 0,
                Rock or Steel => .5f,
                _ => 1
            },
            Fire => defending switch
            {
                Fire or Water or Rock or Dragon => .5f,
                Grass or Ice or Bug or Steel => 2,
                _ => 1
            },
            Water => defending switch
            {
                Water or Grass or Dragon => .5f,
                Fire or Ground or Rock => 2,
                _ => 1
            },
            Electric => defending switch
            {
                Ground => 0,
                Electric or Grass or Dragon => .5f,
                Water or Flying => 2,
                _ => 1
            },
            Grass => defending switch
            {
                Fire or Grass or Poison or Flying or Bug or Dragon or Steel => .5f,
                Water or Ground or Rock => 2,
                _ => 1
            },
            Ice => defending switch
            {
                Fire or Water or Ice or Steel => .5f,
                Grass or Ground or Flying or Dragon => 2,
                _ => 1
            },
            Fighting => defending switch
            {
                Ghost => 0,
                Poison or Flying or Psychic or Bug or Fairy => .5f,
                Normal or Ice or Rock or Dark or Steel => 2,
                _ => 1
            },
            Poison => defending switch
            {
                Steel => 0,
                Poison or Ground or Rock or Ghost => .5f,
                Grass or Fairy => 2,
                _ => 1
            },
            Ground => defending switch
            {
                Flying => 0,
                Grass or Bug => .5f,
                Fire or Electric or Poison or Rock or Steel => 2,
                _ => 1
            },
            Flying => defending switch
            {
                Electric or Rock or Steel => .5f,
                Grass or Fighting or Bug => 2,
                _ => 1
            },
            Psychic => defending switch
            {
                Dark => 0,
                Psychic or Steel => .5f,
                Fighting or Poison => 2,
                _ => 1
            },
            Bug => defending switch
            {
                Fire or Fighting or Poison or Flying or Ghost or Steel or Fairy => .5f,
                Grass or Psychic or Dark => 2,
                _ => 1
            },
            Rock => defending switch
            {
                Fighting or Ground or Steel => .5f,
                Fire or Ice or Flying or Bug => 2,
                _ => 1
            },
            Ghost => defending switch
            {
                Normal => 0,
                Dark => .5f,
                Psychic or Ghost => 2,
                _ => 1
            },
            Dragon => defending switch
            {
                Fairy => 0,
                Steel => .5f,
                Dragon => 2,
                _ => 1
            },
            Dark => defending switch
            {
                Fighting or Dark or Fairy => .5f,
                Psychic or Ghost => 2,
                _ => 1
            },
            Steel => defending switch
            {
                Fire or Water or Electric or Steel => .5f,
                Ice or Rock or Fairy => 2,
                _ => 1
            },
            Fairy => defending switch
            {
                Fire or Poison or Steel => .5f,
                Fighting or Dragon or Dark => 2,
                _ => 1
            },
            _ => throw new ArgumentOutOfRangeException(nameof(attacking))
        };
    }
}
