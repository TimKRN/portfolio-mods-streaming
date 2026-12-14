using System.Collections.Generic;
using System.Linq;
using ArmyCompositionRebalance.Composition;

namespace ArmyCompositionRebalance.Settings;

internal static class CulturePresets
{
    public static readonly string[] CulturePriority =
    {
        "vlandia", "battania", "sturgia", "nord", "aserai", "khuzait", "empire"
    };

    public static readonly (string Prop, string LabelId, string LabelFallback)[] TroopProps =
    {
        ("Infantry", "ACR_InfantryPct", "Infantry %"),
        ("Skirmisher", "ACR_SkirmisherPct", "Skirmisher %"),
        ("ShockInfantry", "ACR_ShockInfantryPct", "Shock Infantry %"),
        ("Archer", "ACR_ArcherPct", "Archer %"),
        ("Cavalry", "ACR_CavalryPct", "Melee Cavalry %"),
        ("SkirmisherCavalry", "ACR_SkirmisherCavalryPct", "Skirmisher Cavalry %"),
        ("CavalryArcher", "ACR_CavalryArcherPct", "Cavalry Archer %")
    };

    // Order: Infantry, Skirmisher, ShockInfantry, Archer, Cavalry, SkirmisherCavalry, CavalryArcher
    public static readonly Dictionary<string, Dictionary<TroopType, float>> DefaultPercents = new()
    {
        ["empire"] = Percent(35, 13, 12, 25, 10, 0, 5),
        ["vlandia"] = Percent(42, 0, 16, 27, 15, 0, 0),
        ["battania"] = Percent(20, 26, 16, 28, 10, 0, 0),
        ["sturgia"] = Percent(24, 18, 18, 25, 10, 5, 0),
        ["nord"] = Percent(45, 0, 25, 30, 0, 0, 0),
        ["aserai"] = Percent(43, 0, 14, 23, 0, 15, 5),
        ["khuzait"] = Percent(52, 0, 0, 18, 5, 0, 25),
        ["others"] = Percent(45, 0, 10, 25, 15, 0, 5)
    };

    // Kept as alias for older call sites / editor reset.
    public static Dictionary<string, Dictionary<TroopType, float>> WarlordPercents => DefaultPercents;

    public static void ApplyPercents(CulturePreferenceOptions options, Dictionary<TroopType, float> percents)
    {
        foreach (var pair in percents)
        {
            options.SetWeight(pair.Key, pair.Value);
        }

        options.Enabled = true;
    }

    public static void ApplyWarlordPercents(CulturePreferenceOptions options, string cultureId)
        => ApplyDefaultPercents(options, cultureId);

    public static void ApplyDefaultPercents(CulturePreferenceOptions options, string cultureId)
    {
        if (!DefaultPercents.TryGetValue(cultureId, out var percents))
        {
            percents = DefaultPercents["others"];
        }

        ApplyPercents(options, percents);
    }

    private static Dictionary<TroopType, float> Percent(
        float infantry, float skirmisher, float shockInfantry, float archer,
        float cavalry, float skirmisherCavalry, float cavalryArcher)
    {
        var raw = new Dictionary<TroopType, float>
        {
            [TroopType.Infantry] = infantry,
            [TroopType.Skirmisher] = skirmisher,
            [TroopType.ShockInfantry] = shockInfantry,
            [TroopType.Archer] = archer,
            [TroopType.Cavalry] = cavalry,
            [TroopType.SkirmisherCavalry] = skirmisherCavalry,
            [TroopType.CavalryArcher] = cavalryArcher
        };

        var sum = raw.Values.Sum();
        if (sum <= 0f)
        {
            return raw;
        }

        return raw.ToDictionary(p => p.Key, p => p.Value / sum * 100f);
    }
}
