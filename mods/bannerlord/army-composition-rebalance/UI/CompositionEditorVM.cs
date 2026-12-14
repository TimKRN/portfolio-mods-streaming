using System;
using System.Collections.Generic;
using System.Linq;
using ArmyCompositionRebalance.Composition;
using ArmyCompositionRebalance.Localization;
using ArmyCompositionRebalance.Settings;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace ArmyCompositionRebalance.UI;

internal sealed class CompositionEditorVM : ViewModel
{
    private static readonly (TroopType Type, string Id, string Fallback, string Icon)[] BarDefs =
    {
        (TroopType.Infantry, "ACR_Class_Infantry", "Infantry", @"General\compass\Infantry_Light"),
        (TroopType.Skirmisher, "ACR_Class_Skirmisher", "Skirmisher", @"General\compass\Infantry_Light"),
        (TroopType.ShockInfantry, "ACR_Class_ShockInfantry", "Shock Infantry", @"General\compass\Infantry_Light"),
        (TroopType.Archer, "ACR_Class_Archer", "Archer", @"General\compass\Archer_Light"),
        (TroopType.Cavalry, "ACR_Class_Cavalry", "Melee Cavalry", @"General\compass\Cavalry_Light"),
        (TroopType.SkirmisherCavalry, "ACR_Class_SkirmisherCavalry", "Skirmisher Cavalry", @"General\compass\Cavalry_Light"),
        (TroopType.CavalryArcher, "ACR_Class_CavalryArcher", "Cavalry Archer", @"General\compass\HorseArcher_Light"),
    };

    private static readonly (string Id, string NameId, string Fallback)[] CultureDefs =
    {
        ("empire", "ACR_Culture_Empire", "Empire"),
        ("vlandia", "ACR_Culture_Vlandia", "Vlandia"),
        ("battania", "ACR_Culture_Battania", "Battania"),
        ("sturgia", "ACR_Culture_Sturgia", "Sturgia"),
        ("nord", "ACR_Culture_Nord", "Nord"),
        ("aserai", "ACR_Culture_Aserai", "Aserai"),
        ("khuzait", "ACR_Culture_Khuzait", "Khuzait"),
        ("others", "ACR_Culture_Others", "Other Cultures"),
    };

    private readonly Action _onClose;
    private readonly Dictionary<string, CulturePreferenceOptions> _draft = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Dictionary<TroopType, bool>> _locks = new(StringComparer.OrdinalIgnoreCase);

    private string _title = string.Empty;
    private string _hintLbl = string.Empty;
    private string _cancelLbl = string.Empty;
    private string _confirmLbl = string.Empty;
    private string _resetLbl = string.Empty;
    private string _enabledLbl = string.Empty;
    private string _selectedCultureName = string.Empty;
    private string _totalLbl = string.Empty;
    private bool _cultureEnabled = true;
    private bool _suppressEnabled;
    private string _selectedCultureId = "vlandia";
    private MBBindingList<ClassificationCultureItemVM> _cultures = new();
    private MBBindingList<CompositionBarItemVM> _bars = new();

    public CompositionEditorVM(Action onClose)
    {
        _onClose = onClose;
        SettingsData.EnsureDefaults();
        foreach (var (id, _, _) in CultureDefs)
        {
            var live = SettingsData.CultureOptions.GetOrAdd(id, _ => new CulturePreferenceOptions());
            _draft[id] = live.Clone();
        }

        BuildCultures();
        RefreshValues();
        SelectCulture(_selectedCultureId);
    }

    [DataSourceProperty]
    public string Title
    {
        get => _title;
        set { if (_title != value) { _title = value; OnPropertyChangedWithValue(value, nameof(Title)); } }
    }

    [DataSourceProperty]
    public string HintLbl
    {
        get => _hintLbl;
        set { if (_hintLbl != value) { _hintLbl = value; OnPropertyChangedWithValue(value, nameof(HintLbl)); } }
    }

    [DataSourceProperty]
    public string CancelLbl
    {
        get => _cancelLbl;
        set { if (_cancelLbl != value) { _cancelLbl = value; OnPropertyChangedWithValue(value, nameof(CancelLbl)); } }
    }

