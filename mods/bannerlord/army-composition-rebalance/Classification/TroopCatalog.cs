using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TroopType = ArmyCompositionRebalance.Composition.TroopType;

namespace ArmyCompositionRebalance.Classification;

internal static class TroopCatalog
{
    public static readonly string[] CultureIds =
    {
        "empire", "vlandia", "battania", "sturgia", "nord", "aserai", "khuzait", "others"
    };

    private static readonly HashSet<string> KnownCultures = new(StringComparer.OrdinalIgnoreCase)
    {
        "empire", "vlandia", "battania", "sturgia", "nord", "aserai", "khuzait"
    };

    private static readonly string[] RelativeXmlPaths =
    {
        @"Modules\SandBoxCore\ModuleData\spnpccharacters.xml",
        @"Modules\NavalDLC\ModuleData\naval_characters.xml",
        @"Modules\NavalDLC\ModuleData\naval_special_characters.xml",
        @"Modules\SandBox\ModuleData\spspecialcharacters.xml"
    };

    public static readonly TroopType[] ClassifiableTypes =
    {
        TroopType.Infantry,
        TroopType.ShockInfantry,
        TroopType.Skirmisher,
        TroopType.Archer,
        TroopType.Cavalry,
        TroopType.SkirmisherCavalry,
        TroopType.CavalryArcher,
        TroopType.Unknown // Unclassified — last in menu
    };

    private static List<TroopEntry>? _all;
    private static Dictionary<string, List<TroopEntry>>? _byCulture;
    private static Dictionary<string, CharacterObject>? _campaignById;

