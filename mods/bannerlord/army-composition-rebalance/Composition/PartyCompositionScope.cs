using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;

namespace ArmyCompositionRebalance.Composition;

/// <summary>
/// Decides which parties the composition system may steer.
/// Mercenary / minor-faction clans keep their custom trees untouched.
/// </summary>
internal static class PartyCompositionScope
{
    public static bool ShouldSkip(MobileParty? party)
    {
        var clan = party?.LeaderHero?.Clan;
        if (clan == null)
        {
            return false;
        }

        // Custom troop trees: Skolderbrotva, Legion, Jawwal, Hidden Hand, etc.
        return clan.IsMinorFaction || clan.IsClanTypeMercenary;
    }
}
