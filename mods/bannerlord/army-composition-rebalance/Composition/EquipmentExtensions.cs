using TaleWorlds.Core;

namespace ArmyCompositionRebalance.Composition;

internal static class EquipmentExtensions
{
    public static bool SafeHasWeaponOfClass(this Equipment? equipment, WeaponClass weaponClass)
    {
        if (equipment == null)
        {
            return false;
        }

        for (var i = 0; i < 5; i++)
        {
            var element = equipment[i];
            var item = element.Item;
            if (item?.PrimaryWeapon != null && item.PrimaryWeapon.WeaponClass == weaponClass)
            {
                return true;
            }
        }

        return false;
    }
}