    public static void EnsureLoaded()
    {
        if (_all != null)
        {
            return;
        }

        var list = new List<TroopEntry>(512);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var root = GetGameRoot();

        foreach (var relative in RelativeXmlPaths)
        {
            var path = Path.Combine(root, relative);
            if (!File.Exists(path))
            {
                continue;
            }

            try
            {
                ParseFile(path, list, seen);
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    $"[ACR] Troop XML parse failed ({Path.GetFileName(path)}): {ex.Message}",
                    Colors.Red));
            }
        }

        // Prefer live campaign objects when available (modded troops, accurate names).
        TryMergeCampaignTroops(list, seen);

        _all = list
            .OrderBy(t => t.CultureBucket)
            .ThenBy(t => t.Tier)
            .ThenBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        _byCulture = CultureIds.ToDictionary(
            id => id,
            id => _all.Where(t => t.CultureBucket == id).ToList(),
            StringComparer.OrdinalIgnoreCase);
    }

    public static void InvalidateCampaignCache()
    {
        _campaignById = null;
    }

    /// <summary>Force rebuild (e.g. after campaign start so live troops merge in).</summary>
    public static void Reset()
    {
        _all = null;
        _byCulture = null;
        _campaignById = null;
        CharacterResolver.Invalidate();
    }

    public static IReadOnlyList<TroopEntry> GetTroopsForCulture(string cultureId)
    {
        EnsureLoaded();
        if (_byCulture != null && _byCulture.TryGetValue(cultureId, out var list))
        {
            return list;
        }

        return Array.Empty<TroopEntry>();
    }

    public static int CountForClass(string cultureId, TroopType type)
    {
        var count = 0;
        foreach (var troop in GetTroopsForCulture(cultureId))
        {
            if (GetUiEffectiveType(troop) == type)
            {
                count++;
            }
        }

        return count;
    }

    public static TroopType GetUiEffectiveType(TroopEntry troop)
    {
        // Unknown override is intentional Unclassified — keep it, do not fall back to auto.
        if (TroopClassificationStore.TryGetOverride(troop.StringId, out var overridden))
        {
            return overridden;
        }

        return GetAutoType(troop);
    }

    public static TroopType GetAutoType(TroopEntry troop)
    {
        var character = FindCampaignCharacter(troop.StringId);
        if (character != null)
        {
            return Composition.TroopClassifier.GetAutoTroopType(character);
        }

        // Main-menu fallback from XML equipment + default_group.
        return troop.XmlAutoType;
    }

    public static CharacterObject? FindCampaignCharacter(string stringId)
    {
        if (Campaign.Current == null)
        {
            return null;
        }

        _campaignById ??= BuildCampaignIndex();
        return _campaignById.TryGetValue(stringId, out var c) ? c : null;
    }

    private static Dictionary<string, CharacterObject> BuildCampaignIndex()
    {
        var map = new Dictionary<string, CharacterObject>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var troop in CharacterObject.All)
            {
                if (troop == null || string.IsNullOrEmpty(troop.StringId))
                {
                    continue;
                }

                map[troop.StringId] = troop;
            }
        }
        catch
        {
            // CharacterObject.All unavailable outside campaign.
        }

        return map;
    }

    private static void TryMergeCampaignTroops(List<TroopEntry> list, HashSet<string> seen)
    {
        if (Campaign.Current == null)
        {
            return;
        }

        try
        {
            foreach (var troop in CharacterObject.All)
            {
                if (troop == null || troop.IsHero || troop.IsObsolete)
                {
                    continue;
                }

                if (troop.StringId.StartsWith("tournament_template_", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (troop.Occupation is not (Occupation.Soldier or Occupation.Mercenary))
                {
                    continue;
                }

                if (!seen.Add(troop.StringId))
                {
                    continue;
                }

                var culture = troop.Culture?.StringId;
                var bucket = string.IsNullOrEmpty(culture) || !KnownCultures.Contains(culture!)
                    ? "others"
                    : culture!;
                var group = troop.IsMounted
                    ? "Cavalry"
                    : troop.IsRanged
                        ? "Ranged"
                        : "Infantry";
                var auto = Composition.TroopClassifier.GetAutoTroopType(troop);
                list.Add(new TroopEntry(
                    troop.StringId,
                    troop.Name?.ToString() ?? troop.StringId,
                    bucket,
                    troop.Tier,
                    group,
                    auto));
            }
        }
        catch
        {
            // ignore
        }
    }

    private static void ParseFile(string path, List<TroopEntry> list, HashSet<string> seen)
    {
        var doc = XDocument.Load(path, LoadOptions.None);
        foreach (var node in doc.Descendants("NPCCharacter"))
        {
            var id = (string?)node.Attribute("id");
            if (string.IsNullOrEmpty(id) || !seen.Add(id!))
            {
                continue;
            }

            if (id!.StartsWith("tournament_template_", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var occupation = (string?)node.Attribute("occupation");
            if (!string.IsNullOrEmpty(occupation)
                && !occupation.Equals("Soldier", StringComparison.OrdinalIgnoreCase)
                && !occupation.Equals("Mercenary", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // Skip explicit non-soldier when occupation missing but is_hero-like flags present.
            if (string.Equals((string?)node.Attribute("is_hero"), "true", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var cultureRaw = (string?)node.Attribute("culture") ?? string.Empty;
            var cultureId = cultureRaw.StartsWith("Culture.", StringComparison.OrdinalIgnoreCase)
                ? cultureRaw.Substring("Culture.".Length)
                : cultureRaw;
            if (string.IsNullOrEmpty(cultureId))
            {
                continue;
            }

            // If occupation is missing, still keep culture troops that look like tree units
            // (have default_group). Skip wanderers without occupation.
            var defaultGroup = (string?)node.Attribute("default_group") ?? string.Empty;
            if (string.IsNullOrEmpty(occupation) && string.IsNullOrEmpty(defaultGroup))
            {
                continue;
            }

            if (string.IsNullOrEmpty(occupation)
                && !defaultGroup.Equals("Infantry", StringComparison.OrdinalIgnoreCase)
                && !defaultGroup.Equals("Ranged", StringComparison.OrdinalIgnoreCase)
                && !defaultGroup.Equals("Cavalry", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var bucket = KnownCultures.Contains(cultureId) ? cultureId : "others";
            var nameAttr = (string?)node.Attribute("name") ?? id;
            var name = StripTextId(nameAttr);
            var levelAttr = (string?)node.Attribute("level");
            var tier = 1;
            if (int.TryParse(levelAttr, out var level))
            {
                tier = Math.Max(1, Math.Min(6, (level - 1) / 5 + 1));
            }

            var xmlAuto = GuessTypeFromXml(node, defaultGroup);
            list.Add(new TroopEntry(id, name, bucket, tier, defaultGroup, xmlAuto));
        }
    }

    private static TroopType GuessTypeFromXml(XElement node, string defaultGroup)
    {
        var hasThrowing = false;
        var hasTwoHanded = false;
        var hasRanged = false;

        var roster = node.Descendants("EquipmentRoster").FirstOrDefault();
        if (roster != null)
        {
            foreach (var equipment in roster.Elements("equipment"))
            {
                var itemId = ((string?)equipment.Attribute("id") ?? string.Empty).ToLowerInvariant();
                if (itemId.Contains("javelin")
                    || itemId.Contains("throwing")
                    || itemId.Contains("throwing_stone")
                    || itemId.Contains("stone"))
                {
                    hasThrowing = true;
                }

                if (itemId.Contains("twohanded")
                    || itemId.Contains("_2h")
                    || itemId.Contains("falx")
                    || itemId.Contains("voulge")
                    || itemId.Contains("pike")
                    || itemId.Contains("bill")
                    || itemId.Contains("menavl")
                    || itemId.Contains("polearm")
                    || itemId.Contains("halberd")
                    || itemId.Contains("axe_t") && itemId.Contains("2h"))
                {
                    hasTwoHanded = true;
                }

                if (itemId.Contains("bow") || itemId.Contains("crossbow"))
                {
                    hasRanged = true;
                }
            }
        }

        var mounted = defaultGroup.Equals("Cavalry", StringComparison.OrdinalIgnoreCase);
        if (mounted)
        {
            if (hasThrowing)
            {
                return TroopType.SkirmisherCavalry;
            }

            if (hasRanged || defaultGroup.Equals("Ranged", StringComparison.OrdinalIgnoreCase))
            {
                return TroopType.CavalryArcher;
            }

            return TroopType.Cavalry;
        }

        if (defaultGroup.Equals("Ranged", StringComparison.OrdinalIgnoreCase) || hasRanged)
        {
            return TroopType.Archer;
        }

        if (hasTwoHanded)
        {
            return TroopType.ShockInfantry;
        }

        if (hasThrowing)
        {
            return TroopType.Skirmisher;
        }

        return TroopType.Infantry;
    }

    private static string StripTextId(string raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return raw;
        }

        // "{=abc}Display" or "{=!}id"
        if (raw[0] == '{')
        {
            var end = raw.IndexOf('}');
            if (end >= 0 && end + 1 < raw.Length)
            {
                return raw.Substring(end + 1);
            }
        }

        return raw;
    }

    private static string GetGameRoot()
    {
        try
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            // .../bin/Win64_Shipping_Client
            var bin = Directory.GetParent(baseDir);
            var root = bin?.Parent?.FullName;
            if (!string.IsNullOrEmpty(root) && Directory.Exists(Path.Combine(root!, "Modules")))
            {
                return root!;
            }
        }
        catch
        {
            // fall through
        }

        return @"C:\Program Files (x86)\Steam\steamapps\common\Mount & Blade II Bannerlord";
    }
}
