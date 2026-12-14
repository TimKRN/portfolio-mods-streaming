using System;
using System.Linq;
using HarmonyLib;
using HarmonyLib.BUTR.Extensions;
using MCM.Abstractions.Base.Global;
using ArmyCompositionRebalance.Cache;
using ArmyCompositionRebalance.Classification;
using ArmyCompositionRebalance.Localization;
using ArmyCompositionRebalance.Models;
using ArmyCompositionRebalance.Patches;
using ArmyCompositionRebalance.Settings;
using ArmyCompositionRebalance.UI;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace ArmyCompositionRebalance;

public class SubModule : MBSubModuleBase
{
    public const string HarmonyId = "com.armycompositionrebalance";

    private Harmony? _harmony;
    private FluentGlobalSettings? _settings;
    private bool _settingsRegistered;
    private string? _registeredLanguage;

    protected override void OnBeforeInitialModuleScreenSetAsRoot()
    {
        base.OnBeforeInitialModuleScreenSetAsRoot();
        RegisterSettings();
    }

    protected override void OnApplicationTick(float dt)
    {
        base.OnApplicationTick(dt);
        ClassificationUi.Tick(dt);
        CompositionEditorUi.Tick(dt);

        // Fluent MCM freezes labels at register time; rebuild when the player changes language.
        if (_settingsRegistered && !string.Equals(_registeredLanguage, BannerlordConfig.Language, StringComparison.Ordinal))
        {
            RegisterSettings(forceRebuild: true);
        }
    }

    protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
    {
        base.OnGameStart(game, gameStarterObject);
        if (!IsCampaign(game) || gameStarterObject is not CampaignGameStarter)
        {
            return;
        }

        // Ensure settings exist even if main menu registration was skipped.
        RegisterSettings();
        TroopClassificationStore.EnsureLoaded();
        TroopCatalog.Reset();

        var upgradeModel = FindGameModel<PartyTroopUpgradeModel>(gameStarterObject);
        if (upgradeModel != null)
        {
            try
            {
                gameStarterObject.AddModel(new PartyTroopUpgradeDecorator(upgradeModel));
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    $"[ACR] Failed to wrap PartyTroopUpgradeModel: {ex.Message}"));
            }
        }

        var prisonerModel = FindGameModel<PrisonerRecruitmentCalculationModel>(gameStarterObject);
        if (prisonerModel != null)
        {
            try
            {
                gameStarterObject.AddModel(new BlockBanditRecruitmentModel(prisonerModel));
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    $"[ACR] Failed to wrap PrisonerRecruitmentCalculationModel: {ex.Message}"));
            }
        }

        InformationManager.DisplayMessage(new InformationMessage(
            L.T("ACR_Msg_Loaded", "Army Composition Rebalance loaded!"), Colors.Green));
    }

    public override void OnAfterGameInitializationFinished(Game game, object starterObject)
    {
        base.OnAfterGameInitializationFinished(game, starterObject);
        if (!IsCampaign(game))
        {
            return;
        }

        CheckModelLoadOrder(Campaign.Current.Models.PartyTroopUpgradeModel);
        CheckModelLoadOrder(Campaign.Current.Models.PrisonerRecruitmentCalculationModel);

        Campaign.Current.CampaignBehaviorManager.AddBehavior(new CacheVerificationBehavior());
        ApplyHarmonyPatches();
        PartyCompositionCacheManager.ClearAll();
        CacheVerificationBehavior.ResetInitializedFlag();
    }

    public override void OnGameEnd(Game game)
    {
        base.OnGameEnd(game);

        if (_harmony != null)
        {
            _harmony.UnpatchAll(HarmonyId);
            _harmony = null;
        }

        Campaign.Current?.CampaignBehaviorManager.RemoveBehavior<CacheVerificationBehavior>();
        PartyCompositionCacheManager.ClearAll();
        CacheVerificationBehavior.ResetInitializedFlag();
    }

    protected override void OnSubModuleUnloaded()
    {
        base.OnSubModuleUnloaded();
        UnregisterSettings();
    }

    private void UnregisterSettings()
    {
        if (!_settingsRegistered || _settings == null)
        {
            return;
        }

        _settings.Unregister();
        _settings = null;
        _settingsRegistered = false;
        _registeredLanguage = null;
    }

    private void RegisterSettings(bool forceRebuild = false)
    {
        if (_settingsRegistered && !forceRebuild)
        {
            return;
        }

        if (forceRebuild)
        {
            UnregisterSettings();
        }

        try
        {
            var builder = ModSettingsBuilder.Create();
            _settings = builder.BuildAsGlobal();
            _settings.Register();
            _settingsRegistered = true;
            _registeredLanguage = BannerlordConfig.Language;
            TroopClassificationStore.EnsureLoaded();
            // Warm XML catalog so the first menu open is instant.
            TroopCatalog.EnsureLoaded();
            if (!forceRebuild)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    L.T("ACR_Msg_SettingsRegistered", "[ACR] MCM settings registered (Global)."), Colors.Green));
            }
        }
        catch (Exception ex)
        {
            InformationManager.DisplayMessage(new InformationMessage(
                $"[ACR] MCM settings failed: {ex.Message}", Colors.Red));
        }
    }

    private void ApplyHarmonyPatches()
    {
        if (_harmony != null)
        {
            return;
        }

        _harmony = new Harmony(HarmonyId);

        var recruitOriginal = AccessTools2.Method(typeof(RecruitmentCampaignBehavior), "RecruitVolunteersFromNotable");
        var upgradeOriginal = AccessTools2.Method(typeof(PartyUpgraderCampaignBehavior), "UpgradeTroop");
        var recruitPrefix = AccessTools2.Method(typeof(RecruitVolunteersFromNotablePatch), nameof(RecruitVolunteersFromNotablePatch.Prefix));
        var upgradePostfix = AccessTools2.Method(typeof(PartyUpgraderPatch), nameof(PartyUpgraderPatch.Postfix));

        if (recruitOriginal != null && recruitPrefix != null)
        {
            _harmony.Patch(recruitOriginal, prefix: new HarmonyMethod(recruitPrefix));
        }
        else
        {
            InformationManager.DisplayMessage(new InformationMessage(
                "[ACR] Could not patch RecruitVolunteersFromNotable", Colors.Red));
        }

        if (upgradeOriginal != null && upgradePostfix != null)
        {
            _harmony.Patch(upgradeOriginal, postfix: new HarmonyMethod(upgradePostfix));
        }
        else
        {
            InformationManager.DisplayMessage(new InformationMessage(
                "[ACR] Could not patch UpgradeTroop", Colors.Red));
        }
    }

    private static T? FindGameModel<T>(IGameStarter gameStarterObject) where T : GameModel
    {
        foreach (var model in gameStarterObject.Models.Reverse())
        {
            if (model is T typed)
            {
                return typed;
            }
        }

        return null;
    }

    private void CheckModelLoadOrder(GameModel model)
    {
        if (model.GetType().Assembly == GetType().Assembly)
        {
            return;
        }

        var baseType = model.GetType().BaseType;
        if (baseType == null || baseType.IsAbstract)
        {
            return;
        }

        var message = new TextObject(
            "Game Model Error: Please move ArmyCompositionRebalance below "
            + model.GetType().Assembly.GetName().Name
            + " in your load order.");
        InformationManager.DisplayMessage(new InformationMessage(message.ToString(), Colors.Red));
    }

    private static bool IsCampaign(Game game)
    {
        return game.GameType is Campaign campaign && campaign.GameMode == CampaignGameMode.Campaign;
    }
}
