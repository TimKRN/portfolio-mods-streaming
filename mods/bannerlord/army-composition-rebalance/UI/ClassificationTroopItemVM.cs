using System;
using System.Collections.Generic;
using ArmyCompositionRebalance.Classification;
using ArmyCompositionRebalance.Localization;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.Generic;
using TaleWorlds.Core.ViewModelCollection.ImageIdentifiers;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade.CustomBattle;
using TroopType = ArmyCompositionRebalance.Composition.TroopType;

namespace ArmyCompositionRebalance.UI;

/// <summary>
/// Troop card VM. Portraits are created lazily and only shown when the
/// CharacterImageIdentifierVM reports IsValid — binding a bad ImageIdentifier
/// into ImageIdentifierWidget can native-crash RGL.
/// </summary>
internal sealed class ClassificationTroopItemVM : ViewModel
{
    private static readonly MBReadOnlyList<SkillObject> SkillList = BuildSkillList();

    private readonly Action<ClassificationTroopItemVM> _onToggle;
    private readonly BasicCharacterObject? _character;
    private bool _isSelected;
    private bool _hasPortrait;
    private bool _portraitAttempted;
    private string _name = string.Empty;
    private ImageIdentifierVM? _visual;
    private BasicTooltipViewModel? _troopSkillsHint;
    private StringItemWithHintVM? _tierIconData;
    private StringItemWithHintVM? _typeIconData;
    private MBBindingList<ClassificationWeaponItemVM> _weapons = new();
    private TroopType _assignedType;

    public ClassificationTroopItemVM(
        TroopEntry entry,
        TroopType displayType,
        bool isSelected,
        Action<ClassificationTroopItemVM> onToggle,
        bool liteMode = false)
    {
        Entry = entry;
        _onToggle = onToggle;
        _isSelected = isSelected;
        _assignedType = displayType;
        LiteMode = liteMode;
        Tier = Math.Max(1, entry.Tier);
        _character = liteMode ? null : CharacterResolver.Resolve(entry.StringId);

        Name = _character?.Name?.ToString() ?? entry.Name;
        TypeIconData = new StringItemWithHintVM(ClassIcon(displayType), TextObject.GetEmpty());

        if (!liteMode && _character != null)
        {
            try
            {
                TierIconData = CustomBattleTroopTypeVM.GetCharacterTierData(_character, false);
            }
            catch
            {
                TierIconData = null;
            }

            BuildWeapons(_character);
            TroopSkillsHint = new BasicTooltipViewModel(() => BuildSkillsTooltip(_character));
        }
        else
        {
            TierIconData = null;
            TroopSkillsHint = null;
        }

        // Never create CharacterCode / ImageIdentifier here — that was crashing / hanging
        // when opening the full culture list from campaign.
        Visual = null;
        HasPortrait = false;
    }

    public bool LiteMode { get; }

    public TroopEntry Entry { get; }
    public BasicCharacterObject? Character => _character;
    public TroopType AssignedType => _assignedType;
    public int Tier { get; }

    /// <summary>True until a portrait was attempted (success or fail).</summary>
    public bool NeedsPortrait => !LiteMode && !_portraitAttempted && _character != null;

    public void SetAssignedType(TroopType type)
    {
        _assignedType = type;
        TypeIconData = new StringItemWithHintVM(ClassIcon(type), TextObject.GetEmpty());
    }

    [DataSourceProperty]
    public string Name
    {
        get => _name;
        set
        {
            if (_name != value)
            {
                _name = value;
                OnPropertyChangedWithValue(value, nameof(Name));
            }
        }
    }

