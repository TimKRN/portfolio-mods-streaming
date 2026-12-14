using System;
using System.Collections.Generic;
using System.Linq;
using ArmyCompositionRebalance.Classification;
using ArmyCompositionRebalance.Composition;
using ArmyCompositionRebalance.Localization;
using TaleWorlds.Library;

namespace ArmyCompositionRebalance.UI;

internal sealed class ClassificationPopUpVM : ViewModel
{
    private static readonly (string Id, string Fallback, TroopType Type)[] ClassFilterDefs =
    {
        ("ACR_FilterShort_Infantry", "Inf", TroopType.Infantry),
        ("ACR_FilterShort_Shock", "Shock", TroopType.ShockInfantry),
        ("ACR_FilterShort_Skirmisher", "Skirm", TroopType.Skirmisher),
        ("ACR_FilterShort_Archer", "Arch", TroopType.Archer),
        ("ACR_FilterShort_Cavalry", "Cav", TroopType.Cavalry),
        ("ACR_FilterShort_SkirmCav", "SkCav", TroopType.SkirmisherCavalry),
        ("ACR_FilterShort_HorseArcher", "HArch", TroopType.CavalryArcher),
        ("ACR_FilterShort_Unclassified", "N/C", TroopType.Unknown),
    };

    private readonly Action _onClosed;
    private readonly bool _liteMode;
    private bool _isOpen;
    private string _title = string.Empty;
    private string _selectAllLbl = string.Empty;
    private string _backToDefaultLbl = string.Empty;
    private string _doneLbl = string.Empty;
    private string _cancelLbl = string.Empty;
    private string _filterClassLbl = string.Empty;
    private string _filterTierLbl = string.Empty;
    private MBBindingList<ClassificationTroopItemVM> _items = new();
    private MBBindingList<ClassificationFilterItemVM> _classFilters = new();
    private MBBindingList<ClassificationFilterItemVM> _tierFilters = new();
    private readonly List<ClassificationTroopItemVM> _allItems = new();
    private string _cultureId = string.Empty;
    private TroopType _classType;
    private List<string> _troopIds = new();
    private Dictionary<string, TroopType> _snapshot = new();
    private TroopType? _filterClass;
    private int? _filterTier;

    public ClassificationPopUpVM(Action onClosed, bool liteMode = false)
    {
        _onClosed = onClosed;
        _liteMode = liteMode;
        BuildFilterChips();
        RefreshValues();
    }

    public bool LiteMode => _liteMode;

    [DataSourceProperty]
    public bool IsOpen
    {
        get => _isOpen;
        set
        {
            if (_isOpen != value)
            {
                _isOpen = value;
                OnPropertyChangedWithValue(value, nameof(IsOpen));
            }
        }
    }

    [DataSourceProperty]
    public string Title
    {
        get => _title;
        set
        {
            if (_title != value)
            {
                _title = value;
                OnPropertyChangedWithValue(value, nameof(Title));
            }
        }
    }

    [DataSourceProperty]
    public string SelectAllLbl
    {
        get => _selectAllLbl;
        set
        {
            if (_selectAllLbl != value)
            {
                _selectAllLbl = value;
                OnPropertyChangedWithValue(value, nameof(SelectAllLbl));
            }
        }
    }

    [DataSourceProperty]
    public string BackToDefaultLbl
    {
        get => _backToDefaultLbl;
        set
        {
            if (_backToDefaultLbl != value)
            {
                _backToDefaultLbl = value;
                OnPropertyChangedWithValue(value, nameof(BackToDefaultLbl));
            }
        }
    }

    [DataSourceProperty]
    public string DoneLbl
    {
        get => _doneLbl;
        set
        {
            if (_doneLbl != value)
            {
                _doneLbl = value;
                OnPropertyChangedWithValue(value, nameof(DoneLbl));
            }
        }
    }

    [DataSourceProperty]
    public string CancelLbl
    {
        get => _cancelLbl;
        set
        {
            if (_cancelLbl != value)
            {
                _cancelLbl = value;
                OnPropertyChangedWithValue(value, nameof(CancelLbl));
            }
        }
    }

