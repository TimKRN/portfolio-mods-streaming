using System;
using System.Collections.Generic;
using ArmyCompositionRebalance.Composition;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Library;

namespace ArmyCompositionRebalance.Models;

internal sealed class PartyTroopUpgradeDecorator : PartyTroopUpgradeModel
{
    private readonly PartyTroopUpgradeModel _previous;

    public PartyTroopUpgradeDecorator(PartyTroopUpgradeModel? previous)
    {
        _previous = previous ?? new DefaultPartyTroopUpgradeModel();
    }

    public override bool CanPartyUpgradeTroopToTarget(PartyBase party, CharacterObject character, CharacterObject target)
        => _previous.CanPartyUpgradeTroopToTarget(party, character, target);

    public override bool DoesPartyHaveRequiredItemsForUpgrade(PartyBase party, CharacterObject upgradeTarget)
        => _previous.DoesPartyHaveRequiredItemsForUpgrade(party, upgradeTarget);

    public override bool DoesPartyHaveRequiredPerksForUpgrade(PartyBase party, CharacterObject character, CharacterObject upgradeTarget, out PerkObject requiredPerk)
        => _previous.DoesPartyHaveRequiredPerksForUpgrade(party, character, upgradeTarget, out requiredPerk);

    public override ExplainedNumber GetGoldCostForUpgrade(PartyBase party, CharacterObject characterObject, CharacterObject upgradeTarget)
        => _previous.GetGoldCostForUpgrade(party, characterObject, upgradeTarget);

    public override int GetSkillXpFromUpgradingTroops(PartyBase party, CharacterObject troop, int numberOfTroops)
        => _previous.GetSkillXpFromUpgradingTroops(party, troop, numberOfTroops);

    public override int GetXpCostForUpgrade(PartyBase party, CharacterObject characterObject, CharacterObject upgradeTarget)
        => _previous.GetXpCostForUpgrade(party, characterObject, upgradeTarget);

    public override bool IsTroopUpgradeable(PartyBase party, CharacterObject character)
        => _previous.IsTroopUpgradeable(party, character);

    public override float GetUpgradeChanceForTroopUpgrade(PartyBase party, CharacterObject troop, int upgradeTargetIndex)
    {
        if (party?.MobileParty == null || troop?.UpgradeTargets == null
            || upgradeTargetIndex < 0 || upgradeTargetIndex >= troop.UpgradeTargets.Length)
        {
            return _previous.GetUpgradeChanceForTroopUpgrade(party, troop, upgradeTargetIndex);
        }

        try
        {
            var target = troop.UpgradeTargets[upgradeTargetIndex];
            if (target == null)
            {
                return 1f;
            }

            var candidates = new List<CharacterObject>();
            foreach (var upgradeTarget in troop.UpgradeTargets)
            {
                if (upgradeTarget != null)
                {
                    candidates.Add(upgradeTarget);
                }
            }

            if (candidates.Count == 0)
            {
                return 1f;
            }

            var desire = PartyCompositionService.GetDesireForTroops(candidates.ToArray(), party.MobileParty);
            if (desire.TryGetValue(target, out var value))
            {
                return Math.Max(value, 0.1f);
            }

            return 1f;
        }
        catch (Exception ex)
        {
            InformationManager.DisplayMessage(new InformationMessage(
                $"[ACR] Upgrade chance error on {party.Name}: {ex.Message} — using default."));
            return _previous.GetUpgradeChanceForTroopUpgrade(party, troop, upgradeTargetIndex);
        }
    }
}