    [DataSourceProperty]
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected != value)
            {
                _isSelected = value;
                OnPropertyChangedWithValue(value, nameof(IsSelected));
            }
        }
    }

    [DataSourceProperty]
    public bool HasPortrait
    {
        get => _hasPortrait;
        set
        {
            if (_hasPortrait != value)
            {
                _hasPortrait = value;
                OnPropertyChangedWithValue(value, nameof(HasPortrait));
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
    public BasicTooltipViewModel? TroopSkillsHint
    {
        get => _troopSkillsHint;
        set
        {
            if (_troopSkillsHint != value)
            {
                _troopSkillsHint = value;
                OnPropertyChangedWithValue(value, nameof(TroopSkillsHint));
            }
        }
    }

    [DataSourceProperty]
    public StringItemWithHintVM? TierIconData
    {
        get => _tierIconData;
        set
        {
            if (_tierIconData != value)
            {
                _tierIconData = value;
                OnPropertyChangedWithValue(value, nameof(TierIconData));
            }
        }
    }

    [DataSourceProperty]
    public StringItemWithHintVM? TypeIconData
    {
        get => _typeIconData;
        set
        {
            if (_typeIconData != value)
            {
                _typeIconData = value;
                OnPropertyChangedWithValue(value, nameof(TypeIconData));
            }
        }
    }

    [DataSourceProperty]
    public MBBindingList<ClassificationWeaponItemVM> Weapons
    {
        get => _weapons;
        set
        {
            if (_weapons != value)
            {
                _weapons = value;
                OnPropertyChangedWithValue(value, nameof(Weapons));
            }
        }
    }

    public void ExecuteToggleSelection() => _onToggle(this);

    public override void OnFinalize()
    {
        foreach (var weapon in Weapons)
        {
            weapon.OnFinalize();
        }

        Weapons.Clear();
        base.OnFinalize();
    }

    /// <summary>
    /// Try to build a safe CharacterImageIdentifier once. Returns true if a valid portrait is now shown.
    /// </summary>
    public bool TryEnsurePortrait()
    {
        if (_portraitAttempted)
        {
            return HasPortrait;
        }

        _portraitAttempted = true;
        if (_character == null)
        {
            return false;
        }

        try
        {
            var code = CharacterCode.CreateFrom(_character);
            var visual = new CharacterImageIdentifierVM(code);
            if (visual.IsEmpty || !visual.IsValid || string.IsNullOrEmpty(visual.TextureProviderName))
            {
                Visual = null;
                HasPortrait = false;
                return false;
            }

            Visual = visual;
            HasPortrait = true;
            return true;
        }
        catch (Exception)
        {
            Visual = null;
            HasPortrait = false;
            return false;
        }
    }

    private void BuildWeapons(BasicCharacterObject character)
    {
        foreach (var weapon in Weapons)
        {
            weapon.OnFinalize();
        }

        Weapons.Clear();
        var equipment = character.FirstBattleEquipment;
        if (equipment == null)
        {
            return;
        }

        for (var slot = 0; slot < 5; slot++)
        {
            try
            {
                var item = equipment[slot].Item;
                if (item == null)
                {
                    continue;
                }

                var isWeapon = item.PrimaryWeapon != null
                               || item.WeaponComponent != null
                               || (item.Weapons != null && item.Weapons.Count > 0);
                if (!isWeapon)
                {
                    continue;
                }

                Weapons.Add(new ClassificationWeaponItemVM(item));
            }
            catch
            {
                // ignore bad slots
            }
        }
    }

    private List<TooltipProperty> BuildSkillsTooltip(BasicCharacterObject character)
    {
        var list = new List<TooltipProperty>
        {
            new(character.Name?.ToString() ?? character.StringId, string.Empty, 0, false, TooltipProperty.TooltipPropertyFlags.Title),
            new(L.T("ACR_SkillsHeader", "Skills"), " ", 0, false, TooltipProperty.TooltipPropertyFlags.RundownSeperator)
        };

        foreach (var skill in SkillList)
        {
            var value = character.GetSkillValue(skill);
            if (value <= 0)
            {
                continue;
            }

            list.Add(new TooltipProperty(
                skill.Name?.ToString() ?? skill.StringId,
                value.ToString(),
                0,
                false,
                TooltipProperty.TooltipPropertyFlags.None));
        }

        return list;
    }

    private static MBReadOnlyList<SkillObject> BuildSkillList()
    {
        var skills = new List<SkillObject>();
        void Add(SkillObject? s)
        {
            if (s != null)
            {
                skills.Add(s);
            }
        }

        Add(DefaultSkills.OneHanded);
        Add(DefaultSkills.TwoHanded);
        Add(DefaultSkills.Polearm);
        Add(DefaultSkills.Bow);
        Add(DefaultSkills.Crossbow);
        Add(DefaultSkills.Throwing);
        Add(DefaultSkills.Riding);
        Add(DefaultSkills.Athletics);
        return new MBReadOnlyList<SkillObject>(skills);
    }

    public static string ClassIcon(TroopType type) => type switch
    {
        TroopType.Archer => @"General\TroopTypeIcons\icon_troop_type_bow",
        TroopType.Cavalry => @"General\TroopTypeIcons\icon_troop_type_cavalry",
        TroopType.SkirmisherCavalry => @"General\TroopTypeIcons\icon_troop_type_cavalry",
        TroopType.CavalryArcher => @"General\TroopTypeIcons\icon_troop_type_horse_archer",
        TroopType.Unknown => @"General\TroopTypeIcons\icon_troop_type_infantry",
        _ => @"General\TroopTypeIcons\icon_troop_type_infantry"
    };
}
