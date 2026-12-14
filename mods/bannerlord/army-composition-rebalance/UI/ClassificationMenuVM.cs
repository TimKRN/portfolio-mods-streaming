using System;
using System.Collections.Generic;
using ArmyCompositionRebalance.Classification;
using ArmyCompositionRebalance.Composition;
using ArmyCompositionRebalance.Localization;
using TaleWorlds.Library;

namespace ArmyCompositionRebalance.UI;

internal sealed class ClassificationMenuVM : ViewModel
{
    private readonly Action _onClose;
    private readonly bool _liteMode;
    private string _title = string.Empty;
    private string _culturesLbl = string.Empty;
    private string _classesLbl = string.Empty;
    private string _hintLbl = string.Empty;
    private string _closeLbl = string.Empty;
    private string _resetCultureLbl = string.Empty;
    private string _selectedCultureName = string.Empty;
    private MBBindingList<ClassificationCultureItemVM> _cultures = new();
    private MBBindingList<ClassificationClassItemVM> _classes = new();
    private ClassificationPopUpVM? _popUp;
    private string _selectedCultureId = "empire";

    private static readonly Dictionary<TroopType, (string Id, string Fallback, string Icon)> ClassLabels = new()
    {
        [TroopType.Infantry] = ("ACR_Class_Infantry", "Infantry", @"General\compass\Infantry_Light"),
        [TroopType.ShockInfantry] = ("ACR_Class_ShockInfantry", "Shock Infantry", @"General\compass\Infantry_Light"),
        [TroopType.Skirmisher] = ("ACR_Class_Skirmisher", "Skirmisher", @"General\compass\Infantry_Light"),
        [TroopType.Archer] = ("ACR_Class_Archer", "Archer", @"General\compass\Archer_Light"),
        [TroopType.Cavalry] = ("ACR_Class_Cavalry", "Melee Cavalry", @"General\compass\Cavalry_Light"),
        [TroopType.SkirmisherCavalry] = ("ACR_Class_SkirmisherCavalry", "Skirmisher Cavalry", @"General\compass\Cavalry_Light"),
        [TroopType.CavalryArcher] = ("ACR_Class_CavalryArcher", "Cavalry Archer", @"General\compass\HorseArcher_Light"),
        [TroopType.Unknown] = ("ACR_Class_Unclassified", "Unclassified", @"General\compass\Infantry_Light"),
    };

    private static readonly Dictionary<string, (string Id, string Fallback)> CultureLabels = new()
    {
        ["empire"] = ("ACR_Culture_Empire", "Empire"),
        ["vlandia"] = ("ACR_Culture_Vlandia", "Vlandia"),
        ["battania"] = ("ACR_Culture_Battania", "Battania"),
        ["sturgia"] = ("ACR_Culture_Sturgia", "Sturgia"),
        ["nord"] = ("ACR_Culture_Nord", "Nord"),
        ["aserai"] = ("ACR_Culture_Aserai", "Aserai"),
        ["khuzait"] = ("ACR_Culture_Khuzait", "Khuzait"),
        ["others"] = ("ACR_Culture_Others", "Other Cultures"),
    };

    public ClassificationMenuVM(Action onClose, bool liteMode = false)
    {
        _onClose = onClose;
        _liteMode = liteMode;
        PopUp = new ClassificationPopUpVM(RefreshClassCounts, liteMode);
        BuildCultures();
        BuildClasses();
        RefreshValues();
        SelectCulture(_selectedCultureId);
    }

    public bool LiteMode => _liteMode;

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
    public string CulturesLbl
    {
        get => _culturesLbl;
        set
        {
            if (_culturesLbl != value)
            {
                _culturesLbl = value;
                OnPropertyChangedWithValue(value, nameof(CulturesLbl));
            }
        }
    }

    [DataSourceProperty]
    public string ClassesLbl
    {
        get => _classesLbl;
        set
        {
            if (_classesLbl != value)
            {
                _classesLbl = value;
                OnPropertyChangedWithValue(value, nameof(ClassesLbl));
            }
        }
    }

    [DataSourceProperty]
    public string HintLbl
    {
        get => _hintLbl;
        set
        {
            if (_hintLbl != value)
            {
                _hintLbl = value;
                OnPropertyChangedWithValue(value, nameof(HintLbl));
            }
        }
    }

    [DataSourceProperty]
    public string CloseLbl
    {
        get => _closeLbl;
        set
        {
            if (_closeLbl != value)
            {
                _closeLbl = value;
                OnPropertyChangedWithValue(value, nameof(CloseLbl));
            }
        }
    }

