using System;
using System.Collections.Generic;
using EnnemyTroopsRecogniser.Settings;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace EnnemyTroopsRecogniser.Combat
{
	internal static class SceneGate
	{
		private static readonly string[] StealthOrIndoorBehaviours =
		{
			"StealthAreaMissionLogic",
			"StealthMissionController",
			"StealthFailCounterMissionLogic",
			"StealthPatrolPointMissionLogic",
			"DisguiseMissionLogic",
			"PrisonBreakMissionController",
			"IndoorMissionController"
		};

		private static readonly string[] ArenaOrTournamentBehaviours =
		{
			"ArenaPracticeFightMissionController",
			"ArenaDuelMissionController",
			"ArenaDuelMissionBehavior",
			"TournamentBehavior"
		};

		private static readonly string[] HideoutBehaviours =
		{
			"HideoutMissionController",
			"HideoutCinematicController"
		};

		internal static SceneKind Classify(Mission mission)
		{
			if (mission == null)
			{
				return SceneKind.Unsupported;
			}

			HashSet<string> behaviours = CollectBehaviourNames(mission);

			if (ContainsAny(behaviours, StealthOrIndoorBehaviours) || mission.Mode == MissionMode.Stealth)
			{
				return SceneKind.StealthOrIndoor;
			}

			if (ContainsAny(behaviours, ArenaOrTournamentBehaviours)
				|| mission.Mode == MissionMode.Tournament
				|| mission.Mode == MissionMode.Duel)
			{
				return SceneKind.TournamentOrArena;
			}

			if (mission.IsNavalBattle || mission.IsNavalRaidBattle)
			{
				return SceneKind.NavalBattle;
			}

			if (mission.IsSiegeBattle)
			{
				return SceneKind.Siege;
			}

			if (ContainsAny(behaviours, HideoutBehaviours)
				|| (mission.SceneName != null && mission.SceneName.IndexOf("hideout", StringComparison.OrdinalIgnoreCase) >= 0))
			{
				return SceneKind.Hideout;
			}

			if (IsCustomBattleGame())
			{
				return SceneKind.CustomBattle;
			}

			if (mission.IsFieldBattle || mission.Mode == MissionMode.Battle)
			{
				return SceneKind.FieldBattle;
			}

			if (mission.Mode == MissionMode.Conversation
				|| mission.Mode == MissionMode.Barter
				|| mission.Mode == MissionMode.CutScene
				|| mission.Mode == MissionMode.Benchmark
				|| mission.Mode == MissionMode.Replay)
			{
				return SceneKind.Unsupported;
			}

			return SceneKind.OtherCombat;
		}

		internal static bool IsAllowed(SceneKind kind, ModSettings settings)
		{
			if (settings == null || !settings.Enabled)
			{
				return false;
			}

			switch (kind)
			{
				case SceneKind.FieldBattle: return settings.InFieldBattles;
				case SceneKind.Siege: return settings.InSieges;
				case SceneKind.NavalBattle: return settings.InNavalBattles;
				case SceneKind.Hideout: return settings.InHideouts;
				case SceneKind.TournamentOrArena: return settings.InTournamentsAndArenas;
				case SceneKind.StealthOrIndoor: return settings.InStealthAndIndoor;
				case SceneKind.CustomBattle: return settings.InCustomBattle;
				case SceneKind.OtherCombat: return settings.InOtherCombat;
				default: return false;
			}
		}

		private static bool IsCustomBattleGame()
		{
			Game game = Game.Current;
			object gameType = game?.GameType;
			Type type = gameType?.GetType();
			while (type != null)
			{
				if (type.Name == "CustomGame")
				{
					return true;
				}

				type = type.BaseType;
			}

			return false;
		}

		private static HashSet<string> CollectBehaviourNames(Mission mission)
		{
			var names = new HashSet<string>(StringComparer.Ordinal);
			foreach (MissionBehavior behaviour in mission.MissionBehaviors)
			{
				if (behaviour != null)
				{
					names.Add(behaviour.GetType().Name);
				}
			}

			return names;
		}

		private static bool ContainsAny(HashSet<string> set, string[] candidates)
		{
			for (int i = 0; i < candidates.Length; i++)
			{
				if (set.Contains(candidates[i]))
				{
					return true;
				}
			}

			return false;
		}
	}
}
