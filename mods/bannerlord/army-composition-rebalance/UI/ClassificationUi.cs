using System;
using ArmyCompositionRebalance.Classification;
using ArmyCompositionRebalance.Localization;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace ArmyCompositionRebalance.UI;

/// <summary>
/// Opens the classification UI safely:
/// - Never opens synchronously from an MCM button (that freezes Options).
/// - Defers to the next frames, closes Options first, then opens.
/// - Campaign: GlobalLayer overlay (PushScreen over the map was freezing).
/// - Main menu: PushScreen.
/// </summary>
internal static class ClassificationUi
{
    private static ClassificationGlobalLayer? _overlay;
    private static ClassificationScreen? _screen;
    private static bool _pendingOpen;
    private static int _openCooldownFrames;

    public static void TryOpen()
    {
        // MCM Fluent buttons invoke this while Options is still the active UI.
        // Opening a screen/layer in that stack freezes the game; defer instead.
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
            if (ScreenManager.TopScreen is ClassificationScreen)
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

            _overlay?.TickPortraits();
        }
        catch
        {
            // Never let UI work take down the game loop.
        }
    }

    private static void ProcessPendingOpen()
    {
        // Give Options one frame to finish the button callback, then dismiss it.
        if (_openCooldownFrames < 1)
        {
            _openCooldownFrames++;
            return;
        }

        if (TryCloseOptionsScreens())
        {
            // Wait until Options is fully gone before pushing our UI.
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
        if (top == null || top is ClassificationScreen)
        {
            return false;
        }

        var name = top.GetType().Name;
        // Bannerlord / MCM options screens (GauntletOptionsScreen, OptionsScreen, …).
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
            TroopClassificationStore.EnsureLoaded();
            CharacterResolver.Invalidate();
            TroopCatalog.EnsureLoaded();

            if (Campaign.Current != null)
            {
                OpenOverlay(liteMode: false);
            }
            else
            {
                _screen = new ClassificationScreen(Close, liteMode: true);
                ScreenManager.PushScreen(_screen);
                InformationManager.DisplayMessage(new InformationMessage(
                    L.T(
                        "ACR_ClassificationLiteNotice",
                        "[ACR] Classification opened in lite mode (main menu). Open it from a campaign for portraits, skills and weapons."),
                    Colors.Yellow));
            }
        }
        catch (Exception ex)
        {
            Close();
            InformationManager.DisplayMessage(new InformationMessage(
                $"[ACR] Classification menu failed: {ex.Message}",
                Colors.Red));
        }
    }

    private static void OpenOverlay(bool liteMode)
    {
        var vm = new ClassificationMenuVM(Close, liteMode);
        var layer = CreateLayer(vm);
        _overlay = new ClassificationGlobalLayer(layer, vm);
        ScreenManager.AddGlobalLayer(_overlay, true);
        ScreenManager.TrySetFocus(layer);
        InformationManager.DisplayMessage(new InformationMessage(
            L.T("ACR_ClassificationOverlayHint", "[ACR] Classification opened (campaign overlay)."),
            Colors.Green));
    }

    internal static GauntletLayer CreateLayer(ClassificationMenuVM vm)
    {
        var layer = new GauntletLayer("ACRClassificationLayer", 200, false)
        {
            IsFocusLayer = true
        };
        layer.InputRestrictions.SetInputRestrictions();
        layer.LoadMovie("ACRClassificationScreen", vm);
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

internal sealed class ClassificationGlobalLayer : GlobalLayer
{
    private readonly ClassificationMenuVM _vm;
    private readonly GauntletLayer _gauntlet;

    public ClassificationGlobalLayer(GauntletLayer layer, ClassificationMenuVM vm)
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
            if (_vm.PopUp is { IsOpen: true })
            {
                _vm.PopUp.ExecuteCancel();
            }
            else
            {
                ClassificationUi.Close();
            }
        }
    }

    public void TickPortraits()
    {
        if (_vm.PopUp is { IsOpen: true })
        {
            _vm.PopUp.TickPortraits(2);
        }
    }

    public void FinalizeLayer()
    {
        _vm.OnFinalize();
    }
}
