using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.ObjectSystem;

namespace ArmyCompositionRebalance.Classification;

internal static class CharacterResolver
{
    private static Dictionary<string, BasicCharacterObject>? _cache;

    public static void Invalidate()
    {
        _cache = null;
    }

    public static BasicCharacterObject? Resolve(string? stringId)
    {
        if (string.IsNullOrEmpty(stringId))
        {
            return null;
        }

        EnsureCache();
        return _cache != null && _cache.TryGetValue(stringId!, out var character)
            ? character
            : null;
    }

    private static void EnsureCache()
    {
        if (_cache != null)
        {
            return;
        }

        _cache = new Dictionary<string, BasicCharacterObject>(StringComparer.OrdinalIgnoreCase);

        if (Campaign.Current != null)
        {
            try
            {
                foreach (var troop in CharacterObject.All)
                {
                    Add(troop);
                }
            }
            catch
            {
                // ignore
            }
        }

        try
        {
            var manager = MBObjectManager.Instance;
            if (manager == null)
            {
                return;
            }

            foreach (var troop in manager.GetObjectTypeList<CharacterObject>())
            {
                Add(troop);
            }

            foreach (var troop in manager.GetObjectTypeList<BasicCharacterObject>())
            {
                Add(troop);
            }
        }
        catch
        {
            // Main menu may not expose these lists.
        }
    }

    private static void Add(BasicCharacterObject? troop)
    {
        if (troop == null || string.IsNullOrEmpty(troop.StringId) || _cache == null)
        {
            return;
        }

        _cache[troop.StringId] = troop;
    }
}