    [DataSourceProperty]
    public string FilterClassLbl
    {
        get => _filterClassLbl;
        set
        {
            if (_filterClassLbl != value)
            {
                _filterClassLbl = value;
                OnPropertyChangedWithValue(value, nameof(FilterClassLbl));
            }
        }
    }

    [DataSourceProperty]
    public string FilterTierLbl
    {
        get => _filterTierLbl;
        set
        {
            if (_filterTierLbl != value)
            {
                _filterTierLbl = value;
                OnPropertyChangedWithValue(value, nameof(FilterTierLbl));
            }
        }
    }

    [DataSourceProperty]
    public MBBindingList<ClassificationTroopItemVM> Items
    {
        get => _items;
        set
        {
            if (_items != value)
            {
                _items = value;
                OnPropertyChangedWithValue(value, nameof(Items));
            }
        }
    }

    [DataSourceProperty]
    public MBBindingList<ClassificationFilterItemVM> ClassFilters
    {
        get => _classFilters;
        set
        {
            if (_classFilters != value)
            {
                _classFilters = value;
                OnPropertyChangedWithValue(value, nameof(ClassFilters));
            }
        }
    }

    [DataSourceProperty]
    public MBBindingList<ClassificationFilterItemVM> TierFilters
    {
        get => _tierFilters;
        set
        {
            if (_tierFilters != value)
            {
                _tierFilters = value;
                OnPropertyChangedWithValue(value, nameof(TierFilters));
            }
        }
    }

    public override void RefreshValues()
    {
        base.RefreshValues();
        SelectAllLbl = L.T("ACR_SelectAll", "Select All");
        BackToDefaultLbl = L.T("ACR_BackToDefault", "Reset to Auto");
        DoneLbl = L.T("ACR_Done", "Done");
        CancelLbl = L.T("ACR_Cancel", "Cancel");
        FilterClassLbl = L.T("ACR_FilterClass", "Filter class");
        FilterTierLbl = L.T("ACR_FilterTier", "Filter tier");

        if (ClassFilters.Count > 0)
        {
            ClassFilters[0].Label = L.T("ACR_FilterAll", "All");
            for (var i = 0; i < ClassFilterDefs.Length && i + 1 < ClassFilters.Count; i++)
            {
                var def = ClassFilterDefs[i];
                ClassFilters[i + 1].Label = L.T(def.Id, def.Fallback);
            }
        }

        if (TierFilters.Count > 0)
        {
            TierFilters[0].Label = L.T("ACR_FilterAll", "All");
        }
    }

    public void Open(string cultureId, TroopType classType, string classTitle)
    {
        _cultureId = cultureId;
        _classType = classType;
        Title = classTitle;
        _snapshot = TroopClassificationStore.Snapshot();
        _filterClass = null;
        _filterTier = null;
        SyncFilterSelection();
        RebuildItems();
        IsOpen = true;
    }

    private void BuildFilterChips()
    {
        ClassFilters.Clear();
        ClassFilters.Add(new ClassificationFilterItemVM(L.T("ACR_FilterAll", "All"), null, null, OnClassFilterSelected));
        foreach (var def in ClassFilterDefs)
        {
            ClassFilters.Add(new ClassificationFilterItemVM(L.T(def.Id, def.Fallback), def.Type, null, OnClassFilterSelected));
        }

        TierFilters.Clear();
        TierFilters.Add(new ClassificationFilterItemVM(L.T("ACR_FilterAll", "All"), null, null, OnTierFilterSelected));
        for (var tier = 1; tier <= 6; tier++)
        {
            TierFilters.Add(new ClassificationFilterItemVM($"T{tier}", null, tier, OnTierFilterSelected));
        }

        SyncFilterSelection();
    }

    private void OnClassFilterSelected(ClassificationFilterItemVM chip)
    {
        _filterClass = chip.ClassFilter;
        SyncFilterSelection();
        ApplyFilters();
    }

    private void OnTierFilterSelected(ClassificationFilterItemVM chip)
    {
        _filterTier = chip.TierFilter;
        SyncFilterSelection();
        ApplyFilters();
    }

