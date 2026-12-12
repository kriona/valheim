using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Joins the floors at the foot and head of each run of wooden stepladders and grausten steep stairs (see LadderRuns)
	/// with a navmesh link, so a viking's paths go up and down them, which the navmesh itself doesn't - their steps are
	/// too high and they're too narrow. A viking walks the link up by walking into the ladder, which lifts it from step to
	/// step the way it does a player (see AutoJumpLedge), and down by stepping off its head
	/// </summary>
	/// <remarks>
	/// The links are in a navmesh area of their own, which the humanoids' area masks leave out, so the other creatures
	/// that walk as humanoids - greydwarfs, skeletons, draugr - don't start climbing into bases. A viking's AI lets it
	/// back in while it runs (see NavmeshRoofs.StartAvoiding). Each client links the ladders it has loaded, for the
	/// vikings it runs. The stepladders inside a city's towers are left unlinked - the vikings stall climbing their two
	/// flights, so a tower's top is reached along the walls' walkway instead
	/// </remarks>
	internal static class LadderLinks
	{
		/// <summary>
		/// The navmesh area the links are in, after those the game and the rest of the mod use, and as a mask
		/// </summary>
		public const int LadderArea = 10;
		public const int AreaMask = 1 << LadderArea;

		/// <summary>
		/// Where a ladder's foot and head are on its piece
		/// </summary>
		private class Shape
		{
			public Vector3 Foot;
			public Vector3 Head;
		}

		/// <summary>
		/// The ladders, by their pieces' names - each climbs 2 meters over 2 meters toward the piece's back
		/// </summary>
		private static readonly Dictionary<string, Shape> Shapes = new Dictionary<string, Shape>
		{
			{ "$piece_woodstepladder", new Shape { Foot = new Vector3(0f, 0f, 1f), Head = new Vector3(0f, 2f, -1f) } },
			{ "$piece_grausten_stoneladder", new Shape { Foot = new Vector3(0f, 0f, 0.75f), Head = new Vector3(0f, 2f, -1.25f) } }
		};

		/// <summary>
		/// How often the loaded pieces are looked through for ladders, in seconds
		/// </summary>
		private const float ScanInterval = 2f;

		/// <summary>
		/// How far a ladder's foot or head can move and still be the same ladder, in meters
		/// </summary>
		private const float SameSpot = 0.05f;

		/// <summary>
		/// How far above the spot out from a run's foot or past its head the floor is looked for from, and how far down,
		/// in meters
		/// </summary>
		private const float FloorAbove = 1f;
		private const float FloorDrop = 2f;

		/// <summary>
		/// The ladders found in the last look, sorted by where their feet are, and the links made for them, each with its
		/// foot at the floor below and its head at the floor above
		/// </summary>
		private static List<LadderRuns.Ladder> ladders = new List<LadderRuns.Ladder>();
		private static readonly List<LadderRuns.Ladder> links = new List<LadderRuns.Ladder>();

		/// <summary>
		/// How many ladders the last look left out for standing inside a city's tower (see CityTowers)
		/// </summary>
		private static int inTowers;
		private static readonly List<NavMeshLinkInstance> instances = new List<NavMeshLinkInstance>();

		/// <summary>
		/// The game's pathfinding the links were made in and its humanoids' area masks set for, and when the pieces are
		/// next looked through
		/// </summary>
		private static Pathfinding linkedIn;
		private static float nextScan;

		/// <summary>
		/// The layers of what can be stood on, looked up on first use
		/// </summary>
		private static int floorMask;

		/// <summary>
		/// Leaves the links' area out of the humanoids' area masks once the game's pathfinding is up, and every
		/// ScanInterval seconds looks through the loaded pieces for ladders, making the links again when they changed
		/// </summary>
		public static void Update()
		{
			Pathfinding pathfinding = Pathfinding.instance;
			if (pathfinding != linkedIn)
			{
				RemoveAll();
				if (pathfinding == null)
				{
					return;
				}
				linkedIn = pathfinding;
				foreach (Pathfinding.AgentType agent in NavmeshRoofs.VikingAgents)
				{
					Pathfinding.AgentSettings settings = pathfinding.GetSettings(agent);
					if (settings != null)
					{
						settings.m_areaMask &= ~AreaMask;
					}
				}
			}
			if (Time.time < nextScan)
			{
				return;
			}
			nextScan = Time.time + ScanInterval;
			List<LadderRuns.Ladder> found = Find();
			if (!Same(found, ladders))
			{
				ladders = found;
				Link(pathfinding);
			}
		}

		/// <summary>
		/// Finds the ladders among the loaded pieces, leaving out the ghosts of pieces being placed and those standing
		/// inside a city's tower (see CityTowers), counted in inTowers
		/// </summary>
		/// <returns>The ladders, sorted by where their feet are</returns>
		private static List<LadderRuns.Ladder> Find()
		{
			List<LadderRuns.Ladder> found = new List<LadderRuns.Ladder>();
			List<CityLayout.Box> towers = null;
			inTowers = 0;
			foreach (Piece piece in Piece.s_allPieces)
			{
				if (piece == null || piece.m_name == null || !Shapes.TryGetValue(piece.m_name, out Shape shape) || piece.m_nview == null || !piece.m_nview.IsValid())
				{
					continue;
				}
				Vector3 at = piece.transform.position;
				towers = towers ?? CityTowers();
				if (towers.Exists((CityLayout.Box tower) => tower.Contains(new Vector2(at.x, at.z))))
				{
					inTowers++;
					continue;
				}
				found.Add(new LadderRuns.Ladder { Foot = piece.transform.TransformPoint(shape.Foot), Head = piece.transform.TransformPoint(shape.Head) });
			}
			found.Sort((LadderRuns.Ladder a, LadderRuns.Ladder b) => (a.Foot.x != b.Foot.x) ? a.Foot.x.CompareTo(b.Foot.x) : ((a.Foot.z != b.Foot.z) ? a.Foot.z.CompareTo(b.Foot.z) : a.Foot.y.CompareTo(b.Foot.y)));
			return(found);
		}

		/// <summary>
		/// Gets the ground the towers of the loaded cities stand on, in the world, seen from above (see
		/// CityWalls.TowerFootprints)
		/// </summary>
		/// <returns>The towers' footprints, none before the city's designs are read or when they're missing</returns>
		private static List<CityLayout.Box> CityTowers()
		{
			List<CityLayout.Box> towers = new List<CityLayout.Box>();
			CityDesigns designs = CityDesigns.Get();
			if (designs == null || designs.Missing != null || designs.Tower == null)
			{
				return(towers);
			}
			foreach (Village village in Village.Loaded())
			{
				if (!village.IsCity())
				{
					continue;
				}
				CityPlan plan = CityBuilder.PlanOf(village.Zdo);
				if (plan == null || plan.Walls == null)
				{
					continue;
				}
				Vector3 anchor = village.Zdo.GetPosition();
				Vector2 offset = new Vector2(anchor.x, anchor.z);
				foreach (CityLayout.Box tower in CityWalls.TowerFootprints(plan.Walls, designs.Tower.Half))
				{
					towers.Add(CityLayout.Box.Of(tower.Min + offset, tower.Max + offset));
				}
			}
			return(towers);
		}

		/// <summary>
		/// Checks whether two looks found the same ladders
		/// </summary>
		/// <param name="a">One look's ladders, sorted</param>
		/// <param name="b">The other's, sorted the same way</param>
		/// <returns>True when they're the same, in the same spots</returns>
		private static bool Same(List<LadderRuns.Ladder> a, List<LadderRuns.Ladder> b)
		{
			if (a.Count != b.Count)
			{
				return(false);
			}
			for (int i = 0; i < a.Count; i++)
			{
				if (Vector3.Distance(a[i].Foot, b[i].Foot) > SameSpot || Vector3.Distance(a[i].Head, b[i].Head) > SameSpot)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Makes the links again for the ladders found - one for each run with a floor out from its foot and past its
		/// head, for each agent a viking walks as - writing to the log how many it made, and where each run it left
		/// unlinked stands and which of its ends found no floor
		/// </summary>
		/// <param name="pathfinding">The game's pathfinding</param>
		private static void Link(Pathfinding pathfinding)
		{
			RemoveLinks();
			List<LadderRuns.Ladder> runs = LadderRuns.Join(ladders);
			List<string> unlinked = new List<string>();
			foreach (LadderRuns.Ladder run in runs)
			{
				bool hasBelow = Floor(LadderRuns.Below(run), out Vector3 below);
				bool hasAbove = Floor(LadderRuns.Above(run), out Vector3 above);
				if (!hasBelow || !hasAbove)
				{
					string end = ((!hasBelow && !hasAbove) ? "no floor out from its foot or past its head" : (!hasBelow ? "no floor out from its foot" : "no floor past its head"));
					unlinked.Add("the run from " + run.Foot.ToString("F1") + " up to " + run.Head.ToString("F1") + ", " + end);
					continue;
				}
				links.Add(new LadderRuns.Ladder { Foot = below, Head = above });
				foreach (Pathfinding.AgentType agent in NavmeshRoofs.VikingAgents)
				{
					Pathfinding.AgentSettings settings = pathfinding.GetSettings(agent);
					if (settings == null)
					{
						continue;
					}
					NavMeshLinkInstance instance = NavMesh.AddLink(new NavMeshLinkData { startPosition = below, endPosition = above, width = 0f, costModifier = -1f, bidirectional = true, agentTypeID = settings.m_build.agentTypeID, area = LadderArea });
					if (NavMesh.IsLinkValid(instance))
					{
						instances.Add(instance);
					}
				}
			}
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Ladder: linked " + links.Count + " runs of the " + ladders.Count + " ladders loaded for the vikings to climb" + ((unlinked.Count > 0) ? ", leaving " + unlinked.Count + " with no floor out from their foot or past their head" : "") + ((inTowers > 0) ? ", and leaving out the " + inTowers + " inside the cities' towers" : "") + ((unlinked.Count > 0) ? " - unlinked: " + string.Join(" | ", unlinked) : ""));
			}
		}

		/// <summary>
		/// Finds the floor under a spot by a ladder
		/// </summary>
		/// <param name="spot">The spot, about at the floor's height</param>
		/// <param name="floor">Set to where the floor is</param>
		/// <returns>False when there's none within FloorAbove above it or FloorDrop - FloorAbove below</returns>
		private static bool Floor(Vector3 spot, out Vector3 floor)
		{
			if (floorMask == 0)
			{
				floorMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
			}
			floor = spot;
			if (!Physics.Raycast(spot + Vector3.up * FloorAbove, Vector3.down, out RaycastHit hit, FloorDrop, floorMask, QueryTriggerInteraction.Ignore))
			{
				return(false);
			}
			floor = hit.point;
			return(true);
		}

		/// <summary>
		/// Gets the links made for the ladders in the last look, for kri_vv_navmesh to draw (see NavmeshView)
		/// </summary>
		/// <returns>The links, each with its foot at the floor below and its head at the floor above</returns>
		public static IReadOnlyList<LadderRuns.Ladder> Links()
		{
			return(links);
		}

		/// <summary>
		/// Checks whether a viking stands on the steps of one of the linked runs, off the floors at its ends (see
		/// LadderRuns.OnRungs)
		/// </summary>
		/// <param name="point">Where it stands</param>
		/// <param name="link">Set to the run's link, its foot at the floor below and its head at the floor above</param>
		/// <returns>True when it's climbing one</returns>
		public static bool OnLadder(Vector3 point, out LadderRuns.Ladder link)
		{
			foreach (LadderRuns.Ladder each in links)
			{
				if (LadderRuns.OnRungs(each, point))
				{
					link = each;
					return(true);
				}
			}
			link = default(LadderRuns.Ladder);
			return(false);
		}

		/// <summary>
		/// Finds the linked run nearest a point among those it's near (see LadderRuns.Near), for the log
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="reach">How far from a run's line it can be seen from above, and past its ends, in meters</param>
		/// <param name="rise">How far above or below its slope it can be, in meters</param>
		/// <param name="link">Set to the run's link, its foot at the floor below and its head at the floor above</param>
		/// <returns>True when it's near one</returns>
		public static bool NearLink(Vector3 point, float reach, float rise, out LadderRuns.Ladder link)
		{
			link = default(LadderRuns.Ladder);
			bool found = false;
			float best = float.MaxValue;
			foreach (LadderRuns.Ladder each in links)
			{
				if (!LadderRuns.Near(each, point, reach, rise))
				{
					continue;
				}
				LadderRuns.Along(each, point, out float side);
				if (side < best)
				{
					best = side;
					link = each;
					found = true;
				}
			}
			return(found);
		}

		/// <summary>
		/// Keeps the ends of the links in a path the game is cleaning up (see LadderRuns.KeepLinks)
		/// </summary>
		/// <param name="path">The path's corners</param>
		/// <param name="start">The corner it starts at</param>
		/// <param name="next">The corner it picked as the next to keep</param>
		/// <returns>The next corner to keep</returns>
		public static int KeepLinks(List<Vector3> path, int start, int next)
		{
			return((links.Count == 0) ? next : LadderRuns.KeepLinks(path, start, next, links));
		}

		/// <summary>
		/// Takes the links out of the navmesh
		/// </summary>
		private static void RemoveLinks()
		{
			foreach (NavMeshLinkInstance instance in instances)
			{
				NavMesh.RemoveLink(instance);
			}
			instances.Clear();
			links.Clear();
		}

		/// <summary>
		/// Takes the links out and forgets the ladders found - as the world is left and the mod is turned off - so
		/// they're found and linked again once it's back
		/// </summary>
		public static void RemoveAll()
		{
			RemoveLinks();
			ladders = new List<LadderRuns.Ladder>();
			linkedIn = null;
			nextScan = 0f;
		}
	}
}
