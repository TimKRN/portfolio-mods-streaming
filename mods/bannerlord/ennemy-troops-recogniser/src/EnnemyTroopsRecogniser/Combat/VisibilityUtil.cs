using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace EnnemyTroopsRecogniser.Combat
{
	internal static class VisibilityUtil
	{
		private const float RayThickness = 0.08f;
		private const float OcclusionSlack = 0.25f;

		internal static bool IsPointVisible(Mission mission, Vec3 cameraOrigin, Vec3 target, Agent owner)
		{
			if (mission == null || owner == null)
			{
				return false;
			}

			float targetDist = cameraOrigin.Distance(target);
			bool firstPerson = IsFirstPerson(mission);
			Agent main = Agent.Main;

			// FPS: ignore the local player body so arms/weapon don't flicker the LOS check.
			// 3rd person: keep the player as a possible occluder.
			// Mount always remains an occluder in both modes.
			int excludeIndex = (firstPerson && main != null) ? main.Index : -1;

			float agentHitDist;
			Agent hitAgent = mission.RayCastForClosestAgent(
				cameraOrigin,
				target,
				excludeIndex,
				RayThickness,
				out agentHitDist);

			if (hitAgent != null
				&& hitAgent != owner
				&& hitAgent != owner.MountAgent
				&& !(firstPerson && main != null && hitAgent == main)
				&& agentHitDist + OcclusionSlack < targetDist)
			{
				return false;
			}

			if (mission.Scene != null
				&& mission.Scene.RayCastForClosestEntityOrTerrain(
					cameraOrigin,
					target,
					out float terrainDist,
					out WeakGameEntity _,
					0.01f,
					BodyFlags.CommonFocusRayCastExcludeFlags)
				&& terrainDist + OcclusionSlack < targetDist)
			{
				return false;
			}

			return true;
		}

		internal static bool IsFirstPerson(Mission mission)
		{
			if (mission != null && mission.CameraIsFirstPerson)
			{
				return true;
			}

			Agent main = Agent.Main;
			return main != null && main.IsActive() && main.HeadCameraMode;
		}
	}
}
