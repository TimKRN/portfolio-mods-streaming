using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;

namespace ArmyCompositionRebalance.Cache;

internal sealed class CacheVerificationBehavior : CampaignBehaviorBase
{
    private static bool _initialized;

    public override void RegisterEvents()
    {
        CampaignEvents.DailyTickPartyEvent.AddNonSerializedListener(this, OnDailyTickParty);
        CampaignEvents.MobilePartyCreated.AddNonSerializedListener(this, OnPartyCreated);
        CampaignEvents.MobilePartyDestroyed.AddNonSerializedListener(this, OnPartyDestroyed);
        CampaignEvents.ArmyCreated.AddNonSerializedListener(this, OnArmyCreated);
        CampaignEvents.ArmyDispersed.AddNonSerializedListener(this, OnArmyDispersed);
        CampaignEvents.PartyRemovedFromArmyEvent.AddNonSerializedListener(this, OnPartyLeftArmy);
    }

    public override void SyncData(IDataStore dataStore)
    {
    }

    private static void OnDailyTickParty(MobileParty party)
    {
        if (party?.LeaderHero == null || party == MobileParty.MainParty)
        {
            return;
        }

        if (!_initialized)
        {
            foreach (var existing in MobileParty.All)
            {
                if (existing.LeaderHero != null)
                {
                    PartyCompositionCacheManager.ValidateCache(existing);
                }
            }

            _initialized = true;
        }

        if (!PartyCompositionCacheManager.PartyIsInArmy(party))
        {
            PartyCompositionCacheManager.ValidateCache(party);
        }
    }

    private static void OnPartyCreated(MobileParty party)
    {
        if (party?.LeaderHero != null)
        {
            PartyCompositionCacheManager.ValidateCache(party);
        }
    }

    private static void OnPartyDestroyed(MobileParty destroyedParty, PartyBase destroyerParty)
    {
        PartyCompositionCacheManager.Remove(destroyedParty);
    }

    private static void OnArmyCreated(Army army)
    {
        if (army?.Parties == null)
        {
            return;
        }

        foreach (var party in army.Parties)
        {
            if (party.IsMainParty)
            {
                break;
            }

            PartyCompositionCacheManager.MarkPartyInArmy(party);
        }
    }

    private static void OnArmyDispersed(Army army, Army.ArmyDispersionReason reason, bool isPlayersArmy)
    {
        if (army?.Parties == null)
        {
            return;
        }

        foreach (var party in army.Parties)
        {
            if (party.IsMainParty)
            {
                break;
            }

            PartyCompositionCacheManager.RemoveMarkedPartyInArmy(party);
        }
    }

    private static void OnPartyLeftArmy(MobileParty party)
    {
        if (!party.IsMainParty)
        {
            PartyCompositionCacheManager.RemoveMarkedPartyInArmy(party);
        }
    }

    public static void ResetInitializedFlag()
    {
        _initialized = false;
    }
}