    [DataSourceProperty]
    public string ConfirmLbl
    {
        get => _confirmLbl;
        set { if (_confirmLbl != value) { _confirmLbl = value; OnPropertyChangedWithValue(value, nameof(ConfirmLbl)); } }
    }

    [DataSourceProperty]
    public string ResetLbl
    {
        get => _resetLbl;
        set { if (_resetLbl != value) { _resetLbl = value; OnPropertyChangedWithValue(value, nameof(ResetLbl)); } }
    }

    [DataSourceProperty]
    public string EnabledLbl
    {
        get => _enabledLbl;
        set { if (_enabledLbl != value) { _enabledLbl = value; OnPropertyChangedWithValue(value, nameof(EnabledLbl)); } }
    }

    [DataSourceProperty]
    public string SelectedCultureName
    {
        get => _selectedCultureName;
        set { if (_selectedCultureName != value) { _selectedCultureName = value; OnPropertyChangedWithValue(value, nameof(SelectedCultureName)); } }
    }

    [DataSourceProperty]
    public string TotalLbl
    {
        get => _totalLbl;
        set { if (_totalLbl != value) { _totalLbl = value; OnPropertyChangedWithValue(value, nameof(TotalLbl)); } }
    }

    [DataSourceProperty]
    public bool CultureEnabled
    {
        get => _cultureEnabled;
        set
        {
            if (_cultureEnabled == value)
            {
                return;
            }

            _cultureEnabled = value;
            OnPropertyChangedWithValue(value, nameof(CultureEnabled));
            if (!_suppressEnabled)
            {
                GetDraft().Enabled = value;
            }
        }
    }

    [DataSourceProperty]
    public MBBindingList<ClassificationCultureItemVM> Cultures
    {
        get => _cultures;
        set { if (_cultures != value) { _cultures = value; OnPropertyChangedWithValue(value, nameof(Cultures)); } }
    }

    [DataSourceProperty]
    public MBBindingList<CompositionBarItemVM> Bars
    {
        get => _bars;
        set { if (_bars != value) { _bars = value; OnPropertyChangedWithValue(value, nameof(Bars)); } }
    }

    public override void RefreshValues()
    {
        base.RefreshValues();
        Title = L.T("ACR_CompositionEditorTitle", "Army Composition Editor");
        HintLbl = L.T(
            "ACR_CompositionEditorHint",
            "Drag or type a %. Lock a bar to freeze it; unlocked bars auto-adjust to keep 100%. Changes apply only when you confirm.");
        CancelLbl = L.T("ACR_Cancel", "Cancel");
        ConfirmLbl = L.T("ACR_Confirm", "Confirm");
        ResetLbl = L.T("ACR_CompositionReset", "Reset to Preset");
        EnabledLbl = L.T("ACR_CompositionEnableCulture", "Steer AI for this culture");
        foreach (var culture in Cultures)
        {
            var def = CultureDefs.FirstOrDefault(c => c.Id == culture.CultureId);
            if (def.Id != null)
            {
                culture.Name = L.T(def.NameId, def.Fallback);
                culture.ShortName = culture.Name.Length <= 4 ? culture.Name : culture.Name.Substring(0, 4);
            }
        }
    }

    public void ExecuteCancel() => _onClose();

    public void ExecuteConfirm()
    {
        foreach (var pair in _draft)
        {
            var live = SettingsData.CultureOptions.GetOrAdd(pair.Key, _ => new CulturePreferenceOptions());
            live.CopyFrom(pair.Value);
        }

        _onClose();
    }

    public void ExecuteReset()
    {
        var draft = GetDraft();
        CulturePresets.ApplyWarlordPercents(draft, _selectedCultureId);
        // ApplyWarlord sets Enabled=true; keep current enable toggle intent.
        draft.Enabled = CultureEnabled;
        ClearLocks(_selectedCultureId);
        ReloadBarsFromDraft();
    }

    public void OnFinalize()
    {
        Bars.Clear();
        Cultures.Clear();
    }

