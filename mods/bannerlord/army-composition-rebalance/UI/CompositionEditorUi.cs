using System;
using ArmyCompositionRebalance.Localization;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace ArmyCompositionRebalance.UI;

/// <summary>
/// Opens the composition % editor safely (deferred from MCM, overlay in campaign).
/// </summary>
internal static class CompositionEditorUi
{
    private static CompositionEditorGlobalLayer? _overlay;
    private static CompositionEditorScreen? _screen;
    private static bool _pendingOpen;
    private static int _openCooldownFrames;

    public static void TryOpen()
    {
        if (_overlay != null || _screen != null || _pendingOpen)
        {
            return;
        }

        _pendingOpen = true;
        _openCooldownFrames = 0;
    }

    public static void Close()
    {
        if (_overlay != null)
        {
            ScreenManager.RemoveGlobalLayer(_overlay);
            _overlay.FinalizeLayer();
            _overlay = null;
        }

        if (_screen != null)
        {
            _screen = null;
            if (ScreenManager.TopScreen is CompositionEditorScreen)
            {
                ScreenManager.PopScreen();
            }
        }
    }

    public static void Tick(float dt)
    {
        try
        {
            if (_pendingOpen)
            {
                ProcessPendingOpen();
            }
        }
        catch
        {
            // ignore
        }
    }

    private static void ProcessPendingOpen()
    {
        if (_openCooldownFrames < 1)
        {
            _openCooldownFrames++;
            return;
        }

        if (TryCloseOptionsScreens())
        {
            _openCooldownFrames = 0;
            return;
        }

        if (_openCooldownFrames < 2)
        {
            _openCooldownFrames++;
            return;
        }

        _pendingOpen = false;
        _openCooldownFrames = 0;
        OpenNow();
    }

    private static bool TryCloseOptionsScreens()
    {
        var top = ScreenManager.TopScreen;
        if (top == null || top is CompositionEditorScreen || top is ClassificationScreen)
        {
            return false;
        }

        var name = top.GetType().Name;
        if (name.IndexOf("Option", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return false;
        }

        try
        {
            ScreenManager.PopScreen();
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static void OpenNow()
    {
        if (_overlay != null || _screen != null)
        {
            return;
        }

        try
        {
            Settings.SettingsData.EnsureDefaults();
            if (Campaign.Current != null)
            {
                var vm = new CompositionEditorVM(Close);
                var layer = CreateLayer(vm);
                _overlay = new CompositionEditorGlobalLayer(layer, vm);
                ScreenManager.AddGlobalLayer(_overlay, true);
                ScreenManager.TrySetFocus(layer);
            }
            else
            {
                _screen = new CompositionEditorScreen(Close);
                ScreenManager.PushScreen(_screen);
            }

            InformationManager.DisplayMessage(new InformationMessage(
                L.T("ACR_CompositionEditorOpened", "[ACR] Composition editor opened."),
                Colors.Green));
        }
        catch (Exception ex)
        {
            Close();
            InformationManager.DisplayMessage(new InformationMessage(
                $"[ACR] Composition editor failed: {ex.Message}",
                Colors.Red));
        }
    }

    internal static GauntletLayer CreateLayer(CompositionEditorVM vm)
    {
        var layer = new GauntletLayer("ACRCompositionEditorLayer", 200, false)
        {
            IsFocusLayer = true
        };
        layer.InputRestrictions.SetInputRestrictions();
        layer.LoadMovie("ACRCompositionEditor", vm);
        try
        {
            layer.Input.RegisterHotKeyCategory(HotKeyManager.GetCategory("GenericPanelGameKeyCategory"));
        }
        catch
        {
            // optional
        }

        return layer;
    }
}

internal sealed class CompositionEditorGlobalLayer : GlobalLayer
{
    private readonly CompositionEditorVM _vm;
    private readonly GauntletLayer _gauntlet;

    public CompositionEditorGlobalLayer(GauntletLayer layer, CompositionEditorVM vm)
    {
        _gauntlet = layer;
        _vm = vm;
        Layer = layer;
    }

    protected override void OnTick(float dt)
    {
        base.OnTick(dt);
        if (_gauntlet.Input.IsHotKeyReleased("Exit"))
        {
            CompositionEditorUi.Close();
        }
    }

    public void FinalizeLayer()
    {
        _vm.OnFinalize();
    }
}
