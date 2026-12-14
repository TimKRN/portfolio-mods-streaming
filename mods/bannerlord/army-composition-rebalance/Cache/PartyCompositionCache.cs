using System;
using System.Collections.Generic;
using System.Linq;
using ArmyCompositionRebalance.Composition;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.ObjectSystem;

namespace ArmyCompositionRebalance.Cache;

internal sealed class PartyCompositionCache
{
    public static readonly PartyCompositionCache Empty = new();

    public MBGUID PartyId { get; }
    public Dictionary<TroopType, float> BaseTargetRatio { get; private set; }
    public Dictionary<TroopType, float>? CurrentRatio { get; private set; }
    public Dictionary<TroopType, float>? NeedRatio { get; private set; }
    public Dictionary<TroopType, int> Counts { get; private set; }
    public int TotalTroops { get; private set; }
    public bool IsValid { get; set; } = true;

    public PartyCompositionCache(MobileParty party, Dictionary<TroopType, float> baseTarget, Dictionary<TroopType, int> counts)
    {
        PartyId = party.Id;
        BaseTargetRatio = baseTarget;
        Counts = counts;
        TotalTroops = counts.Values.Sum();
        RecomputeRatios();
    }

    private PartyCompositionCache()
    {
        PartyId = default;
        BaseTargetRatio = new Dictionary<TroopType, float>();
        Counts = new Dictionary<TroopType, int>();
        CurrentRatio = new Dictionary<TroopType, float>();
        NeedRatio = new Dictionary<TroopType, float>();
        TotalTroops = 0;
        IsValid = false;
    }

    public void ApplyRecruit(CharacterObject recruit, int count)
    {
        var type = TroopClassifier.GetTroopType(recruit);
        Counts[type] = Counts.GetValueOrDefault(type) + count;
        TotalTroops += count;
        RecomputeRatios();
    }

    public void ApplyUpgrade(CharacterObject from, CharacterObject to, int count)
    {
        var fromType = TroopClassifier.GetTroopType(from);
        var toType = TroopClassifier.GetTroopType(to);
        Counts[fromType] = Math.Max(0, Counts.GetValueOrDefault(fromType) - count);
        Counts[toType] = Counts.GetValueOrDefault(toType) + count;
        RecomputeRatios();
    }

    public bool VerifyAgainstRoster(MobileParty party)
    {
        return party.Party.MemberRoster.TotalManCount == TotalTroops;
    }

    private void RecomputeRatios()
    {
        var total = TotalTroops;
        CurrentRatio = Counts.ToDictionary(
            pair => pair.Key,
            pair => total > 0 ? pair.Value / (float)total * 100f : 0f);

        // BaseTargetRatio and CurrentRatio are both percentages (0-100).
        var rawNeed = BaseTargetRatio.ToDictionary(
            pair => pair.Key,
            pair => Math.Max(pair.Value - CurrentRatio.GetValueOrDefault(pair.Key), 0f));

        var sumNeed = rawNeed.Values.Sum();
        NeedRatio = sumNeed > 0f
            ? rawNeed.ToDictionary(pair => pair.Key, pair => pair.Value / sumNeed * 100f)
            : rawNeed.ToDictionary(pair => pair.Key, _ => 0f);
    }
}
