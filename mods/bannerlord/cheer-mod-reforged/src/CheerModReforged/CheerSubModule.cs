using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace CheerModReforged
{
	public class CheerSubModule : MBSubModuleBase
	{
		private static readonly ActionIndexCache[] CheerActions =
		{
			ActionIndexCache.act_cheer_1,
			ActionIndexCache.act_cheer_2,
			ActionIndexCache.act_cheer_3,
			ActionIndexCache.act_cheer_4
		};

		private InputKey _cheerKey = InputKey.V;
		private int _moraleChance = 5;
		private float _moraleAmount = 5f;
		private bool _debug;
		private float _cooldownUntil;
		private bool _waitingToClearActions;

		protected override void OnSubModuleLoad()
		{
			base.OnSubModuleLoad();
			LoadSettings();
		}

		protected override void OnApplicationTick(float dt)
		{
			if (Game.Current == null || Game.Current.CurrentState != Game.State.Running)
			{
				return;
			}

			Mission mission = Mission.Current;
			if (mission == null || mission.Scene == null)
			{
				_cooldownUntil = 0f;
				_waitingToClearActions = false;
				return;
			}

			if (Agent.Main == null)
			{
				return;
			}

			if (_waitingToClearActions && mission.CurrentTime >= _cooldownUntil)
			{
				ClearTeamCheerActions(mission);
				_waitingToClearActions = false;
			}

			if (!Input.IsKeyPressed(_cheerKey))
			{
				return;
			}

			if (mission.Mode != MissionMode.Battle && mission.Mode != MissionMode.Tournament)
			{
				return;
			}

			if (mission.CurrentTime < _cooldownUntil)
			{
				DisplayDebugMessage("Cheer on cooldown");
				return;
			}

			TryTeamCheer(mission);
		}

		private void TryTeamCheer(Mission mission)
		{
			bool boostMorale = MBRandom.RandomInt(1, _moraleChance + 1) == 1;

			foreach (Agent agent in mission.AllAgents)
			{
				if (agent == null || !agent.IsActive() || agent.Team != mission.PlayerTeam)
				{
					continue;
				}

				if (boostMorale && agent.IsAIControlled)
				{
					agent.ChangeMorale(_moraleAmount);
				}

				PlayCheer(agent);
			}

			_cooldownUntil = mission.CurrentTime + 3f;
			_waitingToClearActions = true;
			DisplayDebugMessage("Player team cheer yell");

			if (boostMorale)
			{
				DisplayLocalized("{=cmr_intimidate}The cheers and war cries yelled by you and your men intimidate the enemy.");
				TextObject moraleMsg = new TextObject("{=cmr_morale_boost}Morale boosted by {AMOUNT} for each unit.");
				moraleMsg.SetTextVariable("AMOUNT", (int)_moraleAmount);
				InformationManager.DisplayMessage(new InformationMessage(moraleMsg.ToString()));
				DisplayDebugMessage("Morale boost chance success");
			}
			else
			{
				DisplayDebugMessage("Morale boost chance failed");
			}
		}

		private static void PlayCheer(Agent agent)
		{
			ActionIndexCache action = CheerActions[MBRandom.RandomInt(CheerActions.Length)];
			agent.SetActionChannel(
				1,
				action,
				ignorePriority: false,
				additionalFlags: 0,
				blendWithNextActionFactor: 0f,
				actionSpeed: 1f,
				blendInPeriod: 1f,
				blendOutPeriodToNoAnim: 0.4f,
				startProgress: 0f,
				useLinearSmoothing: false,
				blendOutPeriod: -0.2f,
				actionShift: 0,
				forceFaceMorphRestart: true);
			agent.SetWantsToYell();
		}

		private static void ClearTeamCheerActions(Mission mission)
		{
			foreach (Agent agent in mission.AllAgents)
			{
				if (agent != null && agent.IsActive() && agent.Team == mission.PlayerTeam)
				{
					agent.SetActionChannel(1, ActionIndexCache.act_none, ignorePriority: true);
				}
			}
		}

		private void LoadSettings()
		{
			try
			{
				string moduleRoot = Path.GetFullPath(Path.Combine(
					Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? ".",
					"..",
					".."));
				string settingsPath = Path.Combine(moduleRoot, "Settings.cfg");
				if (!File.Exists(settingsPath))
				{
					DisplayDebugMessage("Settings.cfg missing, using defaults");
					return;
				}

				foreach (string rawLine in File.ReadAllLines(settingsPath))
				{
					string line = rawLine.Trim();
					if (line.Length == 0 || line.StartsWith("//", StringComparison.Ordinal) || !line.Contains("="))
					{
						continue;
					}

					string[] parts = line.Split(new[] { '=' }, 2);
					string key = parts[0].Trim();
					string value = parts[1].Trim();

					switch (key)
					{
						case "CheerKey":
							_cheerKey = (InputKey)int.Parse(value);
							break;
						case "MoraleChance":
							_moraleChance = Math.Max(1, int.Parse(value));
							break;
						case "MoraleAmount":
							_moraleAmount = Math.Max(0f, float.Parse(value, CultureInfo.InvariantCulture));
							break;
						case "Debug":
							_debug = bool.Parse(value);
							break;
					}
				}

				DisplayDebugMessage($"cheerKey={_cheerKey}, moraleChance={_moraleChance}, moraleAmount={_moraleAmount}, debug={_debug}");
			}
			catch (Exception ex)
			{
				InformationManager.DisplayMessage(new InformationMessage(
					"[CheerModReforged] Failed to load Settings.cfg: " + ex.Message,
					Colors.Red));
			}
		}

		private static void DisplayLocalized(string textObjectIdWithFallback)
		{
			InformationManager.DisplayMessage(new InformationMessage(new TextObject(textObjectIdWithFallback).ToString()));
		}

		private void DisplayDebugMessage(string msg)
		{
			if (_debug)
			{
				InformationManager.DisplayMessage(new InformationMessage("[DEBUG] " + msg, Colors.Red));
			}
		}
	}
}
