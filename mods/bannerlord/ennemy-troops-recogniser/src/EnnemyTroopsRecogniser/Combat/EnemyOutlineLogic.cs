using System;
using System.Collections.Generic;
using EnnemyTroopsRecogniser.Settings;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace EnnemyTroopsRecogniser.Combat
{
	internal sealed class EnemyOutlineLogic : MissionLogic
	{
		private const float RefreshIntervalSeconds = 0.18f;

		internal static EnemyOutlineLogic Active;

		private readonly SceneKind _sceneKind;
		private readonly OutlineStateTracker<Agent> _tracker = new OutlineStateTracker<Agent>();
		private readonly RingMarkerTracker _ringMarkers = new RingMarkerTracker();
		private readonly List<(Agent agent, float distSq)> _candidates = new List<(Agent, float)>(256);
		private readonly List<(Agent agent, uint colour)> _markerTargets = new List<(Agent, uint)>(128);

		private float _timer;
		private bool _runtimeEnabled = true;
		private bool _ended;
		private bool _dirty = true;
		private bool _useRingMarkers;
		private bool _allowXrayMarkers;
		private RingAnchor _ringAnchor = RingAnchor.Torso;
		private PlayerCombatState _lastCombatState = PlayerCombatState.Melee;

		internal EnemyOutlineLogic(SceneKind sceneKind)
		{
			_sceneKind = sceneKind;
		}

		public override void AfterStart()
		{
			base.AfterStart();
			Active = this;
			_runtimeEnabled = true;
		}

		internal void FrameTick()
		{
			if (_ended)
			{
				return;
			}

			try
			{
				ModSettings settings = ModSettings.Instance;
				InputKey? toggleKey = settings?.GetToggleKey();
				if (toggleKey == null || Mission == null || Mission != Mission.Current)
				{
					return;
				}

				IInputContext input = Mission.InputManager;
				if (input == null || !input.IsKeyPressed(toggleKey.Value))
				{
					return;
				}

				_runtimeEnabled = !_runtimeEnabled;
				_dirty = true;

				if (settings.ShowToggleMessage)
				{
					SubModule.ShowMessage(_runtimeEnabled
						? new TextObject("{=etr_msg_on}Ennemy Troops Recogniser: outlines enabled").ToString()
						: new TextObject("{=etr_msg_off}Ennemy Troops Recogniser: outlines disabled").ToString());
				}
			}
			catch (Exception ex)
			{
				SubModule.Report("FrameTick", ex);
			}
		}

		public override void OnMissionTick(float dt)
		{
			if (_ended)
			{
				return;
			}

			try
			{
				PlayerCombatState combatState = PlayerCombatUtil.GetCombatState(Agent.Main);
				if (combatState != _lastCombatState)
				{
					_lastCombatState = combatState;
					_dirty = true;
				}

				_timer += dt;
				if (_dirty || _timer >= RefreshIntervalSeconds)
				{
					_timer = 0f;
					_dirty = false;
					Refresh();
				}
				else if (_useRingMarkers && _markerTargets.Count > 0 && Mission != null)
				{
					// Keep rings glued between selection refreshes.
					_ringMarkers.Tick(
						Mission,
						Mission.GetCameraFrame().origin,
						_markerTargets,
						_allowXrayMarkers,
						_ringAnchor);
				}
			}
			catch (Exception ex)
			{
				SubModule.Report("OnMissionTick", ex);
			}
		}

		private void Refresh()
		{
			ModSettings settings = ModSettings.Instance;
			if (settings == null
				|| !settings.Enabled
				|| !_runtimeEnabled
				|| !SceneGate.IsAllowed(_sceneKind, settings)
				|| Mission?.PlayerTeam == null)
			{
				_tracker.ClearAll(TurnOff);
				_ringMarkers.Clear();
				_markerTargets.Clear();
				_useRingMarkers = false;
				return;
			}

			Agent main = Agent.Main;
			string mode = settings.GetEffectiveVisualModeId(main);
			bool useBody = mode == "BodyContour" || mode == "Both" || mode == "BodyAndHead";
			bool useRing = mode == "TorsoRing" || mode == "HeadRing"
				|| mode == "Both" || mode == "BodyAndHead";
			_ringAnchor = (mode == "HeadRing" || mode == "BodyAndHead")
				? RingAnchor.Head
				: RingAnchor.Torso;
			_useRingMarkers = useRing;
			_allowXrayMarkers = settings.ShowThroughGeometry;
			Team playerTeam = Mission.PlayerTeam;
			Vec3 distanceOrigin = (main != null && main.IsActive())
				? main.Position
				: Mission.GetCameraFrame().origin;
			Vec3 cameraOrigin = Mission.GetCameraFrame().origin;

			float outlineDistance = settings.GetEffectiveOutlineDistance(main);
			float limitSq = outlineDistance * outlineDistance;
			int cap = settings.GetOutlineCap();
			bool outlineFleeing = settings.OutlineFleeing;
			bool outlineHorses = settings.OutlineHorses;
			uint colour = settings.GetOutlineColourValue();
			uint fleeColour = settings.GetFleeingOutlineColourValue();
			bool allowXray = settings.ShowThroughGeometry;

			_candidates.Clear();
			_markerTargets.Clear();
			_tracker.Begin();

			List<Team> teams = Mission.Teams;
			for (int t = 0; t < teams.Count; t++)
			{
				Team team = teams[t];
				if (team == null || team == playerTeam || !team.IsEnemyOf(playerTeam))
				{
					continue;
				}

				MBReadOnlyList<Agent> agents = team.ActiveAgents;
				for (int i = 0; i < agents.Count; i++)
				{
					Agent agent = agents[i];
					if (agent == null || !agent.IsActive() || !agent.IsHuman)
					{
						continue;
					}

					if (agent.IsRunningAway && !outlineFleeing)
					{
						continue;
					}

					float distSq = agent.Position.DistanceSquared(distanceOrigin);
					if (distSq <= limitSq)
					{
						_candidates.Add((agent, distSq));
					}
				}
			}

			if (_candidates.Count > cap)
			{
				_candidates.Sort((a, b) => a.distSq.CompareTo(b.distSq));
				_candidates.RemoveRange(cap, _candidates.Count - cap);
			}

			for (int i = 0; i < _candidates.Count; i++)
			{
				Agent agent = _candidates[i].agent;
				uint agentColour = agent.IsRunningAway ? fleeColour : colour;

				if (useRing)
				{
					_markerTargets.Add((agent, agentColour));
				}

				if (!useBody)
				{
					continue;
				}

				if (!allowXray
					&& !VisibilityUtil.IsPointVisible(Mission, cameraOrigin, agent.GetChestGlobalPosition(), agent))
				{
					continue;
				}

				int kind = agent.IsRunningAway ? 1 : 0;
				_tracker.Want(agent, kind);

				if (outlineHorses)
				{
					Agent mount = agent.MountAgent;
					if (mount != null && mount.IsActive())
					{
						_tracker.Want(mount, kind);
					}
				}
			}

			if (useBody)
			{
				_tracker.Commit(
					(agent, kind) => TurnOn(agent, kind == 1 ? fleeColour : colour),
					TurnOff);
			}
			else
			{
				_tracker.ClearAll(TurnOff);
			}

			if (useRing)
			{
				_ringMarkers.Tick(Mission, cameraOrigin, _markerTargets, allowXray, _ringAnchor);
			}
			else
			{
				_ringMarkers.Clear();
			}
		}

		private static void TurnOn(Agent agent, uint colour)
		{
			try
			{
				agent?.AgentVisuals?.SetContourColor(colour, true);
			}
			catch (Exception ex)
			{
				SubModule.Report("TurnOn", ex);
			}
		}

		private static void TurnOff(Agent agent)
		{
			try
			{
				agent?.AgentVisuals?.SetContourColor(null, true);
			}
			catch (Exception ex)
			{
				SubModule.Report("TurnOff", ex);
			}
		}

		public override void OnAgentRemoved(Agent affectedAgent, Agent affectorAgent, AgentState agentState, KillingBlow blow)
		{
			try
			{
				if (_tracker.Remove(affectedAgent))
				{
					TurnOff(affectedAgent);
					_dirty = true;
				}
			}
			catch (Exception ex)
			{
				SubModule.Report("OnAgentRemoved", ex);
			}
		}

		public override void OnAgentTeamChanged(Team prevTeam, Team newTeam, Agent agent)
		{
			try
			{
				if (_tracker.Remove(agent))
				{
					TurnOff(agent);
					_dirty = true;
				}
			}
			catch (Exception ex)
			{
				SubModule.Report("OnAgentTeamChanged", ex);
			}
		}

		public override void OnEndMissionInternal()
		{
			Cleanup();
			base.OnEndMissionInternal();
		}

		public override void OnRemoveBehavior()
		{
			Cleanup();
			base.OnRemoveBehavior();
		}

		private void Cleanup()
		{
			try
			{
				if (Active == this)
				{
					Active = null;
				}

				if (!_ended)
				{
					_ended = true;
					_tracker.ClearAll(TurnOff);
					_ringMarkers.Clear();
					_markerTargets.Clear();
					_useRingMarkers = false;
				}
			}
			catch (Exception ex)
			{
				SubModule.Report("Cleanup", ex);
			}
		}
	}
}