    private void BuildCultures()
    {
        Cultures.Clear();
        foreach (var (id, nameId, fallback) in CultureDefs)
        {
            Cultures.Add(new ClassificationCultureItemVM(id, L.T(nameId, fallback), OnCultureSelected));
        }
    }

    private void OnCultureSelected(ClassificationCultureItemVM item)
    {
        SelectCulture(item.CultureId);
    }

    private void SelectCulture(string cultureId)
    {
        _selectedCultureId = cultureId;
        foreach (var c in Cultures)
        {
            c.IsSelected = string.Equals(c.CultureId, cultureId, StringComparison.OrdinalIgnoreCase);
        }

        var selected = Cultures.FirstOrDefault(c => c.IsSelected);
        SelectedCultureName = selected?.Name ?? cultureId;

        var draft = GetDraft();
        _suppressEnabled = true;
        CultureEnabled = draft.Enabled;
        _suppressEnabled = false;
        EnsureLocks(cultureId);
        RebuildBars();
        UpdateTotalLabel();
    }

    private void RebuildBars()
    {
        Bars.Clear();
        var draft = GetDraft();
        var locks = _locks[_selectedCultureId];
        foreach (var def in BarDefs)
        {
            var value = (int)Math.Round(draft.GetWeight(def.Type));
            Bars.Add(new CompositionBarItemVM(
                def.Type,
                L.T(def.Id, def.Fallback),
                def.Icon,
                value,
                locks.TryGetValue(def.Type, out var locked) && locked,
                OnBarValueChanged,
                OnBarLockToggled));
        }
    }

    private void OnBarValueChanged(CompositionBarItemVM bar, int newValue)
    {
        var draft = GetDraft();
        var locks = EnsureLocks(_selectedCultureId);
        CompositionPercentAllocator.SetPercent(draft, locks, bar.Type, newValue);
        ReloadBarsFromDraft();
    }

    private void OnBarLockToggled(CompositionBarItemVM bar)
    {
        var locks = EnsureLocks(_selectedCultureId);
        locks[bar.Type] = bar.IsLocked;

        var draft = GetDraft();
        var lockedSum = 0;
        foreach (var t in CompositionPercentAllocator.EditableTypes)
        {
            if (locks.TryGetValue(t, out var isLocked) && isLocked)
            {
                lockedSum += (int)Math.Round(draft.GetWeight(t));
            }
        }

        if (bar.IsLocked && lockedSum > 100)
        {
            locks[bar.Type] = false;
            bar.ApplyExternalValue((int)Math.Round(draft.GetWeight(bar.Type)), false);
        }
    }

    private void ReloadBarsFromDraft()
    {
        var draft = GetDraft();
        var locks = EnsureLocks(_selectedCultureId);
        foreach (var bar in Bars)
        {
            var locked = locks.TryGetValue(bar.Type, out var isLocked) && isLocked;
            bar.ApplyExternalValue((int)Math.Round(draft.GetWeight(bar.Type)), locked);
        }

        UpdateTotalLabel();
    }

    private void UpdateTotalLabel()
    {
        var sum = 0;
        foreach (var bar in Bars)
        {
            sum += bar.CompositionValue;
        }

        TotalLbl = new TextObject("{=ACR_CompositionTotal}Total: {TOTAL}%")
            .SetTextVariable("TOTAL", sum)
            .ToString();
    }

    private CulturePreferenceOptions GetDraft()
    {
        if (!_draft.TryGetValue(_selectedCultureId, out var draft))
        {
            draft = new CulturePreferenceOptions();
            _draft[_selectedCultureId] = draft;
        }

        return draft;
    }

    private Dictionary<TroopType, bool> EnsureLocks(string cultureId)
    {
        if (!_locks.TryGetValue(cultureId, out var map))
        {
            map = new Dictionary<TroopType, bool>();
            _locks[cultureId] = map;
        }

        return map;
    }

    private void ClearLocks(string cultureId)
    {
        if (_locks.TryGetValue(cultureId, out var map))
        {
            map.Clear();
        }
    }
}
