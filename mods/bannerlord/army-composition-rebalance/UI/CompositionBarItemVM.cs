using System;
using ArmyCompositionRebalance.Composition;
using TaleWorlds.Library;

namespace ArmyCompositionRebalance.UI;

internal sealed class CompositionBarItemVM : ViewModel
{
    private readonly Action<CompositionBarItemVM, int> _onValueChanged;
    private readonly Action<CompositionBarItemVM> _onLockToggled;
    private bool _suppress;
    private int _compositionValue;
    private string _compositionValuePercentageText = "0%";
    private bool _isLocked;
    private bool _isValid = true;
    private string _name = string.Empty;
    private string _iconSprite = string.Empty;

    public CompositionBarItemVM(
        TroopType type,
        string name,
        string iconSprite,
        int value,
        bool isLocked,
        Action<CompositionBarItemVM, int> onValueChanged,
        Action<CompositionBarItemVM> onLockToggled)
    {
        Type = type;
        _name = name;
        _iconSprite = iconSprite;
        _isLocked = isLocked;
        _onValueChanged = onValueChanged;
        _onLockToggled = onLockToggled;
        SetValueInternal(value);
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
    public int CompositionValue
    {
        get => _compositionValue;
        set
        {
            if (_suppress || _compositionValue == value)
            {
                return;
            }

            _onValueChanged(this, value);
        }
    }

    [DataSourceProperty]
    public string CompositionValuePercentageText
    {
        get => _compositionValuePercentageText;
        set
        {
            if (_compositionValuePercentageText != value)
            {
                _compositionValuePercentageText = value;
                OnPropertyChangedWithValue(value, nameof(CompositionValuePercentageText));
            }
        }
    }

    [DataSourceProperty]
    public bool IsLocked
    {
        get => _isLocked;
        set
        {
            if (_isLocked == value)
            {
                return;
            }

            _isLocked = value;
            OnPropertyChangedWithValue(value, nameof(IsLocked));
            _onLockToggled(this);
        }
    }

    [DataSourceProperty]
    public bool IsValid
    {
        get => _isValid;
        set
        {
            if (_isValid != value)
            {
                _isValid = value;
                OnPropertyChangedWithValue(value, nameof(IsValid));
            }
        }
    }

    public void ApplyExternalValue(int value, bool isLocked)
    {
        _suppress = true;
        try
        {
            SetValueInternal(value);
            if (_isLocked != isLocked)
            {
                _isLocked = isLocked;
                OnPropertyChangedWithValue(isLocked, nameof(IsLocked));
            }
        }
        finally
        {
            _suppress = false;
        }
    }

    private void SetValueInternal(int value)
    {
        if (value < 0) value = 0;
        if (value > 100) value = 100;
        if (_compositionValue != value)
        {
            _compositionValue = value;
            OnPropertyChangedWithValue(value, nameof(CompositionValue));
        }

        var pct = $"{value}%";
        if (_compositionValuePercentageText != pct)
        {
            _compositionValuePercentageText = pct;
            OnPropertyChangedWithValue(pct, nameof(CompositionValuePercentageText));
        }
    }
}
