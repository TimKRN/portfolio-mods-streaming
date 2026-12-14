using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using ArmyCompositionRebalance.Cache;
using ArmyCompositionRebalance.Composition;
using ArmyCompositionRebalance.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Library;

namespace ArmyCompositionRebalance.Debug;

internal static class DebugHelper
{
    private static readonly string[] TrackedCultures =
    {
        "empire", "vlandia", "battania", "sturgia", "nord", "aserai", "khuzait", "others"
    };

    private static readonly HashSet<string> KnownCultures = new(StringComparer.OrdinalIgnoreCase)
    {
        "empire", "vlandia", "battania", "sturgia", "nord", "aserai", "khuzait"
    };

    private static readonly Dictionary<string, MobileParty?> TrackedByCulture = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Random Rng = new();
    private static int _hoursSinceReport;
    private const int ReportIntervalHours = 48;

    private static string ReportDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "Mount and Blade II Bannerlord",
        "Configs",
        "ArmyCompositionRebalance");

    private static string ReportPath => Path.Combine(ReportDirectory, "debug_composition_report.txt");

    private static void EnsureReportDirectory()
    {
        Directory.CreateDirectory(ReportDirectory);
        try
        {
            if (File.Exists(ReportPath))
            {
                return;
            }

            var legacy = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "Mount and Blade II Bannerlord",
                "Configs",
                "RealisticPartyCompositionReforged",
                "debug_composition_report.txt");
            if (File.Exists(legacy))
            {
                File.Copy(legacy, ReportPath, overwrite: false);
            }
        }
        catch
        {
            // ignore
        }
    }

    public static void SetEnabled(bool enabled)
    {
        if (enabled && Campaign.Current == null)
        {
            SettingsData.DebugFeedEnabled = false;
            InformationManager.DisplayMessage(new InformationMessage(
                Localization.L.T(
                    "ACR_DebugFeedCampaignOnly",
                    "[ACR] Debug feed can only be enabled during a campaign."),
                Colors.Yellow));
            return;
        }

        if (SettingsData.DebugFeedEnabled == enabled)
        {
            return;
        }

        SettingsData.DebugFeedEnabled = enabled;
        if (enabled)
        {
            CampaignEvents.HourlyTickEvent.ClearListeners(typeof(DebugHelper));
            CampaignEvents.HourlyTickEvent.AddNonSerializedListener(typeof(DebugHelper), OnHourlyTick);
            _hoursSinceReport = 0;
            ReselectParties();
            WriteReport(isInitial: true);
            InformationManager.DisplayMessage(new InformationMessage(
                $"[ACR DEBUG] Report every {ReportIntervalHours}h → {ReportPath}",
                Colors.Green));
        }
        else
        {
            TrackedByCulture.Clear();
            _hoursSinceReport = 0;
            CampaignEvents.HourlyTickEvent.ClearListeners(typeof(DebugHelper));
            InformationManager.DisplayMessage(new InformationMessage("[ACR DEBUG] Disabled"));
        }
    }

    private static void OnHourlyTick()
    {
        if (!SettingsData.DebugFeedEnabled)
        {
            return;
        }

        _hoursSinceReport++;
        if (_hoursSinceReport < ReportIntervalHours)
        {
            return;
        }

        _hoursSinceReport = 0;
        EnsureTrackedPartiesAlive();
        WriteReport(isInitial: false);
    }

    private static void ReselectParties()
    {
        TrackedByCulture.Clear();
        foreach (var cultureId in TrackedCultures)
        {
            TrackedByCulture[cultureId] = PickRandomAiPartyForCulture(cultureId);
        }
    }

    private static void EnsureTrackedPartiesAlive()
    {
        foreach (var cultureId in TrackedCultures)
        {
            if (!TrackedByCulture.TryGetValue(cultureId, out var party) || !IsUsable(party))
            {
                TrackedByCulture[cultureId] = PickRandomAiPartyForCulture(cultureId);
            }
        }
    }

    private static bool IsUsable(MobileParty? party)
        => party != null
           && party.IsActive
           && party.LeaderHero != null
           && party.MemberRoster.TotalManCount > 0;

    private static MobileParty? PickRandomAiPartyForCulture(string cultureBucket)
    {
        var candidates = MobileParty.All
            .Where(p => IsUsable(p)
                        && p != MobileParty.MainParty
                        && !PartyCompositionScope.ShouldSkip(p) // skip merc / minor-faction clans
                        && CultureBucket(p!) == cultureBucket)
            .ToList();

        if (candidates.Count == 0)
        {
            return null;
        }

        return candidates[Rng.Next(candidates.Count)];
    }

    private static string CultureBucket(MobileParty party)
    {
        var id = party.LeaderHero?.Culture?.StringId;
        if (string.IsNullOrEmpty(id) || !KnownCultures.Contains(id!))
        {
            return "others";
        }

        return id!;
    }

    private static void WriteReport(bool isInitial)
    {
        try
        {
            EnsureReportDirectory();
            var sb = new StringBuilder();
            var now = CampaignTime.Now;
            sb.AppendLine("=== ACR composition debug report ===");
            sb.AppendLine($"In-game time : {now}");
            sb.AppendLine($"Written     : {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"Interval    : every {ReportIntervalHours} campaign hours");
            sb.AppendLine($"Trigger     : {(isInitial ? "debug feed enabled" : "scheduled refresh")}");
            sb.AppendLine();

            foreach (var cultureId in TrackedCultures)
            {
                TrackedByCulture.TryGetValue(cultureId, out var party);
                sb.AppendLine($"--- {cultureId.ToUpperInvariant()} ---");
                if (!IsUsable(party))
                {
                    sb.AppendLine("  (no AI party found for this culture)");
                    sb.AppendLine();
                    continue;
                }

                AppendPartyBlock(sb, party!);
                sb.AppendLine();
            }

            File.WriteAllText(ReportPath, sb.ToString());
            InformationManager.DisplayMessage(new InformationMessage(
                $"[ACR DEBUG] Report updated ({ReportPath})",
                Colors.Cyan));
        }
        catch (Exception ex)
        {
            InformationManager.DisplayMessage(new InformationMessage(
                $"[ACR DEBUG] Failed to write report: {ex.Message}",
                Colors.Red));
        }
    }

    private static void AppendPartyBlock(StringBuilder sb, MobileParty party)
    {
        var current = PartyCompositionService.GetCurrentPartyComposition(party);
        var target = PartyCompositionService.GetTargetRatioPercent(party);
        var cache = PartyCompositionCacheManager.GetOrCompute(party);
        var total = party.MemberRoster.TotalManCount;
        var leader = party.LeaderHero;
        var clan = leader?.Clan?.Name?.ToString() ?? "?";
        var culture = leader?.Culture?.StringId ?? "?";

        sb.AppendLine($"  Party   : {party.Name}");
        sb.AppendLine($"  Leader  : {leader?.Name} | Clan: {clan} | Culture: {culture}");
        sb.AppendLine($"  Size    : {total}");
        sb.AppendLine($"  {"Type",-20} {"Count",6} {"Now%",7} {"Target%",8} {"Need%",7}");

        foreach (TroopRole type in Enum.GetValues(typeof(TroopRole)))
        {
            if (type == TroopRole.Unknown)
            {
                continue;
            }

            var count = current.GetValueOrDefault(type);
            var pct = total > 0 ? count * 100f / total : 0f;
            var tgt = target.GetValueOrDefault(type);
            var need = cache.NeedRatio?.GetValueOrDefault(type) ?? 0f;
            sb.AppendLine($"  {type,-20} {count,6} {pct,6:0.0}% {tgt,7:0.0}% {need,6:0.0}%");
        }
    }
}
