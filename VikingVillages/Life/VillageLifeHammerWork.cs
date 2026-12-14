using System.Collections.Generic;
using Kriona.Ground;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Working within reach of a piece - how close a viking stands to the piece or fire it works at - and the hammer
	/// swing it builds, repairs and takes down with (see HammerWork)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How far from a fire the vikings gather, by how big it is - from the inside of the ring to the outside
		/// </summary>
		/// <param name="fire">The fire</param>
		/// <param name="along">How far across the ring, from 0 to 1</param>
		/// <returns>The distance, in meters</returns>
		public static float FireRing(Fireplace fire, float along)
		{
			return(FireRingFor(Utils.GetPrefabName(fire.gameObject), along));
		}

		/// <summary>
		/// How far from a fire the vikings gather, by its prefab - farther around a bonfire than any other fire
		/// </summary>
		/// <param name="prefab">The fire's prefab name</param>
		/// <param name="along">How far across the ring, from 0 to 1</param>
		/// <returns>The distance, in meters</returns>
		internal static float FireRingFor(string prefab, float along)
		{
			bool bonfire = prefab.StartsWith("bonfire", System.StringComparison.OrdinalIgnoreCase);
			return(bonfire ? Mathf.Lerp(BonfireRingMin, BonfireRingMax, along) : Mathf.Lerp(CampfireRingMin, CampfireRingMax, along));
		}

		/// <summary>
		/// Works out how near the viking walks to the spot it stands at to work on a piece - near enough that it's within
		/// WorkReach of the piece once there, or right up to the spot when it's too far from the piece for that, as one
		/// beside a piece whose own ground can't be stood on can be
		/// </summary>
		/// <param name="offset">How far the spot is from the part of the piece it works on, seen from above, in meters</param>
		/// <returns>How near it walks to the spot, in meters</returns>
		internal static float StandReach(float offset)
		{
			return(StandReach(offset, WorkReach));
		}

		/// <summary>
		/// Works out how near the viking walks to the spot it stands at to reach something - near enough that it's within
		/// reach of it once there, or right up to the spot when it's too far from it for that
		/// </summary>
		/// <param name="offset">How far the spot is from what it reaches, seen from above, in meters</param>
		/// <param name="reach">How near it has to be to what it reaches, in meters</param>
		/// <returns>How near it walks to the spot, in meters</returns>
		internal static float StandReach(float offset, float reach)
		{
			return(Mathf.Max(ArriveReach, reach - offset));
		}

		/// <summary>
		/// Checks whether the viking is within reach of a piece to work on it - within WorkReach of it, or at the spot it
		/// walks to to reach it
		/// </summary>
		/// <param name="toPoint">How far it is from the part of the piece it works on, seen from above, in meters</param>
		/// <param name="toStand">How far it is from the spot it walks to, seen from above, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool InWorkReach(float toPoint, float toStand)
		{
			return(InReach(toPoint, toStand, WorkReach));
		}

		/// <summary>
		/// Checks whether the viking is within reach of something - within reach of it, or at the spot it walks to to
		/// reach it
		/// </summary>
		/// <param name="toPoint">How far it is from what it reaches, seen from above, in meters</param>
		/// <param name="toStand">How far it is from the spot it walks to, seen from above, in meters</param>
		/// <param name="reach">How near it has to be to what it reaches, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool InReach(float toPoint, float toStand, float reach)
		{
			return(toPoint <= reach || toStand <= ArriveReach);
		}

		/// <summary>
		/// Checks whether a viking walking to hammer work got anywhere - HammerHeadwayStep meters nearer the spot it walks
		/// to than the nearest it had been, or its first look at how far it is
		/// </summary>
		/// <param name="nearest">The nearest it had been to the spot, in meters, float.MaxValue before its first look</param>
		/// <param name="toStand">How far it is from the spot now, in meters</param>
		/// <returns>True when it did</returns>
		internal static bool HammerHeadway(float nearest, float toStand)
		{
			return(nearest == float.MaxValue || toStand <= nearest - HammerHeadwayStep);
		}

		/// <summary>
		/// Swinging a hammer at a piece of the village, standing within reach of it
		/// </summary>
		private class HammerWork
		{
			private readonly VillageLife life;
			private readonly int count;
			private int swings;
			private float nextSwing;

			/// <summary>
			/// The nearest the viking has got to the spot it walks to, seen from above, in meters, and when it gives up if
			/// it gets no nearer (see HammerHeadway), in Time.time seconds
			/// </summary>
			private float nearest = float.MaxValue;
			private float giveUpAt;

			/// <summary>
			/// Whether the viking has got within reach and started swinging
			/// </summary>
			public bool Started
			{
				get
				{
					return(swings > 0);
				}
			}

			/// <summary>
			/// Whether the viking has gone RepairGiveUpTime seconds without getting any nearer the spot it walks to, before
			/// it started swinging
			/// </summary>
			public bool OutOfTime
			{
				get
				{
					return(swings == 0 && Time.time >= giveUpAt);
				}
			}

			/// <summary>
			/// Starts the work for a viking
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="swingCount">How many times it swings</param>
			public HammerWork(VillageLife owner, int swingCount)
			{
				life = owner;
				count = swingCount;
				giveUpAt = Time.time + RepairGiveUpTime;
			}

			/// <summary>
			/// Walks within reach of the piece, then faces it and swings the hammer
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="point">Where the piece stands</param>
			/// <returns>True once the last swing's hammer has landed</returns>
			public bool Tick(float dt, Vector3 point)
			{
				return(Tick(dt, point, point));
			}

			/// <summary>
			/// Walks toward a spot until it's within reach of the piece, then faces the piece and swings the hammer - or,
			/// swimming there when it may not swing a tool in water (see WaterTools), gives up as though it couldn't get
			/// there, setting moveFailed. Each time it gets nearer the spot than it has been (see HammerHeadway), its time to
			/// get there starts over (see OutOfTime)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="point">The part of the piece it works on</param>
			/// <param name="stand">Where it walks to reach it</param>
			/// <returns>True once the last swing's hammer has landed</returns>
			public bool Tick(float dt, Vector3 point, Vector3 stand)
			{
				Vector3 at = life.transform.position;
				float toStand = Utils.DistanceXZ(stand, at);
				if (swings == 0 && !InWorkReach(Utils.DistanceXZ(point, at), toStand))
				{
					if (HammerHeadway(nearest, toStand))
					{
						nearest = toStand;
						giveUpAt = Time.time + RepairGiveUpTime;
					}
					life.Go(dt, stand, StandReach(Utils.DistanceXZ(stand, point)), false);
					return(false);
				}
				if (!WaterTools.MayUseGear(life.humanoid))
				{
					Plugin.Log.LogInfo("Hammer: " + TestLog.Name(life.humanoid, "F0") + " can't swing its hammer at " + point.ToString("F0") + " while swimming, so it leaves it");
					life.HoldHammer(false);
					life.moveFailed = true;
					return(false);
				}
				life.Face(point);
				life.HoldHammer(true);
				if (Time.time < nextSwing)
				{
					return(false);
				}
				if (swings >= count)
				{
					return(true);
				}
				VikingPoses.Swing(life.humanoid);
				swings++;
				nextSwing = Time.time + ((swings >= count) ? SwingHitTime : SwingInterval);
				return(false);
			}
		}

		/// <summary>
		/// Finds the point of a piece nearest a spot - on its solid colliders, or where it stands when it has none
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <param name="from">The spot</param>
		/// <returns>The point</returns>
		private static Vector3 NearestPoint(WearNTear piece, Vector3 from)
		{
			Vector3 nearest = piece.transform.position;
			float nearestDistance = float.MaxValue;
			foreach (Collider collider in piece.GetComponentsInChildren<Collider>())
			{
				if (collider == null || collider.isTrigger || !collider.enabled)
				{
					continue;
				}
				// The physics can't find the nearest point of a mesh that isn't convex, so its bounds stand in for it
				MeshCollider mesh = collider as MeshCollider;
				Vector3 point = ((mesh != null && !mesh.convex) ? collider.bounds.ClosestPoint(from) : collider.ClosestPoint(from));
				float distance = Utils.DistanceXZ(point, from);
				if (distance < nearestDistance)
				{
					nearest = point;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Finds the point of a piece nearest a spot in all three dimensions, through anything between them - on its solid
		/// colliders, or where it stands when it has none
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <param name="from">The spot</param>
		/// <param name="distance">Given how far the point is from the spot, in meters</param>
		/// <returns>The point</returns>
		private static Vector3 NearestPointThrough(WearNTear piece, Vector3 from, out float distance)
		{
			Vector3 nearest = piece.transform.position;
			distance = Vector3.Distance(nearest, from);
			foreach (Collider collider in piece.GetComponentsInChildren<Collider>())
			{
				if (collider == null || collider.isTrigger || !collider.enabled)
				{
					continue;
				}
				MeshCollider mesh = collider as MeshCollider;
				Vector3 point = ((mesh != null && !mesh.convex) ? collider.bounds.ClosestPoint(from) : collider.ClosestPoint(from));
				float apart = Vector3.Distance(point, from);
				if (apart < distance)
				{
					nearest = point;
					distance = apart;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Picks the part of a piece the viking works on with its hammer and the spot it walks to for it - the point of the
		/// piece nearest the viking, walked to on the navmesh within WorkReach of the ground under it, or, when that spot
		/// lies in a pen the viking isn't in (see PennedByPaths), the nearest point from the piece's other side, across its
		/// forward and then its right, so a pen's wall or fence is worked on from outside it. A piece with every side in a
		/// pen is worked on from the nearest, inside the pen
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <param name="aim">Given the part of the piece it works on</param>
		/// <param name="stand">Given where it walks to reach it</param>
		/// <param name="onMesh">Given whether that spot was found on the navmesh, rather than being the ground under the aim</param>
		/// <returns>True when the spot lies in a pen, from every side of the piece</returns>
		private bool PickHammerAim(WearNTear piece, out Vector3 aim, out Vector3 stand, out bool onMesh)
		{
			Vector3 from = transform.position;
			aim = NearestPoint(piece, from);
			onMesh = HammerStand(aim, out stand);
			if (!onMesh || !PennedByPaths(stand))
			{
				return(false);
			}
			Transform frame = piece.transform;
			foreach (Vector3 normal in new Vector3[] { frame.forward, frame.right })
			{
				Vector3 otherAim = NearestPoint(piece, HammerSides.Mirror(from, frame.position, normal));
				if (HammerStand(otherAim, out Vector3 otherStand) && !PennedByPaths(otherStand))
				{
					aim = otherAim;
					stand = otherStand;
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Finds the spot the viking walks to to work on a part of a piece - on the navmesh within WorkReach of the ground
		/// under it, or else that ground
		/// </summary>
		/// <param name="aim">The part of the piece it works on</param>
		/// <param name="stand">Given the spot</param>
		/// <returns>True when the spot was found on the navmesh</returns>
		private static bool HammerStand(Vector3 aim, out Vector3 stand)
		{
			Vector3 ground = aim;
			ground.y = ZoneSystem.instance.GetGroundHeight(aim);
			bool onMesh = NavmeshPoints.FindValidPoint(out Vector3 valid, ground, WorkReach, Pathfinding.AgentType.Humanoid);
			stand = (onMesh ? valid : ground);
			return(onMesh);
		}

		/// <summary>
		/// How far from a viking giving up on hammer work flames are looked for, for the log, in meters
		/// </summary>
		private const float GiveUpFlameReach = 10f;

		/// <summary>
		/// Why a try at hammer work whose walk was kept inside where the viking's profession keeps it says nothing about
		/// the piece, for the log and the totals (see Avoid)
		/// </summary>
		private const string WalkKeptInside = "the walk kept inside where its profession keeps it";

		/// <summary>
		/// Checks whether the walk to hammer work that failed was kept inside where the viking's profession keeps it (see
		/// CityRefuses), rather than getting stuck
		/// </summary>
		/// <param name="stuck">True when its walk there failed, false when its time ran out</param>
		/// <returns>True when it was</returns>
		private bool HammerWalkKeptInside(bool stuck)
		{
			return(stuck && cityRefused);
		}

		/// <summary>
		/// Counts the viking giving up on a piece it was to repair or clear the snow off, and in a test run or debug mode
		/// logs why - its walk there stuck, its walk kept inside where its profession keeps it, or its time up - where it
		/// aimed and stood to work, how far it is from each, its way to that spot (see HammerPathNote), how near a fire's
		/// flames it is and what moved it last
		/// </summary>
		/// <param name="work">The kind of work, like "Repair"</param>
		/// <param name="piece">The piece</param>
		/// <param name="stuck">True when its walk there failed, false when its time ran out</param>
		/// <param name="hasAim">Whether it had picked where to aim and stand</param>
		/// <param name="aim">The part of the piece it worked on</param>
		/// <param name="stand">Where it walked to reach it</param>
		/// <param name="onMesh">Whether that spot was found on the navmesh, rather than being the ground under the aim</param>
		private void LogHammerGiveUp(string work, WearNTear piece, bool stuck, bool hasAim, Vector3 aim, Vector3 stand, bool onMesh)
		{
			bool keptInside = HammerWalkKeptInside(stuck);
			TestLog.Count("Hammer work given up", work + ", " + (keptInside ? "kept inside the city" : (stuck ? "stuck" : "out of time")));
			if ((!TestLog.On && !Player.m_debugMode) || piece == null)
			{
				return;
			}
			string why = (stuck ? "its walk there got stuck" : "it got no nearer the spot it walks to in " + RepairGiveUpTime.ToString("F0") + "s");
			if (keptInside)
			{
				why = "its walk there is outside where its profession keeps it";
			}
			string spots = "no spot picked to work from";
			if (hasAim)
			{
				spots = "aiming at " + aim.ToString("F1") + ", " + Utils.DistanceXZ(aim, transform.position).ToString("F1") + "m off, from " + stand.ToString("F1") + (onMesh ? " on the navmesh" : " off the navmesh") + ", " + Utils.DistanceXZ(stand, transform.position).ToString("F1") + "m off, " + HammerPathNote(stand);
			}
			string flames = "no flames within " + GiveUpFlameReach.ToString("F0") + "m";
			if (FireSafety.FlamesNear(humanoid.GetCenterPoint(), GiveUpFlameReach, out Vector3 middle, out float reach))
			{
				flames = "the flames of the fire at " + middle.ToString("F1") + " " + Mathf.Max(0f, Utils.DistanceXZ(middle, transform.position) - reach).ToString("F1") + "m off";
				if (hasAim)
				{
					flames += ", " + Mathf.Max(0f, Utils.DistanceXZ(middle, aim) - reach).ToString("F1") + "m from the aim";
				}
			}
			Plugin.Log.LogInfo(work + ": " + TestLog.Name(humanoid, "F1") + " gives up on " + Utils.GetPrefabName(piece.gameObject) + " at " + piece.transform.position.ToString("F1") + " as " + why + ", leaving it alone for " + RepairAvoidTime.ToString("F0") + "s - " + spots + ", " + flames + ", moved by " + mover);
		}

		/// <summary>
		/// Describes for the log the way from the viking to the spot it walked to for hammer work - whether there's a whole
		/// path there, where the path found ends when there isn't, and whether the spot has a whole path to the open
		/// ground a viking shut in a pen gets out to (see PenOpenGround)
		/// </summary>
		/// <param name="stand">The spot</param>
		/// <returns>The words, like "no whole path to it, the path found ending at (...), 40.2m short of it, the spot with
		/// no whole path to the open ground"</returns>
		private string HammerPathNote(Vector3 stand)
		{
			if (Pathfinding.instance == null)
			{
				return("no pathfinding to tell the way there");
			}
			Vector3 from = transform.position;
			string note;
			if (Pathfinding.instance.HavePath(from, stand, Pathfinding.AgentType.Humanoid))
			{
				note = "a whole path to it";
			}
			else
			{
				List<Vector3> path = new List<Vector3>();
				if (Pathfinding.instance.GetPath(from, stand, path, Pathfinding.AgentType.Humanoid, false, false) && path.Count > 0)
				{
					Vector3 end = path[path.Count - 1];
					note = "no whole path to it, the path found ending at " + end.ToString("F1") + ", " + Utils.DistanceXZ(end, stand).ToString("F1") + "m short of it";
				}
				else
				{
					note = "no path to it at all";
				}
			}
			if (village == null)
			{
				return(note);
			}
			Vector3 open = PenOpenGround();
			if (!NavmeshPoints.FindValidPoint(out Vector3 onMesh, open, FreeStep, Pathfinding.AgentType.Humanoid))
			{
				return(note + ", the open ground at " + open.ToString("F1") + " off the navmesh");
			}
			return(note + ", the spot with " + (WayToOpenGround(stand, onMesh) ? "a" : "no") + " whole path to the open ground");
		}
	}
}