    [DataSourceProperty]
    public string ResetCultureLbl
    {
        get => _resetCultureLbl;
        set
        {
            if (_resetCultureLbl != value)
            {
                _resetCultureLbl = value;
                OnPropertyChangedWithValue(value, nameof(ResetCultureLbl));
            }
        }
    }

    [DataSourceProperty]
    public string SelectedCultureName
    {
        get => _selectedCultureName;
        set
        {
            if (_selectedCultureName != value)
            {
                _selectedCultureName = value;
                OnPropertyChangedWithValue(value, nameof(SelectedCultureName));
            }
        }
    }

    [DataSourceProperty]
    public MBBindingList<ClassificationCultureItemVM> Cultures
    {
        get => _cultures;
        set
        {
            if (_cultures != value)
            {
                _cultures = value;
                OnPropertyChangedWithValue(value, nameof(Cultures));
            }
        }
    }

    [DataSourceProperty]
    public MBBindingList<ClassificationClassItemVM> Classes
    {
        get => _classes;
        set
        {
            if (_classes != value)
            {
                _classes = value;
                OnPropertyChangedWithValue(value, nameof(Classes));
            }
        }
    }

    [DataSourceProperty]
    public ClassificationPopUpVM? PopUp
    {
        get => _popUp;
        set
        {
            if (_popUp != value)
            {
                _popUp = value;
                OnPropertyChangedWithValue(value, nameof(PopUp));
            }
        }
    }

    public override void RefreshValues()
    {
        base.RefreshValues();
        Title = L.T("ACR_ClassificationTitle", "Troop Classification");
        CulturesLbl = L.T("ACR_CulturesLbl", "Culture");
        ClassesLbl = L.T("ACR_ClassesLbl", "Class");
        HintLbl = _liteMode
            ? L.T(
                "ACR_ClassificationHintLite",
                "Lite mode (main menu): names only. Launch a campaign for portraits, skills and weapons.")
            : L.T(
                "ACR_ClassificationHint",
                "Choose a culture, then press + on a class. Unclassified = backlog / start from scratch.");
        CloseLbl = L.T("ACR_Close", "Close");
        ResetCultureLbl = L.T("ACR_ResetCulture", "Reset Culture to Auto");
        PopUp?.RefreshValues();
    }

    private void BuildCultures()
    {
        TroopCatalog.EnsureLoaded();
        Cultures.Clear();
        foreach (var id in TroopCatalog.CultureIds)
        {
            var (sid, fallback) = CultureLabels[id];
            Cultures.Add(new ClassificationCultureItemVM(id, L.T(sid, fallback), OnCultureSelected));
        }
    }

    private void BuildClasses()
    {
        Classes.Clear();
        foreach (var type in TroopCatalog.ClassifiableTypes)
        {
            var (sid, fallback, icon) = ClassLabels[type];
            Classes.Add(new ClassificationClassItemVM(type, L.T(sid, fallback), icon, OnClassSelected));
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
            c.IsSelected = c.CultureId == cultureId;
        }

        SelectedCultureName = CultureLabels.TryGetValue(cultureId, out var cl)
            ? L.T(cl.Id, cl.Fallback)
            : cultureId;
        RefreshClassCounts();
    }

    private void OnClassSelected(ClassificationClassItemVM item)
    {
        foreach (var c in Classes)
        {
            c.IsSelected = c == item;
        }

        var (sid, fallback, _) = ClassLabels[item.Type];
        var className = L.T(sid, fallback);
        var title = $"{L.T("ACR_ChoosePrefix", "Choose")} {className}";
        PopUp?.Open(_selectedCultureId, item.Type, title);
    }

    public void RefreshClassCounts()
    {
        foreach (var c in Classes)
        {
            c.IsSelected = false;
            c.SetCount(TroopCatalog.CountForClass(_selectedCultureId, c.Type));
        }
    }

    public void ExecuteResetCulture()
    {
        var troops = TroopCatalog.GetTroopsForCulture(_selectedCultureId);
        var ids = new List<string>(troops.Count);
        foreach (var t in troops)
        {
            ids.Add(t.StringId);
        }

        TroopClassificationStore.ClearOverridesForTroops(ids);
        TroopClassificationStore.SaveAndInvalidateCache();
        RefreshClassCounts();
    }

    public void EnsureCatalogReady()
    {
        TroopCatalog.EnsureLoaded();
        TroopClassificationStore.EnsureLoaded();
        RefreshClassCounts();
    }

    public void ExecuteClose()
    {
        _onClose();
    }

    public override void OnFinalize()
    {
        PopUp?.OnFinalize();
        foreach (var c in Cultures)
        {
            c.OnFinalize();
        }

        foreach (var c in Classes)
        {
            c.OnFinalize();
        }

        Cultures.Clear();
        Classes.Clear();
        base.OnFinalize();
    }
}
