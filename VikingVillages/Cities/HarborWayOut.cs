using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// A way out of a harbor's water for a viking swimming in it - a tall ladder, stairs or the shore, or a boat
	/// </summary>
	internal class HarborWayOut
	{
		/// <summary>
		/// What gets it out of the water
		/// </summary>
		internal enum Kind
		{
			Ladder,
			Ground,
			Boat
		}

		/// <summary>
		/// How far off a way out is looked for, how far apart stairs and shore are looked for, and how near its ladder or
		/// boat a way through the water has to end, in meters
		/// </summary>
		internal const float Farthest = 60f;
		private const float GroundStep = 1.5f;
		private const float EndReach = 3.5f;

		/// <summary>
		/// How far over the water stairs and shore are looked for from, in meters, how flat they have to be, as their
		/// normal's height, how many are tried on each look, and how near one that was tried another is passed over, in
		/// meters
		/// </summary>
		private const float GroundAbove = 1f;
		private const float GroundFlat = 0.5f;
		private const int GroundTries = 12;
		private const float GroundApart = 3f;

		/// <summary>
		/// How far from where stairs come out of the water the dry steps over them are looked for, in meters
		/// </summary>
		private const float DryReach = 3f;

		/// <summary>
		/// How much of a ladder's use distance is kept to spare for the viking being beside it rather than right at it, in
		/// meters - at the 4 left of a tall ladder's 4.5, one 2 meters to its side can still use it
		/// </summary>
		private const float LadderSpare = 0.5f;

		public Kind Out;
		public Vector3 At;
		public Ladder Ladder;
		public Ship Ship;
		public List<Vector3> Path = new List<Vector3>();
		public float Meters;

		/// <summary>
		/// Where stairs and shore are looked for around a swimmer, nearest first, and the layers they're on, made on first
		/// use
		/// </summary>
		private static List<Vector2> around;
		private static int groundMask;

		/// <summary>
		/// Finds the ways out of the water near a swimmer, at most one of them stairs or shore
		/// </summary>
		/// <param name="viking">The swimmer</param>
		/// <param name="home">The deck it came off, which stairs have to lead to</param>
		/// <param name="passedOver">Checks whether a way out is left alone, like one it was held up on its way to</param>
		/// <returns>The ways out, with the way there through the water</returns>
		internal static List<HarborWayOut> Find(Humanoid viking, Vector3 home, System.Func<Vector3, bool> passedOver)
		{
			List<HarborWayOut> found = new List<HarborWayOut>();
			if (Pathfinding.instance == null || ZoneSystem.instance == null)
			{
				return(found);
			}
			Vector3 from = OnWater(viking.transform.position);
			foreach (Ladder ladder in LaddersBy(from, viking.m_swimDepth))
			{
				Add(found, new HarborWayOut { Out = Kind.Ladder, At = ladder.transform.position, Ladder = ladder }, from, passedOver);
			}
			foreach (Ship ship in VikingBoat.Ships())
			{
				Vector3 at = VikingBoat.LadderOf(ship, from);
				if (Utils.DistanceXZ(at, from) <= Farthest)
				{
					Add(found, new HarborWayOut { Out = Kind.Boat, At = at, Ship = ship }, from, passedOver);
				}
			}
			AddGround(found, from, home, passedOver, false);
			return(found);
		}

		/// <summary>
		/// Finds the tall ladders near a point that a swimmer beside them can use
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="swimDepth">How deep the swimmer's feet are, in meters</param>
		/// <returns>The ladders within Farthest of it</returns>
		internal static HashSet<Ladder> LaddersBy(Vector3 point, float swimDepth)
		{
			Vector3 from = OnWater(point);
			HashSet<Ladder> ladders = new HashSet<Ladder>();
			foreach (Collider collider in Physics.OverlapSphere(from, Farthest, LayerMask.GetMask("piece"), QueryTriggerInteraction.Ignore))
			{
				Ladder ladder = collider.GetComponent<Ladder>();
				if (ladder != null && InReach(ladder.transform.position.y - (from.y - swimDepth), ladder.m_useDistance) && ladder.GetComponentInParent<Ship>() == null)
				{
					ladders.Add(ladder);
				}
			}
			return(ladders);
		}

		/// <summary>
		/// Finds the ways through the water from a spot to some tall ladders, for a viking still on a deck
		/// </summary>
		/// <param name="landing">The spot</param>
		/// <param name="ladders">The ladders</param>
		/// <returns>The ways to those that have one</returns>
		internal static List<HarborWayOut> ToLadders(Vector3 landing, List<Ladder> ladders)
		{
			List<HarborWayOut> found = new List<HarborWayOut>();
			ThroughWater(() =>
			{
				foreach (Ladder ladder in ladders)
				{
					Add(found, new HarborWayOut { Out = Kind.Ladder, At = ladder.transform.position, Ladder = ladder }, OnWater(landing), (Vector3 at) => false);
				}
			});
			return(found);
		}

		/// <summary>
		/// Finds the way through the water from a spot to the nearest stairs or shore with a dry way on to somewhere, for a
		/// viking still on a deck
		/// </summary>
		/// <param name="landing">The spot</param>
		/// <param name="goal">Where they have to lead</param>
		/// <returns>The way, or none</returns>
		internal static List<HarborWayOut> ToGround(Vector3 landing, Vector3 goal)
		{
			List<HarborWayOut> found = new List<HarborWayOut>();
			ThroughWater(() => AddGround(found, OnWater(landing), goal, (Vector3 at) => false, true));
			return(found);
		}

		/// <summary>
		/// Lets paths through a harbor's deep water while something is looked for, whichever the viking's paths leave out now
		/// </summary>
		/// <param name="look">What looks</param>
		private static void ThroughWater(System.Action look)
		{
			Pathfinding.AgentSettings settings = Pathfinding.instance.GetSettings(Pathfinding.AgentType.Humanoid);
			int mask = settings.m_areaMask;
			settings.m_areaMask = mask | (1 << HarborEdge.WaterArea);
			try
			{
				look();
			}
			finally
			{
				settings.m_areaMask = mask;
			}
		}

		/// <summary>
		/// Moves a point up or down to the water's surface
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The point on the water</returns>
		private static Vector3 OnWater(Vector3 point)
		{
			return(new Vector3(point.x, ZoneSystem.instance.m_waterLevel, point.z));
		}

		/// <summary>
		/// Checks whether a swimmer beside a ladder can use it
		/// </summary>
		/// <param name="over">How far the ladder's middle is over the swimmer's feet, in meters</param>
		/// <param name="useDistance">How far from its middle the ladder can be used, in meters</param>
		/// <returns>True when it can</returns>
		internal static bool InReach(float over, float useDistance)
		{
			return(Mathf.Abs(over) <= useDistance - LadderSpare);
		}

		/// <summary>
		/// Picks the nearest way out a swimmer has the stamina to reach (see BoatRules.SwimsForBoat)
		/// </summary>
		/// <param name="ways">The ways out</param>
		/// <param name="metersLeft">How far it can still swim, in meters</param>
		/// <returns>The way out, or null when it reaches none</returns>
		internal static HarborWayOut Pick(List<HarborWayOut> ways, float metersLeft)
		{
			return(Nearest(ways.FindAll((HarborWayOut way) => BoatRules.SwimsForBoat(metersLeft, way.Meters))));
		}

		/// <summary>
		/// Finds the way out with the shortest swim
		/// </summary>
		/// <param name="ways">The ways out</param>
		/// <returns>The way out, or null when there's none</returns>
		internal static HarborWayOut Nearest(List<HarborWayOut> ways)
		{
			HarborWayOut nearest = null;
			foreach (HarborWayOut way in ways)
			{
				if (nearest == null || way.Meters < nearest.Meters)
				{
					nearest = way;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Describes the way out for the log
		/// </summary>
		/// <returns>The description, like "a tall ladder at (1 2 3), 12m off"</returns>
		internal string Describe()
		{
			string what = ((Out == Kind.Ladder) ? "a tall ladder" : ((Out == Kind.Boat) ? "a boat" : "the stairs or shore"));
			return(what + " at " + Coords.Of(At) + ", " + Meters.ToString("F0") + "m off");
		}

		/// <summary>
		/// Measures how far a way goes, leaving out its height
		/// </summary>
		/// <param name="from">Where it starts</param>
		/// <param name="path">Its points after that</param>
		/// <returns>How far, in meters</returns>
		internal static float Length(Vector3 from, List<Vector3> path)
		{
			float meters = 0f;
			foreach (Vector3 point in path)
			{
				meters += Vector2.Distance(new Vector2(from.x, from.z), new Vector2(point.x, point.z));
				from = point;
			}
			return(meters);
		}

		/// <summary>
		/// Adds a ladder or a boat when a way through the water leads to it
		/// </summary>
		/// <param name="found">The ways out so far</param>
		/// <param name="way">The way out</param>
		/// <param name="from">Where the swimmer is, on the water</param>
		/// <param name="passedOver">Checks whether a way out is left alone</param>
		private static void Add(List<HarborWayOut> found, HarborWayOut way, Vector3 from, System.Func<Vector3, bool> passedOver)
		{
			if (passedOver(way.At))
			{
				return;
			}
			Vector3 beside = new Vector3(way.At.x, from.y, way.At.z);
			if (Utils.DistanceXZ(from, beside) > EndReach)
			{
				if (!Pathfinding.instance.GetPath(from, beside, way.Path, Pathfinding.AgentType.Humanoid) || way.Path.Count == 0 || Utils.DistanceXZ(way.Path[way.Path.Count - 1], beside) > EndReach)
				{
					return;
				}
			}
			way.Path.Add(beside);
			way.Meters = Length(from, way.Path);
			found.Add(way);
		}

		/// <summary>
		/// Adds the nearest stairs or shore the swimmer can walk out on - the shore's own ground, or a piece at the water
		/// with a dry way from it to the deck it came off
		/// </summary>
		/// <param name="found">The ways out so far</param>
		/// <param name="from">Where the swimmer is, on the water</param>
		/// <param name="home">The deck it came off</param>
		/// <param name="passedOver">Checks whether a way out is left alone</param>
		/// <param name="onlyHome">Whether the shore too only counts with a dry way from it to that deck</param>
		private static void AddGround(List<HarborWayOut> found, Vector3 from, Vector3 home, System.Func<Vector3, bool> passedOver, bool onlyHome)
		{
			if (groundMask == 0)
			{
				groundMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");
			}
			around = around ?? Offsets(Farthest, GroundStep);
			List<Vector3> tried = new List<Vector3>();
			foreach (Vector2 offset in around)
			{
				Vector3 above = from + new Vector3(offset.x, GroundAbove, offset.y);
				if (!Physics.Raycast(above, Vector3.down, out RaycastHit hit, GroundAbove + HarborEdge.WadeDepth, groundMask, QueryTriggerInteraction.Ignore) || hit.normal.y < GroundFlat || hit.rigidbody != null)
				{
					continue;
				}
				Vector3 spot = hit.point;
				if (passedOver(spot) || tried.Exists((Vector3 other) => Utils.DistanceXZ(other, spot) < GroundApart))
				{
					continue;
				}
				tried.Add(spot);
				HarborWayOut way = new HarborWayOut { Out = Kind.Ground, At = spot };
				List<Vector3> dry = new List<Vector3>();
				bool leadsHome = DryPath(spot, home, dry);
				if ((leadsHome || (!onlyHome && hit.collider.GetComponentInParent<Heightmap>() != null)) && Pathfinding.instance.GetPath(from, spot, way.Path, Pathfinding.AgentType.Humanoid, true))
				{
					way.Meters = Length(from, way.Path);
					way.Path.AddRange(dry);
					found.Add(way);
					return;
				}
				if (tried.Count >= GroundTries)
				{
					return;
				}
			}
		}

		/// <summary>
		/// Finds a way on foot that keeps out of a harbor's deep water
		/// </summary>
		/// <param name="from">Where it starts, within DryReach of dry ground</param>
		/// <param name="to">Where it goes</param>
		/// <param name="path">Gets its points</param>
		/// <returns>False when there's no whole way</returns>
		private static bool DryPath(Vector3 from, Vector3 to, List<Vector3> path)
		{
			Pathfinding.AgentSettings settings = Pathfinding.instance.GetSettings(Pathfinding.AgentType.Humanoid);
			NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = settings.m_build.agentTypeID, areaMask = NavMesh.AllAreas & ~(1 << HarborEdge.WaterArea) };
			Pathfinding.instance.PokeArea(from, Pathfinding.AgentType.Humanoid);
			Pathfinding.instance.PokeArea(to, Pathfinding.AgentType.Humanoid);
			NavMeshPath way = new NavMeshPath();
			if (!NavMesh.SamplePosition(from, out NavMeshHit start, DryReach, filter) || !NavMesh.SamplePosition(to, out NavMeshHit end, DryReach, filter) || !NavMesh.CalculatePath(start.position, end.position, filter, way) || way.status != NavMeshPathStatus.PathComplete)
			{
				return(false);
			}
			path.AddRange(way.corners);
			return(true);
		}

		/// <summary>
		/// Lists the points of a grid within a distance of its middle, nearest first
		/// </summary>
		/// <param name="farthest">The distance, in meters</param>
		/// <param name="step">How far apart the points are, in meters</param>
		/// <returns>The points, x east and y north</returns>
		internal static List<Vector2> Offsets(float farthest, float step)
		{
			List<Vector2> offsets = new List<Vector2>();
			int most = Mathf.FloorToInt(farthest / step);
			for (int x = -most; x <= most; x++)
			{
				for (int y = -most; y <= most; y++)
				{
					Vector2 offset = new Vector2(x, y) * step;
					if (offset.magnitude <= farthest)
					{
						offsets.Add(offset);
					}
				}
			}
			offsets.Sort((Vector2 a, Vector2 b) => a.sqrMagnitude.CompareTo(b.sqrMagnitude));
			return(offsets);
		}
	}
}
