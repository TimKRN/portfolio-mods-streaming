using System;
using System.Collections.Generic;
using EnnemyTroopsRecogniser.Combat;
using EnnemyTroopsRecogniser.Settings;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace EnnemyTroopsRecogniser
{
	public sealed class SubModule : MBSubModuleBase
	{
		internal const string ModId = "EnnemyTroopsRecogniser";
		internal const string ModVersion = "1.0.1";

		private static readonly HashSet<string> Reported = new HashSet<string>();

		protected override void OnSubModuleLoad()
		{
			base.OnSubModuleLoad();
			InformationManager.DisplayMessage(new InformationMessage(
				$"[{ModId}] v{ModVersion} loaded",
				new Color(0.85f, 0.35f, 0.3f)));
		}

		protected override void OnApplicationTick(float dt)
		{
			base.OnApplicationTick(dt);
			EnemyOutlineLogic.Active?.FrameTick();
		}

		public override void OnMissionBehaviorInitialize(Mission mission)
		{
			base.OnMissionBehaviorInitialize(mission);

			try
			{
				if (mission == null || GameNetwork.IsMultiplayer || GameNetwork.IsSessionActive)
				{
					return;
				}

				ModSettings settings = ModSettings.Instance;
				if (settings == null || !settings.Enabled)
				{
					return;
				}

				SceneKind kind = SceneGate.Classify(mission);
				if (!SceneGate.IsAllowed(kind, settings))
				{
					return;
				}

				mission.AddMissionBehavior(new EnemyOutlineLogic(kind));
			}
			catch (Exception ex)
			{
				Report("OnMissionBehaviorInitialize", ex);
			}
		}

		internal static void ShowMessage(string text)
		{
			try
			{
				InformationManager.DisplayMessage(new InformationMessage(
					text,
					new Color(1f, 0.45f, 0.4f)));
			}
			catch (Exception ex)
			{
				Report("ShowMessage", ex);
			}
		}

		internal static void Report(string site, Exception ex)
		{
			try
			{
				if (Reported.Add(site))
				{
					InformationManager.DisplayMessage(new InformationMessage(
						$"[{ModId}] {site}: {ex.GetType().Name}",
						new Color(1f, 0.2f, 0.2f)));
				}
			}
			catch
			{
				// ignored
			}
		}
	}
}
