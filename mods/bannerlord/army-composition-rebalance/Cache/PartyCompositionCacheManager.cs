using System.Collections.Generic;
using ArmyCompositionRebalance.Composition;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.ObjectSystem;

namespace ArmyCompositionRebalance.Cache;

internal static class PartyCompositionCacheManager
{
    private static readonly Dictionary<MBGUID, PartyCompositionCache> Cache = new();
    private static readonly HashSet<uint> PartiesInArmy = new();

    public static PartyCompositionCache GetOrCompute(MobileParty? party)
    {
        if (party?.Party?.MemberRoster == null)
        {
            return PartyCompositionCache.Empty;
        }

        var id = party.Id;
        if (Cache.TryGetValue(id, out var existing) && existing.IsValid)
        {
            return existing;
        }

        var rebuilt = RebuildCache(party);
        Cache[id] = rebuilt;
        return rebuilt;
    }

    public static void Remove(MobileParty? party)
    {
        if (party == null)
        {
            return;
        }

        Cache.Remove(party.Id);
    }

    public static void OnRecruitAdded(MobileParty party, CharacterObject recruit, int count)
    {
        GetOrCompute(party)?.ApplyRecruit(recruit, count);
    }

    public static void OnTroopUpgraded(MobileParty party, CharacterObject from, CharacterObject to, int count)
    {
        GetOrCompute(party)?.ApplyUpgrade(from, to, count);
    }

    public static void ValidateCache(MobileParty? party)
    {
        if (party?.Party?.MemberRoster == null)
        {
            return;
        }

        var id = party.Id;
        if (!Cache.TryGetValue(id, out var existing) || !existing.VerifyAgainstRoster(party))
        {
            Cache[id] = RebuildCache(party);
        }
    }

    public static void MarkPartyInArmy(MobileParty? party)
    {
        if (party?.Army == null)
        {
            return;
        }

        PartiesInArmy.Add(party.Id.SubId);
    }

    public static void RemoveMarkedPartyInArmy(MobileParty? party)
    {
        if (party == null)
        {
            return;
        }

        PartiesInArmy.Remove(party.Id.SubId);
    }

    public static bool PartyIsInArmy(MobileParty? party)
    {
        return party != null && PartiesInArmy.Contains(party.Id.SubId);
    }

    public static void ClearAll()
    {
        Cache.Clear();
        PartiesInArmy.Clear();
    }

    private static PartyCompositionCache RebuildCache(MobileParty party)
    {
        var target = PartyCompositionService.GetTargetRatioPercent(party);
        var counts = PartyCompositionService.GetCurrentPartyComposition(party);
        return new PartyCompositionCache(party, target, counts);
    }
}
