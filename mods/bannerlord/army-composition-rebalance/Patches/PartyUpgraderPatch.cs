using System;
using System.Reflection;
using ArmyCompositionRebalance.Cache;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Library;

namespace ArmyCompositionRebalance.Patches;

internal static class PartyUpgraderPatch
{
    private static readonly Type? ArgsType =
        typeof(PartyUpgraderCampaignBehavior).GetNestedType("TroopUpgradeArgs", BindingFlags.NonPublic);

    private static readonly FieldInfo? TargetField =
        ArgsType?.GetField("Target", BindingFlags.Instance | BindingFlags.Public);

    private static readonly FieldInfo? UpgradeTargetField =
        ArgsType?.GetField("UpgradeTarget", BindingFlags.Instance | BindingFlags.Public);

    private static readonly FieldInfo? TroopCountField =
        ArgsType?.GetField("PossibleUpgradeCount", BindingFlags.Instance | BindingFlags.Public);

    public static void Postfix(PartyBase party, int rosterIndex, object upgradeArgs)
    {
        try
        {
            if (party?.MobileParty == null || upgradeArgs == null || ArgsType == null)
            {
                return;
            }

            // 1.4.x uses a readonly struct; Harmony boxes it as object.
            var boxed = upgradeArgs.GetType() == ArgsType
                ? upgradeArgs
                : Convert.ChangeType(upgradeArgs, ArgsType);

            var from = TargetField?.GetValue(boxed) as CharacterObject;
            var to = UpgradeTargetField?.GetValue(boxed) as CharacterObject;
            var count = TroopCountField != null ? (int)(TroopCountField.GetValue(boxed) ?? 0) : 0;

            if (from != null && to != null && count > 0)
            {
                PartyCompositionCacheManager.OnTroopUpgraded(party.MobileParty, from, to, count);
            }
        }
        catch (Exception ex)
        {
            InformationManager.DisplayMessage(new InformationMessage($"[ACR] UpgradeTroop patch error: {ex.Message}"));
        }
    }
}
