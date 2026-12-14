using System;
using System.Collections.Generic;
using TaleWorlds.Library;

namespace ArmyCompositionRebalance.UI;

internal sealed class ClassificationCultureItemVM : ViewModel
{
    private static readonly HashSet<string> IconCultures = new(StringComparer.OrdinalIgnoreCase)
    {
        "empire", "vlandia", "battania", "sturgia", "aserai", "khuzait", "nord"
    };

    private readonly Action<ClassificationCultureItemVM> _onSelect;
    private string _name = string.Empty;
    private string _shortName = string.Empty;
    private string _cultureCode = string.Empty;
    private bool _isSelected;
    private bool _hasCultureIcon;

    public ClassificationCultureItemVM(string cultureId, string name, Action<ClassificationCultureItemVM> onSelect)
    {
        CultureId = cultureId;
        _name = name;
        _shortName = name.Length <= 4 ? name : name.Substring(0, 4);
        _cultureCode = cultureId;
        _hasCultureIcon = IconCultures.Contains(cultureId);
        _onSelect = onSelect;
    }

    public string CultureId { get; }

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
    public string ShortName
    {
        get => _shortName;
        set
        {
            if (_shortName != value)
            {
                _shortName = value;
                OnPropertyChangedWithValue(value, nameof(ShortName));
            }
        }
    }

    [DataSourceProperty]
    public string CultureCode
    {
        get => _cultureCode;
        set
        {
            if (_cultureCode != value)
            {
                _cultureCode = value;
                OnPropertyChangedWithValue(value, nameof(CultureCode));
            }
        }
    }

    [DataSourceProperty]
    public bool HasCultureIcon
    {
        get => _hasCultureIcon;
        set
        {
            if (_hasCultureIcon != value)
            {
                _hasCultureIcon = value;
                OnPropertyChangedWithValue(value, nameof(HasCultureIcon));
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

    public void ExecuteSelect()
    {
        _onSelect(this);
    }
}
