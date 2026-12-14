using System;
using TaleWorlds.Library;
using TroopType = ArmyCompositionRebalance.Composition.TroopType;

namespace ArmyCompositionRebalance.UI;

internal sealed class ClassificationFilterItemVM : ViewModel
{
    private readonly Action<ClassificationFilterItemVM> _onSelect;
    private string _label = string.Empty;
    private bool _isSelected;

    public ClassificationFilterItemVM(
        string label,
        TroopType? classFilter,
        int? tierFilter,
        Action<ClassificationFilterItemVM> onSelect)
    {
        _label = label;
        ClassFilter = classFilter;
        TierFilter = tierFilter;
        _onSelect = onSelect;
    }

    /// <summary>Null = "all classes".</summary>
    public TroopType? ClassFilter { get; }

    /// <summary>Null = "all tiers". Non-null only for tier chips.</summary>
    public int? TierFilter { get; }

    [DataSourceProperty]
    public string Label
    {
        get => _label;
        set
        {
            if (_label != value)
            {
                _label = value;
                OnPropertyChangedWithValue(value, nameof(Label));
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

    public void ExecuteSelect() => _onSelect(this);
}
