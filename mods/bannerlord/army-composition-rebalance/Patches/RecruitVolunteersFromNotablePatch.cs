using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib.BUTR.Extensions;
using ArmyCompositionRebalance.Cache;
using ArmyCompositionRebalance.Composition;
using ArmyCompositionRebalance.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace ArmyCompositionRebalance.Patches;

internal static class RecruitVolunteersFromNotablePatch
{
    private delegate void RecruitDelegate(
        RecruitmentCampaignBehavior instance,
        MobileParty side1Party,
        CharacterObject subject,
        Hero individual,
        int bitCode);

    private static readonly RecruitDelegate? GetRecruitVolunteerFromIndividual =
        AccessTools2.GetDelegate<RecruitDelegate>(typeof(RecruitmentCampaignBehavior), "GetRecruitVolunteerFromIndividual");

    private const int IgnoredRelationship = -101;

    public static bool Prefix(RecruitmentCampaignBehavior __instance, MobileParty mobileParty, Settlement settlement)
    {
        if (Mission.Current != null || Campaign.Current == null)
        {
            return true;
        }

        if (mobileParty == null || mobileParty == MobileParty.MainParty || mobileParty.LeaderHero == Hero.MainHero)
        {
            return true;
        }

        // Mercenary / minor-faction clans, or disabled culture bucket → vanilla recruitment.
        if (PartyCompositionScope.ShouldSkip(mobileParty)
            || SettingsData.GetActiveOptionsForCulture(mobileParty.LeaderHero?.Culture?.StringId) == null)
        {
            return true;
        }

        try
        {
            var fillRatio = (mobileParty.Party.NumberOfAllMembers + 0.5f) / mobileParty.Party.PartySizeLimit;
            if (fillRatio > 1f)
            {
                return true;
            }

            var desireCache = new Dictionary<string, Dictionary<CharacterObject, float>>();
            foreach (var notable in settlement.Notables)
            {
                if (!notable.IsAlive || !notable.CanHaveRecruits)
                {
                    continue;
                }

                var firstRecruitIndex = Array.FindIndex(notable.VolunteerTypes, v => v != null);
                if (firstRecruitIndex < 0)
                {
                    continue;
                }

                var volunteerCount = notable.VolunteerTypes.Length;
                var startIndex = MBRandom.RandomInt(volunteerCount);
                var maxIndex = Campaign.Current.Models.VolunteerModel.MaximumIndexHeroCanRecruitFromHero(
                    mobileParty.IsGarrison ? mobileParty.Party.Owner : mobileParty.LeaderHero,
                    notable,
                    IgnoredRelationship);
                maxIndex = Math.Min(maxIndex, volunteerCount - 1);
                if (firstRecruitIndex > maxIndex)
                {
                    continue;
                }

                var available = new List<CharacterObject>();
                foreach (var volunteer in notable.VolunteerTypes)
                {
                    if (volunteer != null)
                    {
                        available.Add(volunteer);
                    }
                }

                Dictionary<CharacterObject, float>? desire = null;
                if (available.Count > 0)
                {
                    var keyBuilder = new StringBuilder();
                    for (var i = 0; i < available.Count; i++)
                    {
                        if (i > 0)
                        {
                            keyBuilder.Append('|');
                        }

                        keyBuilder.Append(available[i].StringId);
                    }

                    var key = keyBuilder.ToString();
                    if (!desireCache.TryGetValue(key, out desire))
                    {
                        desire = PartyCompositionService.GetDesireForTroops(available.ToArray(), mobileParty);
                        desireCache[key] = desire;
                    }
                }

                for (var offset = 0; offset < volunteerCount; offset++)
                {
                    var index = (startIndex + offset) % volunteerCount;
                    if (index >= maxIndex)
                    {
                        break;
                    }

                    var candidate = notable.VolunteerTypes[index];
                    if (candidate == null || !IsAllowedRecruit(candidate, mobileParty, desire))
                    {
                        continue;
                    }

                    var wealthRolls = mobileParty.LeaderHero != null
                        ? (int)System.Math.Sqrt(mobileParty.PartyTradeGold / 10000f)
                        : 0;
                    var roll = MBRandom.RandomFloat;
                    for (var i = 0; i < wealthRolls; i++)
                    {
                        roll = Math.Max(roll, MBRandom.RandomFloat);
                    }

                    if (mobileParty.Army != null)
                    {
                        var armyFactor = mobileParty.Army.LeaderParty == mobileParty ? 0.5f : 0.67f;
                        roll = TaleWorlds.Library.MathF.Pow(roll, armyFactor);
                    }

                    if (desire != null && desire.TryGetValue(candidate, out var desireValue))
                    {
                        roll *= 1f + 0.7f * (Math.Max(desireValue, 0.01f) - 1f);
                    }

                    var occupancy = (float)mobileParty.Party.NumberOfAllMembers / mobileParty.Party.PartySizeLimit;
                    if (roll > occupancy - 0.1f && CanAffordRecruit(mobileParty, candidate))
                    {
                        Recruit(mobileParty, notable, candidate, index, __instance);
                        return false;
                    }
                }

                // Fallback: respect filters, pick the allowed volunteer with highest desire.
                var bestIndex = -1;
                var bestDesire = float.MinValue;
                for (var index = maxIndex; index >= 0; index--)
                {
                    var fallback = notable.VolunteerTypes[index];
                    if (fallback == null || !IsAllowedRecruit(fallback, mobileParty, desire) || !CanAffordRecruit(mobileParty, fallback))
                    {
                        continue;
                    }

                    var value = 0f;
                    desire?.TryGetValue(fallback, out value);
                    if (value >= bestDesire)
                    {
                        bestDesire = value;
                        bestIndex = index;
                    }
                }

                if (bestIndex >= 0)
                {
                    var chosen = notable.VolunteerTypes[bestIndex];
                    Recruit(mobileParty, notable, chosen, bestIndex, __instance);
                    return false;
                }
            }

            return true;
        }
        catch (Exception ex)
        {
            InformationManager.DisplayMessage(new InformationMessage($"[ACR] Recruit patch error: {ex.Message}"));
            return true;
        }
    }

