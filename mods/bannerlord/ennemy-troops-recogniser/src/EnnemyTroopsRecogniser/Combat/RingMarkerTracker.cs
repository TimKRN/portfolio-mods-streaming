using System;
using System.Collections.Generic;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace EnnemyTroopsRecogniser.Combat
{
	/// <summary>
	/// Hollow ring on torso or head, drawn without depth test so gear does not bury it.
	/// Gated by lenient LOS (other agents + static terrain).
	/// </summary>
	internal sealed class RingMarkerTracker
	{
		private const int Segments = 28;
		private const int LosFailTolerance = 4;

		private readonly Dictionary<int, MarkerSlot> _slots = new Dictionary<int, MarkerSlot>(128);
		private RingAnchor _anchor = RingAnchor.Torso;

		private struct MarkerSlot
		{
			public GameEntity Entity;
			public Mesh Mesh;
			public uint Colour;
			public int LosFailStreak;
			public bool Visible;
		}

		private struct RingStyle
		{
			public float OuterRadius;
			public float InnerRadius;
			public float MarkerScale;
			public float SurfaceOffset;
		}

		private static RingStyle StyleFor(RingAnchor anchor)
		{
			if (anchor == RingAnchor.Head)
			{
				return new RingStyle
				{
					OuterRadius = 0.14f,
					InnerRadius = 0.10f,
					MarkerScale = 0.95f,
					SurfaceOffset = 0.16f
				};
			}

			return new RingStyle
			{
				OuterRadius = 0.18f,
				InnerRadius = 0.13f,
				MarkerScale = 0.95f,
				SurfaceOffset = 0.22f
			};
		}

		internal void Clear()
		{
			foreach (KeyValuePair<int, MarkerSlot> pair in _slots)
			{
				SafeRemove(pair.Value.Entity);
			}

			_slots.Clear();
		}

		internal void Tick(
			Mission mission,
			Vec3 cameraOrigin,
			List<(Agent agent, uint colour)> targets,
			bool allowXray,
			RingAnchor anchor)
		{
			if (mission?.Scene == null)
			{
				Clear();
				return;
			}

			if (_anchor != anchor)
			{
				Clear();
				_anchor = anchor;
			}

			RingStyle style = StyleFor(_anchor);
			HashSet<int> alive = new HashSet<int>();

			for (int t = 0; t < targets.Count; t++)
			{
				Agent agent = targets[t].agent;
				uint colour = targets[t].colour;
				if (agent == null || !agent.IsActive() || !agent.IsHuman)
				{
					continue;
				}

				if (!TryGetAnchorCenter(agent, cameraOrigin, _anchor, style.SurfaceOffset, out Vec3 world))
				{
					continue;
				}

				int id = agent.Index;
				alive.Add(id);

				bool losOk = allowXray || IsMarkerLosOk(mission, cameraOrigin, world, agent);

				if (!_slots.TryGetValue(id, out MarkerSlot slot) || slot.Entity == null)
				{
					if (!losOk)
					{
						continue;
					}

					Mesh mesh;
					GameEntity entity = CreateMarker(mission.Scene, colour, style, out mesh);
					if (entity == null)
					{
						continue;
					}

					slot = new MarkerSlot
					{
						Entity = entity,
						Mesh = mesh,
						Colour = colour,
						LosFailStreak = 0,
						Visible = true
					};
					_slots[id] = slot;
					UpdateFrame(slot.Entity, world, style.MarkerScale);
					continue;
				}

				if (slot.Colour != colour)
				{
					ApplyColour(slot.Mesh, colour);
					slot.Colour = colour;
				}

				if (losOk)
				{
					slot.LosFailStreak = 0;
					if (!slot.Visible)
					{
						SetVisible(slot.Entity, true);
						slot.Visible = true;
					}
				}
				else
				{
					slot.LosFailStreak++;
					if (slot.Visible && slot.LosFailStreak >= LosFailTolerance)
					{
						SetVisible(slot.Entity, false);
						slot.Visible = false;
					}
				}

				if (slot.Visible)
				{
					UpdateFrame(slot.Entity, world, style.MarkerScale);
				}

				_slots[id] = slot;
			}

			List<int> remove = null;
			foreach (KeyValuePair<int, MarkerSlot> pair in _slots)
			{
				if (alive.Contains(pair.Key))
				{
					continue;
				}

				if (remove == null)
				{
					remove = new List<int>();
				}

				remove.Add(pair.Key);
				SafeRemove(pair.Value.Entity);
			}

			if (remove != null)
			{
				for (int i = 0; i < remove.Count; i++)
				{
					_slots.Remove(remove[i]);
				}
			}
		}

		private static bool TryGetAnchorCenter(
			Agent agent,
			Vec3 cameraOrigin,
			RingAnchor anchor,
			float surfaceOffset,
			out Vec3 world)
		{
			world = Vec3.Zero;
			try
			{
				world = anchor == RingAnchor.Head
					? agent.GetEyeGlobalPosition()
					: agent.GetChestGlobalPosition();

				Vec3 toCam = cameraOrigin - world;
				float len = toCam.Length;
				if (len > 0.001f)
				{
					world += (toCam / len) * surfaceOffset;
				}

				return true;
			}
			catch
			{
				return false;
			}
		}

		private static bool IsMarkerLosOk(Mission mission, Vec3 cameraOrigin, Vec3 markerWorld, Agent owner)
		{
			if (mission == null || owner == null)
			{
				return false;
			}

			float targetDist = cameraOrigin.Distance(markerWorld);
			bool firstPerson = VisibilityUtil.IsFirstPerson(mission);
			Agent main = Agent.Main;
			int excludeIndex = (firstPerson && main != null) ? main.Index : -1;

			float agentHitDist;
			Agent hitAgent = mission.RayCastForClosestAgent(
				cameraOrigin,
				markerWorld,
				excludeIndex,
				0.12f,
				out agentHitDist);

			if (hitAgent != null
				&& hitAgent != owner
				&& hitAgent != owner.MountAgent
				&& !(firstPerson && main != null && hitAgent == main)
				&& agentHitDist + 0.35f < targetDist)
			{
				return false;
			}

			if (mission.Scene == null)
			{
				return true;
			}

			BodyFlags flags = BodyFlags.CommonFocusRayCastExcludeFlags
				| BodyFlags.Dynamic
				| BodyFlags.Moveable
				| BodyFlags.DroppedItem;

			if (mission.Scene.RayCastForClosestEntityOrTerrain(
					cameraOrigin,
					markerWorld,
					out float terrainDist,
					out WeakGameEntity _,
					0.01f,
					flags)
				&& terrainDist + 0.35f < targetDist)
			{
				return false;
			}

			return true;
		}

		private static GameEntity CreateMarker(Scene scene, uint colour, RingStyle style, out Mesh meshOut)
		{
			meshOut = null;
			try
			{
				GameEntity entity = GameEntity.CreateEmpty(scene, true, true, true);
				if (entity == null)
				{
					return null;
				}

				Mesh mesh = BuildHollowRing(style.OuterRadius, style.InnerRadius, colour);
				if (mesh == null)
				{
					SafeRemove(entity);
					return null;
				}

				entity.AddMesh(mesh, true);
				try { entity.SetVisibilityExcludeParents(true); } catch { }
				try { entity.SetDoNotCheckVisibility(true); } catch { }
				try { entity.SetReadyToRender(true); } catch { }
				try { entity.SetCullMode(MBMeshCullingMode.None); } catch { }

				meshOut = mesh;
				return entity;
			}
			catch (Exception ex)
			{
				SubModule.Report("RingMarker.Create", ex);
				return null;
			}
		}

		private static void UpdateFrame(GameEntity entity, Vec3 world, float markerScale)
		{
			if (entity == null)
			{
				return;
			}

			try
			{
				MatrixFrame frame = MatrixFrame.Identity;
				frame.origin = world;
				frame.rotation.ApplyScaleLocal(markerScale);
				entity.SetGlobalFrame(in frame, true);
			}
			catch { }
		}

		private static void SetVisible(GameEntity entity, bool visible)
		{
			if (entity == null)
			{
				return;
			}

			try { entity.SetVisibilityExcludeParents(visible); }
			catch { }
		}

		private static void ApplyColour(Mesh mesh, uint colour)
		{
			if (mesh == null)
			{
				return;
			}

			try { mesh.Color = colour; } catch { }
			try { mesh.Color2 = colour; } catch { }
		}

		private static Mesh BuildHollowRing(float outerRadius, float innerRadius, uint argb)
		{
			try
			{
				Mesh mesh = Mesh.CreateMesh(true);
				if (mesh == null)
				{
					return null;
				}

				try
				{
					Material mat = Material.GetDefaultMaterial();
					if (mat != null)
					{
						Material copy = mat.CreateCopy();
						try { copy.UsingSunLight = false; } catch { }
						try { copy.UsingDynamicLight = false; } catch { }
						try { copy.UsingSpecular = false; } catch { }
						try
						{
							copy.Flags = MaterialFlags.TwoSided
								| MaterialFlags.DontCastShadow
								| MaterialFlags.NoDepthTest
								| MaterialFlags.NoModifyDepthBuffer
								| MaterialFlags.DontDrawToDepthRenderTarget
								| MaterialFlags.RequiresForwardRendering
								| MaterialFlags.RenderOrderPlus_7;
						}
						catch
						{
							try
							{
								copy.Flags = MaterialFlags.TwoSided
									| MaterialFlags.DontCastShadow
									| MaterialFlags.NoDepthTest;
							}
							catch { }
						}

						mesh.SetMaterial(copy);
					}
				}
				catch { }

				UIntPtr lockHandle = mesh.LockEditDataWrite();
				try
				{
					Vec3 normal = new Vec3(0f, 0f, 1f);
					Vec2 uv = new Vec2(0.5f, 0.5f);
					int[] outer = new int[Segments];
					int[] inner = new int[Segments];

					for (int i = 0; i < Segments; i++)
					{
						float a = (float)(i * (Math.PI * 2.0 / Segments));
						float cos = (float)Math.Cos(a);
						float sin = (float)Math.Sin(a);
						outer[i] = mesh.AddFaceCorner(
							new Vec3(cos * outerRadius, sin * outerRadius, 0f),
							normal, uv, argb, lockHandle);
						inner[i] = mesh.AddFaceCorner(
							new Vec3(cos * innerRadius, sin * innerRadius, 0f),
							normal, uv, argb, lockHandle);
					}

					for (int i = 0; i < Segments; i++)
					{
						int next = (i + 1) % Segments;
						mesh.AddFace(outer[i], outer[next], inner[next], lockHandle);
						mesh.AddFace(outer[i], inner[next], inner[i], lockHandle);
					}
				}
				finally
				{
					mesh.UnlockEditDataWrite(lockHandle);
				}

				try { mesh.RecomputeBoundingBox(); } catch { }
				try { mesh.Billboard = BillboardType.Full; } catch { }
				ApplyColour(mesh, argb);
				return mesh;
			}
			catch (Exception ex)
			{
				SubModule.Report("RingMarker.BuildRing", ex);
				return null;
			}
		}

		private static void SafeRemove(GameEntity entity)
		{
			if (entity == null)
			{
				return;
			}

			try { entity.Remove(0); }
			catch { }
		}
	}
}
