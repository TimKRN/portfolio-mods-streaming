using System;
using System.Collections.Generic;
using ArmyCompositionRebalance.Composition;

namespace ArmyCompositionRebalance.Classification;

/// <summary>
/// Factory-default troop class overrides (player-tuned baseline shipped with the mod).
/// Applied when no user troop_classification.json exists yet; user file always wins afterward.
/// </summary>
internal static class DefaultTroopClassifications
{
    public static readonly IReadOnlyDictionary<string, TroopType> Values =
        new Dictionary<string, TroopType>(StringComparer.OrdinalIgnoreCase)
        {
            ["aserai_infantry"] = TroopType.Infantry,
            ["aserai_mameluke_regular"] = TroopType.SkirmisherCavalry,
            ["aserai_veteran_infantry"] = TroopType.Infantry,
            ["aserai_youth"] = TroopType.SkirmisherCavalry,
            ["battanian_clanwarrior"] = TroopType.Infantry,
            ["battanian_falxman"] = TroopType.ShockInfantry,
            ["battanian_mounted_skirmisher"] = TroopType.Cavalry,
            ["battanian_oathsworn"] = TroopType.Infantry,
            ["battanian_raider"] = TroopType.ShockInfantry,
            ["battanian_veteran_falxman"] = TroopType.ShockInfantry,
            ["battanian_volunteer"] = TroopType.Infantry,
            ["bold_contender"] = TroopType.Unknown,
            ["bold_contender_easy"] = TroopType.Unknown,
            ["bold_contender_hard"] = TroopType.Unknown,
            ["bold_contender_normal"] = TroopType.Unknown,
            ["bold_contender_very_hard"] = TroopType.Unknown,
            ["confident_contender"] = TroopType.Unknown,
            ["confident_contender_easy"] = TroopType.Unknown,
            ["confident_contender_hard"] = TroopType.Unknown,
            ["confident_contender_normal"] = TroopType.Unknown,
            ["confident_contender_very_hard"] = TroopType.Unknown,
            ["dignified_contender"] = TroopType.Unknown,
            ["dignified_contender_easy"] = TroopType.Unknown,
            ["dignified_contender_hard"] = TroopType.Unknown,
            ["dignified_contender_normal"] = TroopType.Unknown,
            ["dignified_contender_very_hard"] = TroopType.Unknown,
            ["eastern_mercenary"] = TroopType.Infantry,
            ["guard_aserai"] = TroopType.Unknown,
            ["guard_battania"] = TroopType.Unknown,
            ["guard_empire"] = TroopType.Unknown,
            ["guard_khuzait"] = TroopType.Unknown,
            ["guard_nord"] = TroopType.Unknown,
            ["guard_sturgia"] = TroopType.Unknown,
            ["guard_vlandia"] = TroopType.Unknown,
            ["hardy_contender"] = TroopType.Unknown,
            ["hardy_contender_easy"] = TroopType.Unknown,
            ["hardy_contender_hard"] = TroopType.Unknown,
            ["hardy_contender_normal"] = TroopType.Unknown,
            ["hardy_contender_very_hard"] = TroopType.Unknown,
            ["hidden_hand_tier_1"] = TroopType.Archer,
            ["imperial_elite_menavliaton"] = TroopType.ShockInfantry,
            ["imperial_menavliaton"] = TroopType.ShockInfantry,
            ["imperial_trained_infantryman"] = TroopType.Infantry,
            ["jawwal_tier_1"] = TroopType.Infantry,
            ["legion_of_the_betrayed_tier_1"] = TroopType.Infantry,
            ["legion_of_the_betrayed_tier_2"] = TroopType.Infantry,
            ["nord_axe_warrior"] = TroopType.Infantry,
            ["nord_bat_template_flamboyant"] = TroopType.Unknown,
            ["nord_bat_template_heavy"] = TroopType.Unknown,
            ["nord_bat_template_lady"] = TroopType.Unknown,
            ["nord_bat_template_medium"] = TroopType.Unknown,
            ["nord_bat_template_woodsman"] = TroopType.Unknown,
            ["nord_berserkr"] = TroopType.Infantry,
            ["nord_boandi"] = TroopType.Infantry,
            ["nord_hirdmann"] = TroopType.Infantry,
            ["nord_huscarl"] = TroopType.Infantry,
            ["nord_jarlsmann"] = TroopType.Infantry,
            ["nord_spear_warrior"] = TroopType.Infantry,
            ["nord_thegn"] = TroopType.Infantry,
            ["nord_ulfhednar"] = TroopType.ShockInfantry,
            ["nord_ungmann"] = TroopType.Infantry,
            ["nord_vargr"] = TroopType.ShockInfantry,
            ["npc_armed_wanderer_equipment_template_nord"] = TroopType.Unknown,
            ["npc_companion_equipment_template_nord"] = TroopType.Unknown,
            ["npc_wanderer_equipment_template_nord"] = TroopType.Unknown,
            ["ryt_torch_bearer"] = TroopType.Unknown,
            ["skolderbrotva_tier_1"] = TroopType.Infantry,
            ["sturgian_spearman"] = TroopType.Infantry,
            ["sturgian_veteran_warrior"] = TroopType.Infantry,
            ["varyag"] = TroopType.Infantry,
            ["varyag_veteran"] = TroopType.Cavalry,
            ["vlandian_voulgier"] = TroopType.ShockInfantry,
        };
}

