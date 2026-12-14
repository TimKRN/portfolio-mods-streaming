using System.Collections.Concurrent;

namespace ArmyCompositionRebalance.Settings;

internal static class SettingsData
{
    public static readonly ConcurrentDictionary<string, CulturePreferenceOptions> CultureOptions = new();

    /// <summary>Block recruiting bandits from the prisoner roster.</summary>
    public static bool BlockBanditPrisonerRecruitment { get; set; } = true;

    /// <summary>Skip bandit occupation troops when AI recruits volunteers.</summary>
    public static bool BlockBanditTroopRecruitment { get; set; } = true;

    /// <summary>AI strongly prefers troops matching the lord's culture.</summary>
    public static bool PreferOwnCultureTroops { get; set; } = true;

    /// <summary>Off by default — writes a composition report under Documents when enabled.</summary>
    public static bool DebugFeedEnabled { get; set; } = false;

    /// <summary>
    /// Active composition template for a lord culture, or null when that bucket is disabled
    /// (no steering — same idea as mercenary clans).
    /// </summary>
    public static CulturePreferenceOptions? GetActiveOptionsForCulture(string? cultureId)
    {
        EnsureDefaults();

        var key = string.IsNullOrEmpty(cultureId) ? "others" : cultureId!;

        // Exact culture bucket (empire, vlandia, …, others).
        if (CultureOptions.TryGetValue(key, out var exact))
        {
            return exact.Enabled ? exact : null;
        }

        // Unknown / mod culture → only the "others" template, and only if enabled.
        if (CultureOptions.TryGetValue("others", out var others) && others.Enabled)
        {
            return others;
        }

        return null;
    }

    /// <summary>Legacy helper — prefers active options, else a disabled others stub.</summary>
    public static CulturePreferenceOptions GetOptionsForCulture(string? cultureId)
        => GetActiveOptionsForCulture(cultureId) ?? CultureOptions.GetOrAdd("others", _ => CreateDefaultOthers());

    public static void EnsureDefaults()
    {
        CultureOptions.GetOrAdd("others", _ => CreateDefaultOthers());
    }

    private static CulturePreferenceOptions CreateDefaultOthers()
    {
        var options = new CulturePreferenceOptions();
        CulturePresets.ApplyWarlordPercents(options, "others");
        // Off by default: only the 7 main + nord cultures are steered unless the player opts in.
        options.Enabled = false;
        return options;
    }
}
