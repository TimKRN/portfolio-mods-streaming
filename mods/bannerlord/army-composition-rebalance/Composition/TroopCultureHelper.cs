using ArmyCompositionRebalance.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;

namespace ArmyCompositionRebalance.Composition;

internal static class TroopCultureHelper
{
    public static bool IsBanditTroop(CharacterObject? troop)
    {
        if (troop == null)
        {
            return false;
        }

        if (troop.Occupation == Occupation.Bandit)
        {
            return true;
        }

        var culture = troop.Culture;
        return culture != null && culture.IsBandit;
    }

    public static bool IsOwnCulture(CharacterObject? troop, Hero? leader)
    {
        if (troop?.Culture == null || leader?.Culture == null)
        {
            return false;
        }

        return troop.Culture.StringId == leader.Culture.StringId;
    }

    /// <summary>
    /// Multiplier applied on recruitment/upgrade desire.
    /// 0 = never pick this troop (when bandits are blocked).
    /// </summary>
    public static float GetCultureDesireMultiplier(CharacterObject troop, Hero? leader)
    {
        if (IsBanditTroop(troop))
        {
            return SettingsData.BlockBanditTroopRecruitment ? 0f : 0.15f;
        }

        if (!SettingsData.PreferOwnCultureTroops || leader?.Culture == null)
        {
            return 1f;
        }

        if (IsOwnCulture(troop, leader))
        {
            return 1.85f;
        }

        // Foreign regular troops: still possible, but clearly deprioritized.
        return 0.35f;
    }
}
