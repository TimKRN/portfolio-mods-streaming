using System.Collections.Generic;
using ArmyCompositionRebalance.Localization;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.ImageIdentifiers;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Library;

namespace ArmyCompositionRebalance.UI;

internal sealed class ClassificationWeaponItemVM : ViewModel
{
    private ImageIdentifierVM? _visual;
    private BasicTooltipViewModel? _hint;
    private bool _hasIcon;

    public ClassificationWeaponItemVM(ItemObject item)
    {
        Item = item;
        try
        {
            var visual = new ItemImageIdentifierVM(item, string.Empty);
            if (!visual.IsEmpty && visual.IsValid && !string.IsNullOrEmpty(visual.TextureProviderName))
            {
                Visual = visual;
                HasIcon = true;
            }
        }
        catch
        {
            Visual = null;
            HasIcon = false;
        }

        Hint = new BasicTooltipViewModel(() => BuildWeaponTooltip(item));
    }

    public ItemObject Item { get; }

    [DataSourceProperty]
    public bool HasIcon
    {
        get => _hasIcon;
        set
        {
            if (_hasIcon != value)
            {
                _hasIcon = value;
                OnPropertyChangedWithValue(value, nameof(HasIcon));
            }
        }
    }

    [DataSourceProperty]
    public ImageIdentifierVM? Visual
    {
        get => _visual;
        set
        {
            if (_visual != value)
            {
                _visual = value;
                OnPropertyChangedWithValue(value, nameof(Visual));
            }
        }
    }

    [DataSourceProperty]
    public BasicTooltipViewModel? Hint
    {
        get => _hint;
        set
        {
            if (_hint != value)
            {
                _hint = value;
                OnPropertyChangedWithValue(value, nameof(Hint));
            }
        }
    }

    private static List<TooltipProperty> BuildWeaponTooltip(ItemObject item)
    {
        var list = new List<TooltipProperty>
        {
            new(item.Name?.ToString() ?? item.StringId, string.Empty, 0, false, TooltipProperty.TooltipPropertyFlags.Title)
        };

        var weapon = item.PrimaryWeapon
                     ?? item.WeaponComponent?.PrimaryWeapon
                     ?? (item.Weapons != null && item.Weapons.Count > 0 ? item.Weapons[0] : null);

        if (weapon == null)
        {
            return list;
        }

        void Add(string key, string value)
        {
            list.Add(new TooltipProperty(key, value, 0, false, TooltipProperty.TooltipPropertyFlags.None));
        }

        Add(L.T("ACR_Wpn_Type", "Type"), weapon.WeaponClass.ToString());
        Add(L.T("ACR_Wpn_Weight", "Weight"), item.Weight.ToString("0.##"));
        Add(L.T("ACR_Wpn_SwingDmg", "Swing damage"), weapon.SwingDamage.ToString());
        Add(L.T("ACR_Wpn_SwingSpd", "Swing speed"), weapon.SwingSpeed.ToString());
        Add(L.T("ACR_Wpn_ThrustDmg", "Thrust damage"), weapon.ThrustDamage.ToString());
        Add(L.T("ACR_Wpn_ThrustSpd", "Thrust speed"), weapon.ThrustSpeed.ToString());
        Add(L.T("ACR_Wpn_Length", "Weapon length"), weapon.WeaponLength.ToString());
        Add(L.T("ACR_Wpn_Handling", "Handling"), weapon.Handling.ToString());

        return list;
    }
}