    private void SyncFilterSelection()
    {
        foreach (var chip in ClassFilters)
        {
            chip.IsSelected = chip.ClassFilter == _filterClass;
        }

        foreach (var chip in TierFilters)
        {
            chip.IsSelected = chip.TierFilter == _filterTier;
        }
    }

    private void RebuildItems()
    {
        foreach (var item in _allItems)
        {
            item.OnFinalize();
        }

        _allItems.Clear();
        Items.Clear();

        var troops = TroopCatalog.GetTroopsForCulture(_cultureId);
        _troopIds = troops.Select(t => t.StringId).ToList();
        foreach (var troop in troops)
        {
            var effective = TroopCatalog.GetUiEffectiveType(troop);
            var selected = effective == _classType;
            _allItems.Add(new ClassificationTroopItemVM(troop, effective, selected, OnItemToggle, _liteMode));
        }

        ApplyFilters();
    }

    private void ApplyFilters()
    {
        Items.Clear();
        foreach (var item in _allItems)
        {
            if (_filterClass.HasValue && item.AssignedType != _filterClass.Value)
            {
                continue;
            }

            if (_filterTier.HasValue && item.Tier != _filterTier.Value)
            {
                continue;
            }

            Items.Add(item);
        }
    }

    private void OnItemToggle(ClassificationTroopItemVM item)
    {
        var auto = TroopCatalog.GetAutoType(item.Entry);
        if (item.IsSelected)
        {
            if (_classType == TroopType.Unknown)
            {
                // Leave Unclassified → back to auto class.
                TroopClassificationStore.ClearOverride(item.Entry.StringId);
                var effective = TroopCatalog.GetUiEffectiveType(item.Entry);
                item.SetAssignedType(effective);
                item.IsSelected = false;
            }
            else
            {
                // Deselect from a class → Unclassified (unique class rule / backlog).
                TroopClassificationStore.AssignClass(item.Entry.StringId, TroopType.Unknown, auto);
                item.SetAssignedType(TroopType.Unknown);
                item.IsSelected = false;
            }
        }
        else
        {
            TroopClassificationStore.AssignClass(item.Entry.StringId, _classType, auto);
            item.SetAssignedType(_classType);
            item.IsSelected = true;
        }

        // Keep filter view coherent after reassignment.
        ApplyFilters();
    }

    public void ExecuteSelectAll()
    {
        foreach (var item in Items)
        {
            var auto = TroopCatalog.GetAutoType(item.Entry);
            TroopClassificationStore.AssignClass(item.Entry.StringId, _classType, auto);
            item.SetAssignedType(_classType);
            item.IsSelected = true;
        }

        ApplyFilters();
    }

    public void ExecuteBackToDefault()
    {
        TroopClassificationStore.ClearOverridesForTroops(_troopIds);
        RebuildItems();
    }

    public void ExecuteDone()
    {
        TroopClassificationStore.SaveAndInvalidateCache();
        IsOpen = false;
        _onClosed();
    }

    public void ExecuteCancel()
    {
        TroopClassificationStore.Restore(_snapshot);
        IsOpen = false;
        _onClosed();
    }

    public void ExecuteReset()
    {
        ExecuteBackToDefault();
    }

    /// <summary>Create a few troop portraits per frame to avoid RGL crashes / freezes.</summary>
    public void TickPortraits(int budget = 2)
    {
        if (_liteMode)
        {
            return;
        }

        if (!IsOpen || budget <= 0)
        {
            return;
        }

        var remaining = budget;
        foreach (var item in Items)
        {
            if (!item.NeedsPortrait)
            {
                continue;
            }

            item.TryEnsurePortrait();
            remaining--;
            if (remaining <= 0)
            {
                break;
            }
        }
    }

    public override void OnFinalize()
    {
        foreach (var item in _allItems)
        {
            item.OnFinalize();
        }

        _allItems.Clear();
        Items.Clear();

        foreach (var chip in ClassFilters)
        {
            chip.OnFinalize();
        }

        foreach (var chip in TierFilters)
        {
            chip.OnFinalize();
        }

        ClassFilters.Clear();
        TierFilters.Clear();
        base.OnFinalize();
    }
}
