using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using ArmyCompositionRebalance.Cache;
using ArmyCompositionRebalance.Composition;
using TaleWorlds.Library;

namespace ArmyCompositionRebalance.Classification;

/// <summary>
/// Persists per-troop class overrides (global JSON). Only diffs vs auto are kept when auto is known.
/// </summary>
internal static class TroopClassificationStore
{
    private static readonly ConcurrentDictionary<string, TroopType> Overrides = new(StringComparer.OrdinalIgnoreCase);
    private static readonly object IoLock = new();
    private static bool _loaded;

    private static string ConfigDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "Mount and Blade II Bannerlord",
        "Configs",
        "ArmyCompositionRebalance");

    private static string LegacyConfigDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "Mount and Blade II Bannerlord",
        "Configs",
        "RealisticPartyCompositionReforged");

    private static string FilePath => Path.Combine(ConfigDirectory, "troop_classification.json");

    public static void EnsureLoaded()
    {
        if (_loaded)
        {
            return;
        }

        Load();
    }

    private static void MigrateLegacyConfigIfNeeded()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                return;
            }

            var legacyFile = Path.Combine(LegacyConfigDirectory, "troop_classification.json");
            if (!File.Exists(legacyFile))
            {
                return;
            }

            Directory.CreateDirectory(ConfigDirectory);
            File.Copy(legacyFile, FilePath, overwrite: false);
        }
        catch
        {
            // Non-fatal: fall back to defaults / empty load.
        }
    }

    public static bool TryGetOverride(string? troopId, out TroopType type)
    {
        EnsureLoaded();
        if (string.IsNullOrEmpty(troopId))
        {
            type = TroopType.Unknown;
            return false;
        }

        return Overrides.TryGetValue(troopId!, out type);
    }

    public static TroopType GetEffectiveType(TaleWorlds.CampaignSystem.CharacterObject troop)
    {
        EnsureLoaded();
        // Unknown override = explicit "Unclassified" (excluded from composition buckets).
        if (TryGetOverride(troop.StringId, out var overridden))
        {
            return overridden;
        }

        return TroopClassifier.GetAutoTroopType(troop);
    }

    public static void AssignClass(string troopId, TroopType desired, TroopType autoType)
    {
        EnsureLoaded();
        if (desired == TroopType.Unknown)
        {
            Overrides[troopId] = TroopType.Unknown;
            return;
        }

        if (desired == autoType)
        {
            Overrides.TryRemove(troopId, out _);
            return;
        }

        Overrides[troopId] = desired;
    }

    public static void ClearOverride(string troopId)
    {
        EnsureLoaded();
        Overrides.TryRemove(troopId, out _);
    }

    public static void ClearOverridesForTroops(IEnumerable<string> troopIds)
    {
        EnsureLoaded();
        foreach (var id in troopIds)
        {
            Overrides.TryRemove(id, out _);
        }
    }

    public static Dictionary<string, TroopType> Snapshot()
    {
        EnsureLoaded();
        return new Dictionary<string, TroopType>(Overrides, StringComparer.OrdinalIgnoreCase);
    }

    public static void Restore(Dictionary<string, TroopType> snapshot)
    {
        EnsureLoaded();
        Overrides.Clear();
        foreach (var pair in snapshot)
        {
            Overrides[pair.Key] = pair.Value;
        }
    }

    public static void SaveAndInvalidateCache()
    {
        Save();
        PartyCompositionCacheManager.ClearAll();
        TroopCatalog.InvalidateCampaignCache();
    }

    public static void Load()
    {
        lock (IoLock)
        {
            Overrides.Clear();
            try
            {
                MigrateLegacyConfigIfNeeded();
                if (File.Exists(FilePath))
                {
                    var json = File.ReadAllText(FilePath);
                    var data = JsonConvert.DeserializeObject<Dictionary<string, string>>(json);
                    if (data != null)
                    {
                        foreach (var pair in data)
                        {
                            if (Enum.TryParse(pair.Value, ignoreCase: true, out TroopType type))
                            {
                                Overrides[pair.Key] = type;
                            }
                        }
                    }
                }
                else
                {
                    // Fresh install: ship player-tuned baseline as the first user file.
                    foreach (var pair in DefaultTroopClassifications.Values)
                    {
                        Overrides[pair.Key] = pair.Value;
                    }

                    SaveUnlocked();
                }
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    $"[ACR] Failed to load troop classification: {ex.Message}", Colors.Red));
            }

            _loaded = true;
        }
    }

    public static void Save()
    {
        lock (IoLock)
        {
            SaveUnlocked();
        }
    }

    private static void SaveUnlocked()
    {
        try
        {
            Directory.CreateDirectory(ConfigDirectory);
            var data = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var pair in Overrides)
            {
                data[pair.Key] = pair.Value.ToString();
            }

            File.WriteAllText(FilePath, JsonConvert.SerializeObject(data, Formatting.Indented));
        }
        catch (Exception ex)
        {
            InformationManager.DisplayMessage(new InformationMessage(
                $"[ACR] Failed to save troop classification: {ex.Message}", Colors.Red));
        }
    }
}
