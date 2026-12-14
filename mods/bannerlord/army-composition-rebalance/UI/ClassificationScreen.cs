using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.ScreenSystem;

namespace ArmyCompositionRebalance.UI;

internal sealed class ClassificationScreen : ScreenBase
{
    private readonly System.Action _onClose;
    private readonly bool _liteMode;
    private ClassificationMenuVM? _dataSource;
    private GauntletLayer? _layer;

    public ClassificationScreen(System.Action onClose, bool liteMode = false)
    {
        _onClose = onClose;
        _liteMode = liteMode;
    }

    protected override void OnInitialize()
    {
        base.OnInitialize();
        Classification.TroopClassificationStore.EnsureLoaded();
        Classification.TroopCatalog.EnsureLoaded();

        _dataSource = new ClassificationMenuVM(_onClose, _liteMode);
        _layer = ClassificationUi.CreateLayer(_dataSource);
        AddLayer(_layer);
    }

    protected override void OnActivate()
    {
        base.OnActivate();
        if (_layer != null)
        {
            ScreenManager.TrySetFocus(_layer);
        }
    }

    protected override void OnFrameTick(float dt)
    {
        base.OnFrameTick(dt);
        try
        {
            if (!_liteMode && _dataSource?.PopUp is { IsOpen: true })
            {
                _dataSource.PopUp.TickPortraits(2);
            }
        }
        catch
        {
            // ignore portrait failures
        }

        if (_layer != null && _layer.Input.IsHotKeyReleased("Exit"))
        {
            if (_dataSource?.PopUp is { IsOpen: true })
            {
                _dataSource.PopUp.ExecuteCancel();
            }
            else
            {
                _onClose();
            }
        }
    }

    protected override void OnDeactivate()
    {
        base.OnDeactivate();
        if (_layer != null)
        {
            _layer.IsFocusLayer = false;
            ScreenManager.TryLoseFocus(_layer);
        }
    }

    protected override void OnFinalize()
    {
        base.OnFinalize();
        if (_layer != null)
        {
            RemoveLayer(_layer);
        }

        _dataSource?.OnFinalize();
        _dataSource = null;
        _layer = null;
    }
}
