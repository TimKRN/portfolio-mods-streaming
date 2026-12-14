using System;
using ArmyCompositionRebalance.Composition;
using TaleWorlds.Library;

namespace ArmyCompositionRebalance.UI;

internal sealed class ClassificationClassItemVM : ViewModel
{
    private readonly Action<ClassificationClassItemVM> _onSelect;
    private string _name = string.Empty;
    private string _countText = string.Empty;
    private string _iconSprite = string.Empty;
    private bool _isSelected;

    public ClassificationClassItemVM(TroopType type, string name, string iconSprite, Action<ClassificationClassItemVM> onSelect)
    {
        Type = type;
        _name = name;
        _iconSprite = iconSprite;
        _onSelect = onSelect;
    }

    public TroopType Type { get; }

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
    public string CountText
    {
        get => _countText;
        set
        {
            if (_countText != value)
            {
                _countText = value;
                OnPropertyChangedWithValue(value, nameof(CountText));
            }
        }
    }

    [DataSourceProperty]
    public string IconSprite
    {
        get => _iconSprite;
        set
        {
            if (_iconSprite != value)
            {
                _iconSprite = value;
                OnPropertyChangedWithValue(value, nameof(IconSprite));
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

    public void SetCount(int count)
    {
        CountText = count.ToString();
    }

    public void ExecuteSelect()
    {
        _onSelect(this);
    }
}
