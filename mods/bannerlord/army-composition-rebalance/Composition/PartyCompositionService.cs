using System;
using System.Collections.Generic;
using System.Linq;
using ArmyCompositionRebalance.Cache;
using ArmyCompositionRebalance.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.MountAndBlade;

namespace ArmyCompositionRebalance.Composition;

internal static class PartyCompositionService
{
    private static readonly Dictionary<CharacterObject, float> EmptyDesire = new();

    public static Dictionary<CharacterObject, float> GetDesireForTroops(CharacterObject[] recruits, MobileParty mobileParty)
    {
        if (Campaign.Current == null || Mission.Current != null || mobileParty?.Party?.MemberRoster == null)
        {
            return EmptyDesire;
        }

        // Mercenary / minor clans, or disabled culture bucket: leave vanilla desire alone.
        if (PartyCompositionScope.ShouldSkip(mobileParty)
            || SettingsData.GetActiveOptionsForCulture(mobileParty.LeaderHero?.Culture?.StringId) == null)
        {
            return EmptyDesire;
        }

        var cache = PartyCompositionCacheManager.GetOrCompute(mobileParty);
        if (cache?.NeedRatio == null)
        {
            return EmptyDesire;
        }

        var needRatio = cache.NeedRatio;
        var leader = mobileParty.LeaderHero;
        var upgradeTrees = new Dictionary<CharacterObject, HashSet<CharacterObject>>(recruits.Length);
        foreach (var recruit in recruits)
        {
            if (recruit?.UpgradeTargets != null)
            {
                upgradeTrees[recruit] = GetAllUpgradeTargets(recruit);
            }
        }

        var desire = new Dictionary<CharacterObject, float>(recruits.Length);
        foreach (var recruit in recruits)
        {
            if (recruit == null)
            {
                continue;
            }

            var cultureMult = TroopCultureHelper.GetCultureDesireMultiplier(recruit, leader);
            if (cultureMult <= 0f)
            {
                desire[recruit] = 0f;
                continue;
            }

            var type = TroopClassifier.GetTroopType(recruit);
            if (type == TroopType.Unknown)
            {
                desire[recruit] = 0.1f * cultureMult;
                continue;
            }

            needRatio.TryGetValue(type, out var need);
            // need is 0-100 share of missing composition → score ~1..3
            var score = 1f + need / 50f;

            if (upgradeTrees.TryGetValue(recruit, out var targets))
            {
                foreach (var target in targets)
                {
                    if (target == null || target.Tier <= 0)
                    {
                        continue;
                    }

                    var targetCultureMult = TroopCultureHelper.GetCultureDesireMultiplier(target, leader);
                    if (targetCultureMult <= 0f)
                    {
                        continue;
                    }

                    var targetType = TroopClassifier.GetTroopType(target);
                    if (targetType == TroopType.Unknown || !needRatio.TryGetValue(targetType, out var targetNeed))
                    {
                        continue;
                    }

                    var tierFactor = 1f + recruit.Tier / (float)target.Tier * 0.5f;
                    score += targetNeed / 200f * tierFactor * Math.Min(targetCultureMult, 1.5f);
                }
            }

            desire[recruit] = Math.Min(score * cultureMult, 4.5f);
        }

        return desire;
    }

    public static Dictionary<TroopType, float> GetTargetRatioPercent(MobileParty party)
    {
        if (PartyCompositionScope.ShouldSkip(party))
        {
            return ZeroTargets();
        }

        var cultureId = party?.LeaderHero?.Culture?.StringId;
        if (SettingsData.GetActiveOptionsForCulture(cultureId) == null)
        {
            // Culture bucket disabled (e.g. "others" off) → no composition steering.
            return ZeroTargets();
        }

        return FinalizePercents(GetCultureTroopPriority(party));
    }

    private static Dictionary<TroopType, float> ZeroTargets() => new()
    {
        [TroopType.Infantry] = 0f,
        [TroopType.Skirmisher] = 0f,
        [TroopType.ShockInfantry] = 0f,
        [TroopType.Archer] = 0f,
        [TroopType.Cavalry] = 0f,
        [TroopType.SkirmisherCavalry] = 0f,
        [TroopType.CavalryArcher] = 0f
    };

    public static Dictionary<TroopType, int> GetCurrentPartyComposition(MobileParty party)
    {
        var result = new Dictionary<TroopType, int>();
        if (party?.Party?.MemberRoster == null)
        {
            return result;
        }

        foreach (TroopRosterElement element in party.Party.MemberRoster.GetTroopRoster())
        {
            var type = TroopClassifier.GetTroopType(element.Character);
            result[type] = result.GetValueOrDefault(type) + element.Number;
        }

        return result;
    }

    public static Dictionary<TroopType, float> GetCultureTroopPriority(MobileParty party)
    {
        var cultureId = party?.LeaderHero?.Culture?.StringId ?? "others";
        var options = SettingsData.GetOptionsForCulture(cultureId);
        return new Dictionary<TroopType, float>
        {
            [TroopType.Infantry] = options.Infantry,
            [TroopType.Skirmisher] = options.Skirmisher,
            [TroopType.ShockInfantry] = options.ShockInfantry,
            [TroopType.Archer] = options.Archer,
            [TroopType.Cavalry] = options.Cavalry,
            [TroopType.SkirmisherCavalry] = options.SkirmisherCavalry,
            [TroopType.CavalryArcher] = options.CavalryArcher
        };
    }

    private static Dictionary<TroopType, float> FinalizePercents(Dictionary<TroopType, float> weights)
    {
        var positive = weights.ToDictionary(
            pair => pair.Key,
            pair => Math.Max(pair.Value, 0f));

        var sum = positive.Values.Sum();
        if (sum <= 0f)
        {
            var equal = 100f / Math.Max(1, positive.Count);
            return positive.Keys.ToDictionary(key => key, _ => equal);
        }

        return positive.ToDictionary(pair => pair.Key, pair => pair.Value / sum * 100f);
    }

    private static HashSet<CharacterObject> GetAllUpgradeTargets(CharacterObject troop)
    {
        var result = new HashSet<CharacterObject>();
        var stack = new Stack<CharacterObject>();

        if (troop.UpgradeTargets == null)
        {
            return result;
        }

        foreach (var target in troop.UpgradeTargets)
        {
            if (target != null)
            {
                stack.Push(target);
            }
        }

        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (!result.Add(current) || current.UpgradeTargets == null)
            {
                continue;
            }

            foreach (var next in current.UpgradeTargets)
            {
                if (next != null && !result.Contains(next))
                {
                    stack.Push(next);
                }
            }
        }

        return result;
    }
}
