using System;
using System.Collections.Generic;
using MCM.Abstractions.FluentBuilder;
using MCM.Common;
using ArmyCompositionRebalance.Composition;
using ArmyCompositionRebalance.Debug;
using ArmyCompositionRebalance.Localization;
using ArmyCompositionRebalance.UI;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

namespace ArmyCompositionRebalance.Settings;

internal static class ModSettingsBuilder
{
    private static Action _openClassification = ClassificationUi.TryOpen;
    private static Action _openCompositionEditor = CompositionEditorUi.TryOpen;
    private static bool _mcmRedistributing;

    // "nord" = War Sails / NavalDLC faction (separate from Sturgia).
    private static readonly (string Id, string NameId, string NameFallback)[] DefaultCultures =
    {
        ("vlandia", "ACR_Culture_Vlandia", "Vlandia"),
        ("battania", "ACR_Culture_Battania", "Battania"),
        ("sturgia", "ACR_Culture_Sturgia", "Sturgia"),
        ("nord", "ACR_Culture_Nord", "Nord"),
        ("aserai", "ACR_Culture_Aserai", "Aserai"),
        ("khuzait", "ACR_Culture_Khuzait", "Khuzait"),
        ("empire", "ACR_Culture_Empire", "Empire"),
        ("others", "ACR_Culture_Others", "Other Cultures")
    };

    public static ISettingsBuilder Create()
    {
        SettingsData.EnsureDefaults();
        SeedDefaultPercents();

        // Fluent MCM does not resolve {=id} itself. Resolve with L.T at build time;
        // SubModule re-registers when BannerlordConfig.Language changes.
        var builder = BaseSettingsBuilder
            .Create("ArmyCompositionRebalance_Settings_v1", L.T("ACR_ModName", "Army Composition Rebalance"))
            .SetFormat("json2")
            .SetFolderName("ArmyCompositionRebalance");

        builder.CreateGroup(L.T("ACR_Group_General", "General"), group =>
        {
            group.SetGroupOrder(0);

            group.AddBool(
                "prefer_own_culture",
                L.T("ACR_PreferOwnCulture", "Prefer Own Culture Troops"),
                new ProxyRef<bool>(() => SettingsData.PreferOwnCultureTroops, v => SettingsData.PreferOwnCultureTroops = v),
                pb =>
                {
                    pb.SetHintText(L.T("ACR_PreferOwnCultureHint", "AI lords strongly prefer recruits/upgrades from their own culture."));
                    pb.SetOrder(0);
                });

            group.AddBool(
                "block_bandit_prisoners",
                L.T("ACR_BlockBanditPrisoners", "Block Bandit Prisoner Recruitment"),
                new ProxyRef<bool>(() => SettingsData.BlockBanditPrisonerRecruitment, v => SettingsData.BlockBanditPrisonerRecruitment = v),
                pb =>
                {
                    pb.SetHintText(L.T("ACR_BlockBanditPrisonersHint", "Bandit prisoners cannot be recruited into parties."));
                    pb.SetOrder(1);
                });

            group.AddBool(
                "block_bandit_troops",
                L.T("ACR_BlockBanditTroops", "Block Bandit Troop Recruitment"),
                new ProxyRef<bool>(() => SettingsData.BlockBanditTroopRecruitment, v => SettingsData.BlockBanditTroopRecruitment = v),
                pb =>
                {
                    pb.SetHintText(L.T("ACR_BlockBanditTroopsHint", "AI will not recruit bandit-occupation / bandit-culture volunteers."));
                    pb.SetOrder(2);
                });

            group.AddBool(
                "debug_feed_enabled",
                L.T("ACR_DebugFeed", "Enable Debug Feed"),
                new ProxyRef<bool>(() => SettingsData.DebugFeedEnabled, SetDebugFeedFromMcm),
                pb =>
                {
                    pb.SetHintText(L.T(
                        "ACR_DebugFeedHint",
                        "Campaign only. Tracks one random AI party per culture and writes Documents/.../ArmyCompositionRebalance/debug_composition_report.txt every 48 in-game hours."));
                    pb.SetOrder(3);
                });

            group.AddButton(
                "open_composition_editor",
                L.T("ACR_OpenCompositionEditor", "Army Composition Editor"),
                new ProxyRef<Action>(() => _openCompositionEditor, v => { if (v != null) _openCompositionEditor = v; }),
                L.T("ACR_OpenCompositionEditorBtn", "Open"),
                pb =>
                {
                    pb.SetHintText(L.T(
                        "ACR_OpenCompositionEditorHint",
                        "Custom-Battle style % bars with locks and live redistribution to 100%. Closes Options first."));
                    pb.SetOrder(4);
                });

            group.AddButton(
                "open_classification",
                L.T("ACR_OpenClassification", "Troop Classification Menu"),
                new ProxyRef<Action>(() => _openClassification, v => { if (v != null) _openClassification = v; }),
                L.T("ACR_OpenClassificationBtn", "Open"),
                pb =>
                {
                    pb.SetHintText(L.T(
                        "ACR_OpenClassificationHint",
                        "Opens the troop classification picker (closes Options first). Full portraits/weapons need an active campaign."));
                    pb.SetOrder(5);
                });
        });

        var cultureOrder = 1;
        foreach (var (id, nameId, nameFallback) in DefaultCultures)
        {
            var displayName = L.T(nameId, nameFallback);
            BuildCultureGroup(builder, id, displayName, cultureOrder++);
        }

        return builder;
    }