    private static void Recruit(
        MobileParty party,
        Hero notable,
        CharacterObject troop,
        int index,
        RecruitmentCampaignBehavior behavior)
    {
        if (GetRecruitVolunteerFromIndividual != null)
        {
            GetRecruitVolunteerFromIndividual(behavior, party, troop, notable, index);
        }
        else
        {
            InformationManager.DisplayMessage(new InformationMessage("[ACR] Recruit delegate binding failed"));
        }

        PartyCompositionCacheManager.OnRecruitAdded(party, troop, 1);
    }

    private static bool IsAllowedRecruit(
        CharacterObject candidate,
        MobileParty party,
        Dictionary<CharacterObject, float>? desire)
    {
        if (TroopCultureHelper.IsBanditTroop(candidate) && SettingsData.BlockBanditTroopRecruitment)
        {
            return false;
        }

        if (desire != null && desire.TryGetValue(candidate, out var value) && value <= 0f)
        {
            return false;
        }

        // If prefer-own-culture is on and we have any same-culture option in desire map, skip foreign when desire is very low.
        if (SettingsData.PreferOwnCultureTroops
            && party.LeaderHero != null
            && !TroopCultureHelper.IsOwnCulture(candidate, party.LeaderHero)
            && desire != null
            && desire.Any(pair => pair.Value > 0f && TroopCultureHelper.IsOwnCulture(pair.Key, party.LeaderHero)))
        {
            // Still allow foreign if nothing better — handled by desire weights; only hard-block when own-culture exists AND foreign desire is tiny.
            if (desire.TryGetValue(candidate, out var foreignDesire) && foreignDesire < 0.5f)
            {
                return false;
            }
        }

        return true;
    }

    private static bool CanAffordRecruit(MobileParty party, CharacterObject candidate)
    {
        var cost = Campaign.Current.Models.PartyWageModel
            .GetTroopRecruitmentCost(candidate, party.LeaderHero, false)
            .RoundedResultNumber;
        return party.PartyTradeGold > cost && party.GetAvailableWageBudget() > 0;
    }
}


