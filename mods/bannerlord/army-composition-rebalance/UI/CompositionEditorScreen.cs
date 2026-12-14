using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.ScreenSystem;

namespace ArmyCompositionRebalance.UI;

internal sealed class CompositionEditorScreen : ScreenBase
{
    private readonly System.Action _onClose;
    private CompositionEditorVM? _dataSource;
    private GauntletLayer? _layer;

    public CompositionEditorScreen(System.Action onClose)
    {
        _onClose = onClose;
    }

    protected override void OnInitialize()
    {
        base.OnInitialize();
        Settings.SettingsData.EnsureDefaults();
        _dataSource = new CompositionEditorVM(_onClose);
        _layer = CompositionEditorUi.CreateLayer(_dataSource);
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
        if (_layer != null && _layer.Input.IsHotKeyReleased("Exit"))
        {
            _onClose();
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
