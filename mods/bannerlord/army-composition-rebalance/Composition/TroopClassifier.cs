using System.Collections.Generic;
using ArmyCompositionRebalance.Classification;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;

namespace ArmyCompositionRebalance.Composition;

internal static class TroopClassifier
{
    private static readonly HashSet<WeaponClass> TwoHanded = new()
    {
        WeaponClass.TwoHandedSword,
        WeaponClass.TwoHandedAxe,
        WeaponClass.TwoHandedMace,
        WeaponClass.TwoHandedPolearm
    };

    private static readonly HashSet<WeaponClass> Throwing = new()
    {
        WeaponClass.ThrowingAxe,
        WeaponClass.ThrowingKnife,
        WeaponClass.Javelin,
        WeaponClass.Stone
    };

    private static readonly HashSet<WeaponClass> Ranged = new()
    {
        WeaponClass.Bow,
        WeaponClass.Crossbow
    };

    public static TroopType GetTroopType(CharacterObject? troop)
    {
        if (troop == null)
        {
            return TroopType.Unknown;
        }

        // Unknown override = player-forced Unclassified (do not fall back to auto).
        if (TroopClassificationStore.TryGetOverride(troop.StringId, out var overridden))
        {
            return overridden;
        }

        return GetAutoTroopType(troop);
    }

    /// <summary>Equipment-based classification, ignoring player overrides.</summary>
    public static TroopType GetAutoTroopType(CharacterObject? troop)
    {
        if (troop == null)
        {
            return TroopType.Unknown;
        }

        var equipment = troop.FirstBattleEquipment;
        if (equipment == null)
        {
            return TroopType.Unknown;
        }

        var hasTwoHanded = HasAny(equipment, TwoHanded);
        var hasThrowing = HasAny(equipment, Throwing);
        var hasRanged = HasAny(equipment, Ranged);

        // Mounted first: horse archers are both IsMounted and IsRanged in Bannerlord.
        if (troop.IsMounted)
        {
            if (hasThrowing)
            {
                return TroopType.SkirmisherCavalry;
            }

            if (hasRanged || troop.IsRanged)
            {
                return TroopType.CavalryArcher;
            }

            // All other mounted melee (couch lance, shield cav, etc.) = one bucket.
            return TroopType.Cavalry;
        }

        if (troop.IsRanged)
        {
            return TroopType.Archer;
        }

        if (troop.IsInfantry)
        {
            // Two-handers win over throwing: a shock unit with javelins stays Shock.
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

        return TroopType.Unknown;
    }

    private static bool HasAny(Equipment equipment, HashSet<WeaponClass> set)
    {
        foreach (var weaponClass in set)
        {
            if (equipment.SafeHasWeaponOfClass(weaponClass))
            {
                return true;
            }
        }

        return false;
    }
}
