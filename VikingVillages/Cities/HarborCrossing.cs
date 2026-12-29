using System.Collections.Generic;
using Kriona.Ground;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A way across a harbor's water for a viking whose bridges to somewhere are gone - the spot on a deck's edge it jumps
	/// off at, and the swim from there to a tall ladder, stairs or shore on the other side
	/// </summary>
	/// <remarks>
	/// It's worked out during the viking's AI update, while its paths leave the harbor's deep water out (see
	/// VikingCore.AvoidedAreas), so a path found between two decks is one over bridges
	/// </remarks>
	internal class HarborCrossing
	{
		/// <summary>
		/// How far from the viking, and from where it's going, the navmesh they're on is looked for, and how far apart the
		/// two can be, in meters
		/// </summary>
		private const float StartReach = 2f;
		private const float GoalReach = 3f;
		private const float FarthestApart = 200f;

		/// <summary>
		/// How far to the sides of the way there bridges around it are looked for, in meters
		/// </summary>
		private const float AroundReach = 32f;

		/// <summary>
		/// How far from a tall ladder the deck it leads to is looked for, how far from the viking the edges it can jump off
		/// at are, and how far apart those tried are, in meters
		/// </summary>
		private const float LadderDeckReach = 4f;
		private const float EdgeFarthest = 40f;
		private const float EdgeApart = 3f;

		/// <summary>
		/// How many edges are tried, and how many ladders from each
		/// </summary>
		private const int EdgeTries = 8;
		private const int LadderTries = 4;

		/// <summary>
		/// How many meters of walking a meter of swimming counts as - a viking swims half as fast as it jogs
		/// </summary>
		private const float SwimCost = 2f;

		/// <summary>
		/// How much nearer where it's going a building has to be for the viking to swim there on its way, in meters
		/// </summary>
		private const float StepNearer = 10f;

		/// <summary>
		/// The spot it jumps off at and where it lands in the water, the swim from there, and whether that only takes it to
		/// a building on its way, from which it goes on
		/// </summary>
		public Vector3 Stand;
		public Vector3 Landing;
		public HarborWayOut Way;
		public bool Step;

		/// <summary>
		/// Weighs a way across, by how long it takes
		/// </summary>
		/// <param name="walk">How far the edge is, in meters</param>
		/// <param name="swim">How far it is from there through the water, in meters</param>
		/// <returns>The cost, lower for a better way</returns>
		internal static float Cost(float walk, float swim)
		{
			return(walk + swim * SwimCost);
		}

		/// <summary>
		/// Checks whether a building is enough nearer where the viking is going to swim there on its way - so it never swims
		/// back to one it came from
		/// </summary>
		/// <param name="here">How far where it's going is from the viking, in meters</param>
		/// <param name="there">How far it is from the building, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool IsStep(float here, float there)
		{
			return(there <= here - StepNearer);
		}

		/// <summary>
		/// Sorts jump spots, the best way across first, by how far each is from the viking and from the nearest end
		/// </summary>
		/// <param name="spots">The spots</param>
		/// <param name="start">Where the viking stands</param>
		/// <param name="ends">Where the swim can end</param>
		internal static void Sort(List<HarborEdge.JumpSpot> spots, Vector3 start, List<Vector3> ends)
		{
			Dictionary<Vector3, float> costs = new Dictionary<Vector3, float>();
			foreach (HarborEdge.JumpSpot spot in spots)
			{
				float swim = float.MaxValue;
				foreach (Vector3 end in ends)
				{
					swim = Mathf.Min(swim, FlatDistance(spot.Landing, end));
				}
				costs[spot.Landing] = Cost(FlatDistance(start, spot.Stand), swim);
			}
			spots.Sort((HarborEdge.JumpSpot a, HarborEdge.JumpSpot b) => costs[a.Landing].CompareTo(costs[b.Landing]));
		}

		/// <summary>
		/// Checks whether no way over decks, bridges or land leads somewhere, having the navmesh around the way there built
		/// when there's none. Until all of it is, nothing counts as cut off
		/// </summary>
		/// <param name="from">Where the viking is</param>
		/// <param name="to">Where it's going</param>
		/// <param name="agent">The kind of agent it walks as</param>
		/// <param name="start">Set to the navmesh it's on</param>
		/// <param name="goal">Set to the navmesh nearest where it's going</param>
		/// <returns>True when it's cut off</returns>
		internal static bool CutOff(Vector3 from, Vector3 to, Pathfinding.AgentType agent, out Vector3 start, out Vector3 goal)
		{
			goal = to;
			if (!NavmeshPoints.FindValidPoint(out start, from, StartReach, agent) || !NavmeshPoints.FindValidPoint(out goal, to, GoalReach, agent) || FlatDistance(start, goal) > FarthestApart || PathSearch.HavePath(start, goal, agent))
			{
				return(false);
			}
			float size = Pathfinding.instance.m_tileSize;
			bool built = true;
			for (float x = Mathf.Min(start.x, goal.x) - AroundReach; x < Mathf.Max(start.x, goal.x) + AroundReach + size; x += size)
			{
				for (float z = Mathf.Min(start.z, goal.z) - AroundReach; z < Mathf.Max(start.z, goal.z) + AroundReach + size; z += size)
				{
					Vector3 tile = new Vector3(x, start.y, z);
					Pathfinding.instance.PokePoint(tile, agent);
					built &= (NavmeshPoints.TilesNotBuilt(tile, 0f, agent) == 0);
				}
			}
			return(built);
		}

		/// <summary>
		/// Plans a way across to somewhere cut off - to a tall ladder whose deck leads there, or stairs or shore that do, or
		/// else to a building on the way that's cut off too
		/// </summary>
		/// <param name="start">The navmesh the viking is on</param>
		/// <param name="goal">The navmesh nearest where it's going</param>
		/// <param name="agent">The kind of agent it walks as</param>
		/// <param name="swimDepth">How deep its feet are as it swims, in meters</param>
		/// <param name="farthest">How far it can swim with its full stamina, in meters</param>
		/// <returns>The way across, or null when there's none</returns>
		internal static HarborCrossing Plan(Vector3 start, Vector3 goal, Pathfinding.AgentType agent, float swimDepth, float farthest)
		{
			HashSet<Ladder> near = HarborWayOut.LaddersBy(start, swimDepth);
			near.UnionWith(HarborWayOut.LaddersBy(goal, swimDepth));
			List<Ladder> ends = new List<Ladder>();
			List<Ladder> steps = new List<Ladder>();
			foreach (Ladder ladder in near)
			{
				if (!HarborEdge.DeckBy(ladder.transform.position, LadderDeckReach, out Vector3 deck))
				{
					continue;
				}
				if (PathSearch.HavePath(deck, goal, agent))
				{
					ends.Add(ladder);
				}
				else if (IsStep(FlatDistance(start, goal), FlatDistance(deck, goal)) && !PathSearch.HavePath(start, deck, agent))
				{
					steps.Add(ladder);
				}
			}
			List<HarborEdge.JumpSpot> spots = HarborEdge.JumpSpots(start, EdgeFarthest);
			HarborCrossing crossing = Find(spots, start, goal, ends, true, agent, farthest);
			if (crossing == null && ends.Count > 0 && steps.Count > 0)
			{
				crossing = Find(spots, start, goal, steps, false, agent, farthest);
				if (crossing != null)
				{
					crossing.Step = true;
				}
			}
			return(crossing);
		}

		/// <summary>
		/// Finds the best edge the viking can walk to with a swim from there to one of some ladders, or to stairs or shore
		/// </summary>
		/// <param name="spots">The spots it could jump off at, sorted here</param>
		/// <param name="start">The navmesh the viking is on</param>
		/// <param name="goal">The navmesh nearest where it's going</param>
		/// <param name="ladders">The ladders</param>
		/// <param name="ground">Whether stairs or shore leading there will do when no ladder is in reach</param>
		/// <param name="agent">The kind of agent it walks as</param>
		/// <param name="farthest">How far it can swim with its full stamina, in meters</param>
		/// <returns>The way across, or null when there's none</returns>
		private static HarborCrossing Find(List<HarborEdge.JumpSpot> spots, Vector3 start, Vector3 goal, List<Ladder> ladders, bool ground, Pathfinding.AgentType agent, float farthest)
		{
			Sort(spots, start, ((ladders.Count > 0) ? ladders.ConvertAll((Ladder ladder) => ladder.transform.position) : new List<Vector3> { goal }));
			List<HarborEdge.JumpSpot> tried = new List<HarborEdge.JumpSpot>();
			List<HarborEdge.JumpSpot> reached = new List<HarborEdge.JumpSpot>();
			foreach (HarborEdge.JumpSpot spot in spots)
			{
				if (tried.Exists((HarborEdge.JumpSpot other) => FlatDistance(other.Stand, spot.Stand) < EdgeApart))
				{
					continue;
				}
				if (tried.Count >= EdgeTries)
				{
					break;
				}
				tried.Add(spot);
				if (!PathSearch.HavePath(start, spot.Stand, agent))
				{
					continue;
				}
				reached.Add(spot);
				List<Ladder> nearest = new List<Ladder>(ladders);
				nearest.Sort((Ladder a, Ladder b) => FlatDistance(a.transform.position, spot.Landing).CompareTo(FlatDistance(b.transform.position, spot.Landing)));
				if (nearest.Count > LadderTries)
				{
					nearest.RemoveRange(LadderTries, nearest.Count - LadderTries);
				}
				HarborWayOut way = HarborWayOut.Pick(HarborWayOut.ToLadders(spot.Landing, nearest), farthest);
				if (way != null)
				{
					return(new HarborCrossing { Stand = spot.Stand, Landing = spot.Landing, Way = way });
				}
			}
			if (ground && reached.Count > 0)
			{
				HarborWayOut way = HarborWayOut.Pick(HarborWayOut.ToGround(reached[0].Landing, goal), farthest);
				if (way != null)
				{
					return(new HarborCrossing { Stand = reached[0].Stand, Landing = reached[0].Landing, Way = way });
				}
			}
			return(null);
		}

		/// <summary>
		/// Measures how far apart two points are, leaving out their heights
		/// </summary>
		/// <param name="a">One point</param>
		/// <param name="b">The other</param>
		/// <returns>The distance, in meters</returns>
		private static float FlatDistance(Vector3 a, Vector3 b)
		{
			return(Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z)));
		}
	}
}