    private static void SetDebugFeedFromMcm(bool enabled)
    {
        if (enabled && Campaign.Current == null)
        {
            SettingsData.DebugFeedEnabled = false;
            InformationManager.DisplayMessage(new InformationMessage(
                L.T("ACR_DebugFeedCampaignOnly", "[ACR] Debug feed can only be enabled during a campaign."),
                Colors.Yellow));
            return;
        }

        DebugHelper.SetEnabled(enabled);
    }

    private static void SeedDefaultPercents()
    {
        foreach (var (id, _, _) in DefaultCultures)
        {
            var options = SettingsData.CultureOptions.GetOrAdd(id, _ => new CulturePreferenceOptions());
            if (Math.Abs(options.Infantry - 10f) < 0.01f
                && Math.Abs(options.Archer - 10f) < 0.01f
                && Math.Abs(options.Cavalry - 10f) < 0.01f)
            {
                CulturePresets.ApplyDefaultPercents(options, id);
            }

            // "Other cultures" stays off unless the player explicitly enables it.
            if (id == "others")
            {
                options.Enabled = false;
            }
        }
    }

    private static void BuildCultureGroup(ISettingsBuilder builder, string cultureId, string displayName, int groupOrder)
    {
        var options = SettingsData.CultureOptions.GetOrAdd(cultureId, _ => new CulturePreferenceOptions());

        builder.CreateGroup(displayName, group =>
        {
            group.SetGroupOrder(groupOrder);

            group.AddBool(
                $"{cultureId}_enabled",
                L.T("ACR_Enable", "Enable"),
                new ProxyRef<bool>(() => options.Enabled, v => options.Enabled = v),
                pb =>
                {
                    pb.SetHintText(L.T("ACR_EnableHint", "Enable composition targets for this culture."));
                    pb.SetOrder(0);
                });

            // Keep ProxyRef instances so sibling sliders can raise PropertyChanged after redistribute.
            var percentRefs = new List<ProxyRef<int>>();

            var order = 1;
            foreach (var (prop, labelId, labelFallback) in CulturePresets.TroopProps)
            {
                if (!Enum.TryParse(prop, out TroopRole troopType))
                {
                    continue;
                }

                var label = L.T(labelId, labelFallback);
                var propertyOrder = order++;
                var capturedType = troopType;
                var proxy = new ProxyRef<int>(
                    () => (int)Math.Round(options.GetWeight(capturedType)),
                    v => SetCulturePercentFromMcm(options, capturedType, v, percentRefs));
                percentRefs.Add(proxy);

                group.AddInteger(
                    $"{cultureId}_{prop}_Pct",
                    label,
                    0,
                    100,
                    proxy,
                    pb =>
                    {
                        pb.SetHintText(L.T(
                            "ACR_TroopPctHint",
                            "Target share of the lord's party. Changing a value redistributes the others to keep 100%. For locks, use the Composition Editor."));
                        pb.SetOrder(propertyOrder);
                    });
            }
        });
    }

    private static void SetCulturePercentFromMcm(
        CulturePreferenceOptions options,
        TroopType changed,
        int value,
        List<ProxyRef<int>> culturePercentRefs)
    {
        if (_mcmRedistributing)
        {
            options.SetWeight(changed, value);
            return;
        }

        _mcmRedistributing = true;
        try
        {
            // No locks in MCM: all other roles redistribute to keep 100%.
            CompositionPercentAllocator.SetPercent(options, new Dictionary<TroopType, bool>(), changed, value);

            // MCM only refreshes the slider that was dragged. Re-assign Value on every
            // culture ProxyRef so PropertyChanged fires and sibling UI catches up.
            foreach (var proxy in culturePercentRefs)
            {
                proxy.Value = proxy.Value;
            }
        }
        finally
        {
            _mcmRedistributing = false;
        }
    }
}
