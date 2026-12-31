using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Working at a piece - how close a viking walks to the piece or fire it works at - and the hammer swing it builds,
	/// repairs and takes down with once it reaches it (see HammerWork)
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
		/// WorkReach of the piece once there, seen from above, or right up to the spot when it's too far from the piece
		/// for that, as one beside a piece whose own ground can't be stood on can be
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
		/// Swinging a hammer at a piece of the village, or where one is to be built, once the viking reaches it (see
		/// ReachesPoint)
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
			/// Whether the viking's walk ended at its spot with something between its eyes and what it swings at, which
			/// gives up on the work as a walk that got stuck does, setting moveFailed
			/// </summary>
			public bool MissedReach { get; private set; }

			/// <summary>
			/// Whether the viking found something between the piece and the eyes it would have at its spot before it set out
			/// for it, missing its reach without walking there (see SpotReachesPoint), and whether it has looked yet
			/// </summary>
			public bool SeenAhead { get; private set; }
			private bool lookedAhead;

			/// <summary>
			/// Whether the viking walks to its spot without first looking for something between the piece and the eyes it
			/// would have there - for a piece it repairs through whatever is in the way once it's there, like a dock's pole
			/// under its floor (see RepairJob)
			/// </summary>
			public bool WalksUnseen { get; set; }

			/// <summary>
			/// Whether the viking swings from where it stands without checking its reach again - once it got to its spot
			/// with nothing in between, or through whatever is in the way (see SwingFromHere)
			/// </summary>
			private bool fromHere;

			/// <summary>
			/// Has the viking swing from where it stands, without walking on or checking its reach - for a piece it repairs
			/// through whatever is in the way once its walk there is held up (see RepairFromHere)
			/// </summary>
			public void SwingFromHere()
			{
				fromHere = true;
				MissedReach = false;
				SeenAhead = false;
			}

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
			/// Walks toward where a piece stands or is to be built until it reaches it, then faces it and swings the hammer
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="point">Where the piece stands or is to be built</param>
			/// <param name="thing">The thing it swings at, like a log or cart to take down, whose own colliders don't
			/// stand in the way of its reach - or null where something is to be built</param>
			/// <returns>True once the last swing's hammer has landed</returns>
			public bool Tick(float dt, Vector3 point, GameObject thing = null)
			{
				return(Tick(dt, point, point, thing));
			}

			/// <summary>
			/// Walks toward a spot until it reaches the piece (see ReachesPoint), or gets to the spot with nothing between
			/// its eyes and the piece however far above it the piece is (see ClearRayTo), then faces the piece and swings
			/// the hammer, its last swing wearing the hammer down (see WearHammer) - or gives up as though it couldn't get
			/// there, setting moveFailed, when something stands between it and the piece at the spot (see MissedReach) -
			/// found before it sets out when the piece is beyond HammerWalkReach of the eyes it would have there (see
			/// SeenAhead) - or when it's swimming there and may not swing a tool in water (see WaterTools). Each time it gets
			/// nearer the spot than it has been (see HammerHeadway), its time to get there starts over (see OutOfTime). Its
			/// reach to a buried part of the piece is checked to the ground over it (see SwingPoint)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="point">The part of the piece it works on</param>
			/// <param name="stand">Where it walks to reach it</param>
			/// <param name="thing">The piece, whose own colliders don't stand in the way of its reach, or null where
			/// something is to be built</param>
			/// <returns>True once the last swing's hammer has landed</returns>
			public bool Tick(float dt, Vector3 point, Vector3 stand, GameObject thing = null)
			{
				if (swings == 0 && !fromHere)
				{
					point = SwingPoint(point);
				}
				if (swings == 0 && !fromHere && !life.ReachesPoint(point, thing))
				{
					// The ray from the spot meets the same things however many times the walk is made, so a piece it wouldn't
					// reach from there is given up on before setting out
					if (!lookedAhead)
					{
						lookedAhead = true;
						if (!WalksUnseen && !life.SpotReachesPoint(point, stand, thing))
						{
							life.moveFailed = true;
							MissedReach = true;
							SeenAhead = true;
							life.NoteSpotMiss(SwingWhat(thing), point, stand);
							return(false);
						}
					}
					float toStand = Utils.DistanceXZ(stand, life.transform.position);
					if (HammerHeadway(nearest, toStand))
					{
						nearest = toStand;
						giveUpAt = Time.time + RepairGiveUpTime;
					}
					if (!life.Go(dt, stand, StandReach(Utils.DistanceXZ(stand, point)), false) || life.moveFailed)
					{
						return(false);
					}
					life.ai.StopMoving();
					// At its spot it reaches a piece high above it, like a roof it can't climb to, as long as nothing is in between
					if (!life.ClearRayTo(point, thing))
					{
						life.moveFailed = true;
						MissedReach = true;
						life.NoteReachMiss(SwingWhat(thing), point, stand);
						return(false);
					}
					fromHere = true;
				}
				if (!WaterTools.MayUseGear(life.humanoid))
				{
					Plugin.Log.LogInfo("Hammer: " + TestLog.Name(life.humanoid, "F0") + " can't swing its hammer at " + Coords.Of(point) + " while swimming, so it leaves it");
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
				if (swings >= count)
				{
					life.WearHammer();
				}
				return(false);
			}

			/// <summary>
			/// Names for the log what the viking walks to a spot to do
			/// </summary>
			/// <param name="thing">The thing it swings at, or null where something is to be built</param>
			/// <returns>The words, like "swing its hammer at the woodiron_pole"</returns>
			private static string SwingWhat(GameObject thing)
			{
				return("swing its hammer" + ((thing != null) ? " at the " + Utils.GetPrefabName(thing) : ""));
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
		/// <param name="overWater">Given whether that spot is over the water the piece stands in (see HammerStand)</param>
		/// <returns>True when the spot lies in a pen, from every side of the piece</returns>
		private bool PickHammerAim(WearNTear piece, out Vector3 aim, out Vector3 stand, out bool onMesh, out bool overWater)
		{
			Vector3 from = transform.position;
			aim = NearestPoint(piece, from);
			onMesh = HammerStand(piece, aim, out stand, out overWater);
			if (!onMesh || !PennedByPaths(stand))
			{
				return(false);
			}
			Transform frame = piece.transform;
			foreach (Vector3 normal in new Vector3[] { frame.forward, frame.right })
			{
				Vector3 otherAim = NearestPoint(piece, HammerSides.Mirror(from, frame.position, normal));
				if (HammerStand(piece, otherAim, out Vector3 otherStand, out bool otherOverWater) && !PennedByPaths(otherStand))
				{
					aim = otherAim;
					stand = otherStand;
					overWater = otherOverWater;
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Finds the spot the viking walks to to work on a part of a piece - on the navmesh within WorkReach of the ground
		/// under it, or else that ground. When that spot lies under the water, where the viking would swim and couldn't
		/// swing its hammer (see WaterTools), as under a dock, it's on the navmesh over the water within WorkReach of the
		/// part, or of OverWaterLook above the water over a part lower than that, like the dock's own floor - when there's
		/// one it wouldn't swim at, whose eyes there have the piece within HammerReach, less ArriveReach to spare for
		/// stopping short of the spot
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <param name="aim">The part of the piece it works on</param>
		/// <param name="stand">Given the spot</param>
		/// <param name="overWater">Given whether the spot is one over the water, in place of one under it</param>
		/// <returns>True when the spot was found on the navmesh</returns>
		private bool HammerStand(WearNTear piece, Vector3 aim, out Vector3 stand, out bool overWater)
		{
			overWater = false;
			Vector3 ground = aim;
			ground.y = ZoneSystem.instance.GetGroundHeight(aim);
			bool onMesh = NavmeshPoints.FindValidPoint(out Vector3 valid, ground, WorkReach, Pathfinding.AgentType.Humanoid);
			stand = (onMesh ? valid : ground);
			float water = ZoneSystem.instance.m_waterLevel;
			if (stand.y >= water)
			{
				return(onMesh);
			}
			Vector3 above = aim;
			above.y = Mathf.Max(aim.y, water + OverWaterLook);
			if (NavmeshPoints.FindValidPoint(out Vector3 beside, above, WorkReach, Pathfinding.AgentType.Humanoid, true) && !HasToSwim(beside))
			{
				NearestPointThrough(piece, EyesAt(beside), out float fromEyes);
				if (fromEyes <= HammerReach - ArriveReach)
				{
					stand = beside;
					overWater = true;
					return(true);
				}
			}
			return(onMesh);
		}

		/// <summary>
		/// How high above the water a spot to work from is looked for, for a piece standing in it, in meters - the height
		/// of a dock's deck (see VillageDocks)
		/// </summary>
		private const float OverWaterLook = 1f;

		/// <summary>
		/// How far from a viking giving up on hammer work flames are looked for, for the log, in meters
		/// </summary>
		private const float GiveUpFlameReach = 10f;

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
		/// logs why - its walk there stuck or ended with something between it and the piece, its walk kept inside where
		/// its profession keeps it, or its time up - where it aimed and stood to work, how far it is from each, what the
		/// ray from its eyes to the aim met (see ClearRayTo), or from the eyes it would have at its spot when it found
		/// something in between before setting out (see HammerWork.SeenAhead), its way to that spot (see HammerPathNote),
		/// how near a fire's flames it is and what moved it last
		/// </summary>
		/// <param name="work">The kind of work, like "Repair"</param>
		/// <param name="piece">The piece</param>
		/// <param name="stuck">True when its walk there failed, false when its time ran out</param>
		/// <param name="hasAim">Whether it had picked where to aim and stand</param>
		/// <param name="aim">The part of the piece it worked on</param>
		/// <param name="stand">Where it walked to reach it</param>
		/// <param name="onMesh">Whether that spot was found on the navmesh, rather than being the ground under the aim</param>
		/// <param name="outOfReach">True when its walk there ended with something between it and the piece (see
		/// HammerWork.MissedReach)</param>
		/// <param name="seenAhead">True when it found that before setting out, without walking there (see
		/// HammerWork.SeenAhead)</param>
		private void LogHammerGiveUp(string work, WearNTear piece, bool stuck, bool hasAim, Vector3 aim, Vector3 stand, bool onMesh, bool outOfReach = false, bool seenAhead = false)
		{
			bool keptInside = HammerWalkKeptInside(stuck) && !outOfReach;
			TestLog.Count("Hammer work given up", work + ", " + (outOfReach ? (seenAhead ? "out of reach, seen before walking" : "out of reach") : (keptInside ? "kept inside the city" : (stuck ? "stuck" : "out of time"))));
			if ((!TestLog.On && !Player.m_debugMode) || piece == null)
			{
				return;
			}
			string why = (stuck ? "its walk there got stuck" : "it got no nearer the spot it walks to in " + RepairGiveUpTime.ToString("F0") + "s");
			if (outOfReach)
			{
				why = (seenAhead ? "something stands between the piece and the spot it would walk to, seen before it set out" : "something stands between it and the piece at the spot it walked to");
			}
			else if (keptInside)
			{
				why = "its walk there is outside where its profession keeps it";
			}
			string spots = "no spot picked to work from";
			if (hasAim)
			{
				if (seenAhead)
				{
					ClearRayFrom(EyesAt(stand), SwingPoint(aim), piece.gameObject);
				}
				else
				{
					ClearRayTo(SwingPoint(aim), piece.gameObject);
				}
				spots = "aiming at " + Coords.Of(aim, "F1") + ", " + Utils.DistanceXZ(aim, transform.position).ToString("F1") + "m off, " + DescribeReach() + ", from " + Coords.Of(stand, "F1") + (onMesh ? " on the navmesh" : " off the navmesh") + ", " + Utils.DistanceXZ(stand, transform.position).ToString("F1") + "m off, " + HammerPathNote(stand);
			}
			string flames = "no flames within " + GiveUpFlameReach.ToString("F0") + "m";
			if (FireSafety.FlamesNear(humanoid.GetCenterPoint(), GiveUpFlameReach, out Vector3 middle, out float reach))
			{
				flames = "the flames of the fire at " + Coords.Of(middle, "F1") + " " + Mathf.Max(0f, Utils.DistanceXZ(middle, transform.position) - reach).ToString("F1") + "m off";
				if (hasAim)
				{
					flames += ", " + Mathf.Max(0f, Utils.DistanceXZ(middle, aim) - reach).ToString("F1") + "m from the aim";
				}
			}
			Plugin.Log.LogInfo(work + ": " + TestLog.Name(humanoid, "F1") + " gives up on " + Utils.GetPrefabName(piece.gameObject) + " at " + Coords.Of(piece.transform.position, "F1") + " as " + why + ", leaving it alone for " + RepairAvoidTime.ToString("F0") + "s - " + spots + ", " + flames + ", moved by " + mover);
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
					note = "no whole path to it, the path found ending at " + Coords.Of(end, "F1") + ", " + Utils.DistanceXZ(end, stand).ToString("F1") + "m short of it";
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
				return(note + ", the open ground at " + Coords.Of(open, "F1") + " off the navmesh");
			}
			return(note + ", the spot with " + (WayToOpenGround(stand, onMesh) ? "a" : "no") + " whole path to the open ground");
		}
	}
}
