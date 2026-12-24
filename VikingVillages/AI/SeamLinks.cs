using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Joins the vikings' navmesh across the edges between its tiles wherever the game's own links along an edge leave a
	/// floor unjoined (see Pathfinding.ConnectAlongEdge). The game lays a link at each floor it hits looking down, at
	/// the height of what it hit, but on stairs the navmesh is a smoothed slope over the steps, so a link at a step's
	/// height can miss it and join nothing - leaving a wall's stairs cut in two where a tile's edge crosses them. At
	/// every meter along each edge between two built tiles, for each surface found below, this looks for the navmesh
	/// just either side of the edge, and where the two sides don't already join within a short walk and nothing solid
	/// stands between them, lays a link straight across like the game's
	/// </summary>
	/// <remarks>
	/// The game builds a tile again every few seconds while creatures find paths across it, mostly the same as before.
	/// An edge notes the hashes of the sources its two tiles were built from as its links were laid (see
	/// NavmeshSources), and is only done again once either tile is built from other sources, or RedoAfter after it was
	/// done
	/// </remarks>
	internal static class SeamLinks
	{
		/// <summary>
		/// How often the tiles are looked through for edges to do again, in seconds, and how many edges are done a frame
		/// </summary>
		private const float ScanInterval = 2f;
		private const int EdgesPerFrame = 1;

		/// <summary>
		/// How long after an edge was done it's done again whatever its tiles were built from, in seconds
		/// </summary>
		internal const float RedoAfter = 600f;

		/// <summary>
		/// What WhyRedo gives for an edge whose tiles were built again from the same sources
		/// </summary>
		internal const string SameSources = "built from the same sources";

		/// <summary>
		/// How far apart along an edge it's looked at, in meters - every meter, like the game's links
		/// </summary>
		private const float Spacing = 1f;

		/// <summary>
		/// How far out either side of the edge the navmesh is looked for, how far from there it can be found, and how far
		/// along the edge from the point looked at, in meters
		/// </summary>
		private const float Probe = 0.75f;
		private const float SampleReach = 1f;
		private const float SideSlip = 0.5f;

		/// <summary>
		/// How far apart in height the two sides' points can be to be linked, in meters - a stair's rise over a meter and
		/// a half, with room to spare
		/// </summary>
		private const float MostRise = 1.5f;

		/// <summary>
		/// How long a way between the two sides' points can be and still count as joined already, in meters
		/// </summary>
		private const float JoinedWalk = 3f;

		/// <summary>
		/// How near two links' ends at one point along an edge have to be to be the same floor, in meters
		/// </summary>
		private const float SameFloor = 0.3f;

		/// <summary>
		/// How wide each link is, in meters, and the area the game's own links are in
		/// </summary>
		private const float LinkWidth = 1f;
		private const int LinkArea = 2;

		/// <summary>
		/// How high the game looks down from, and how far
		/// </summary>
		private const float LookFrom = 6000f;
		private const float LookReach = 10000f;

		/// <summary>
		/// An edge between two tiles - the build of each its links were laid in or last found the same in, the hashes of
		/// the sources each was built from as its links were laid and whether both were noted, when they were laid, and
		/// the links
		/// </summary>
		private class Edge
		{
			public float BuiltNear = -1f;
			public float BuiltFar = -1f;
			public NavmeshSources.Hashes SourcesNear;
			public NavmeshSources.Hashes SourcesFar;
			public bool SourcesKnown;
			public float LaidAt;
			public readonly List<NavMeshLinkInstance> Links = new List<NavMeshLinkInstance>();
		}

		/// <summary>
		/// The edges done, by the tile on their lower side and which of its edges (see Key), and those waiting to be done
		/// </summary>
		private static readonly Dictionary<Vector3Int, Edge> edges = new Dictionary<Vector3Int, Edge>();
		private static readonly Queue<Vector3Int> due = new Queue<Vector3Int>();
		private static readonly HashSet<Vector3Int> waiting = new HashSet<Vector3Int>();

		/// <summary>
		/// The game's pathfinding the links were laid in, when the tiles are next looked through, the surfaces hit looking
		/// down and a path to check the sides are joined in
		/// </summary>
		private static Pathfinding linkedIn;
		private static float nextScan;
		private static readonly RaycastHit[] found = new RaycastHit[255];
		private static NavMeshPath path;

		/// <summary>
		/// How many links are laid now
		/// </summary>
		public static int Count
		{
			get
			{
				int count = 0;
				foreach (Edge edge in edges.Values)
				{
					count += edge.Links.Count;
				}
				return(count);
			}
		}

		/// <summary>
		/// Every ScanInterval seconds looks through the built tiles for edges to do again (see Scan), and does
		/// EdgesPerFrame of those waiting each frame
		/// </summary>
		public static void Update()
		{
			Pathfinding pathfinding = Pathfinding.instance;
			if (pathfinding != linkedIn)
			{
				RemoveAll();
				linkedIn = pathfinding;
			}
			if (pathfinding == null)
			{
				return;
			}
			if (Time.time >= nextScan)
			{
				nextScan = Time.time + ScanInterval;
				Scan(pathfinding);
			}
			for (int i = 0; i < EdgesPerFrame && due.Count > 0; i++)
			{
				Vector3Int key = due.Dequeue();
				waiting.Remove(key);
				Redo(pathfinding, key);
			}
		}

		/// <summary>
		/// Takes every link away, as the world is left or the mod is turned off
		/// </summary>
		public static void RemoveAll()
		{
			foreach (Edge edge in edges.Values)
			{
				RemoveLinks(edge);
			}
			edges.Clear();
			due.Clear();
			waiting.Clear();
			linkedIn = null;
			nextScan = 0f;
		}

		/// <summary>
		/// Makes the key an edge is kept by - the tile on its lower side, and for the vikings' kind of creature, which of
		/// that tile's edges it is
		/// </summary>
		/// <param name="tile">The tile's column, row and kind of creature, as the game keys its tiles</param>
		/// <param name="axis">0 for the tile's edge toward +x, 1 for its edge toward +z</param>
		/// <returns>The key</returns>
		internal static Vector3Int Key(Vector3Int tile, int axis)
		{
			return(new Vector3Int(tile.x, tile.y, tile.z * 2 + axis));
		}

		/// <summary>
		/// Finds a point along one of a tile's far edges
		/// </summary>
		/// <param name="center">The tile's middle</param>
		/// <param name="tileSize">How wide a tile is, in meters</param>
		/// <param name="axis">0 for its edge toward +x, 1 for its edge toward +z</param>
		/// <param name="along">How far along the edge from its low end, in meters</param>
		/// <returns>The point, at the middle's height</returns>
		internal static Vector3 EdgePoint(Vector3 center, float tileSize, int axis, float along)
		{
			float half = tileSize / 2f;
			return((axis == 0) ? new Vector3(center.x + half, center.y, center.z - half + along) : new Vector3(center.x - half + along, center.y, center.z + half));
		}

		/// <summary>
		/// Gets the direction across one of a tile's far edges, out of the tile
		/// </summary>
		/// <param name="axis">0 for its edge toward +x, 1 for its edge toward +z</param>
		/// <returns>The direction</returns>
		internal static Vector3 Across(int axis)
		{
			return((axis == 0) ? Vector3.right : Vector3.forward);
		}

		/// <summary>
		/// Checks whether a point found on the navmesh lies on the side of an edge it was looked for on, and near enough
		/// the point along the edge it was looked for from
		/// </summary>
		/// <param name="edgePoint">The point on the edge</param>
		/// <param name="side">The direction across the edge toward the side</param>
		/// <param name="point">The point found</param>
		/// <param name="slip">How far along the edge from the point on it the point found can be, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool OnSide(Vector3 edgePoint, Vector3 side, Vector3 point, float slip)
		{
			Vector3 offset = point - edgePoint;
			offset.y = 0f;
			float outward = Vector3.Dot(offset, side);
			float along = (offset - side * outward).magnitude;
			return(outward > 0f && along <= slip);
		}

		/// <summary>
		/// Looks through the game's built tiles for the vikings' kinds of creature, queuing each edge between two built
		/// tiles that's new or due to be done again (see WhyRedo) - keeping the links of one whose tiles were built again
		/// from the same sources - and taking away the links of edges whose tiles are gone or being built
		/// </summary>
		/// <param name="pathfinding">The game's pathfinding</param>
		private static void Scan(Pathfinding pathfinding)
		{
			HashSet<Vector3Int> seen = new HashSet<Vector3Int>();
			foreach (KeyValuePair<Vector3Int, Pathfinding.NavMeshTile> each in pathfinding.m_tiles)
			{
				if (!IsVikings(each.Key.z) || !Built(pathfinding, each.Value))
				{
					continue;
				}
				for (int axis = 0; axis < 2; axis++)
				{
					Vector3Int other = each.Key + ((axis == 0) ? new Vector3Int(1, 0, 0) : new Vector3Int(0, 1, 0));
					if (!pathfinding.m_tiles.TryGetValue(other, out Pathfinding.NavMeshTile far) || !Built(pathfinding, far))
					{
						continue;
					}
					Vector3Int key = Key(each.Key, axis);
					seen.Add(key);
					if (waiting.Contains(key))
					{
						continue;
					}
					if (!edges.TryGetValue(key, out Edge edge))
					{
						waiting.Add(key);
						due.Enqueue(key);
						continue;
					}
					bool sameBuilds = (edge.BuiltNear == each.Value.m_buildTime && edge.BuiltFar == far.m_buildTime);
					bool nearKnown = NavmeshSources.TryGet(each.Key, out NavmeshSources.Hashes nearNow);
					bool farKnown = NavmeshSources.TryGet(other, out NavmeshSources.Hashes farNow);
					string why = WhyRedo(sameBuilds, edge.LaidAt, Time.time, edge.SourcesKnown, edge.SourcesNear, edge.SourcesFar, (nearKnown && farKnown), nearNow, farNow);
					if (why == null)
					{
						continue;
					}
					if (why == SameSources)
					{
						edge.BuiltNear = each.Value.m_buildTime;
						edge.BuiltFar = far.m_buildTime;
						TestLog.Count("Seam links rechecked", SameSources + ", links kept");
						continue;
					}
					TestLog.Count("Seam links rechecked", why + ", done again");
					waiting.Add(key);
					due.Enqueue(key);
				}
			}
			List<Vector3Int> gone = new List<Vector3Int>();
			foreach (KeyValuePair<Vector3Int, Edge> each in edges)
			{
				if (!seen.Contains(each.Key))
				{
					RemoveLinks(each.Value);
					gone.Add(each.Key);
				}
			}
			foreach (Vector3Int key in gone)
			{
				edges.Remove(key);
			}
		}

		/// <summary>
		/// Works out whether an edge whose links are laid is due to be done again - RedoAfter after it was done, and
		/// otherwise once either of its tiles was built again from other sources, or when they weren't noted
		/// </summary>
		/// <param name="sameBuilds">Whether both tiles are still the builds its links were laid in or last found the
		/// same in</param>
		/// <param name="laidAt">When its links were laid</param>
		/// <param name="now">The time now</param>
		/// <param name="known">Whether both tiles' sources were noted as its links were laid</param>
		/// <param name="nearWas">The hash of the near tile's sources then</param>
		/// <param name="farWas">The hash of the far tile's sources then</param>
		/// <param name="knownNow">Whether both tiles' sources are noted now</param>
		/// <param name="nearNow">The hash of the near tile's sources now</param>
		/// <param name="farNow">The hash of the far tile's sources now</param>
		/// <returns>Null when it's up to date, SameSources when its tiles were built again from the same sources, or
		/// why it's done again, for the log</returns>
		internal static string WhyRedo(bool sameBuilds, float laidAt, float now, bool known, NavmeshSources.Hashes nearWas, NavmeshSources.Hashes farWas, bool knownNow, NavmeshSources.Hashes nearNow, NavmeshSources.Hashes farNow)
		{
			if (now - laidAt >= RedoAfter)
			{
				return(RedoAfter.ToString("F0") + "s passed since it was done");
			}
			if (sameBuilds)
			{
				return(null);
			}
			if (!known || !knownNow)
			{
				return("its sources not noted");
			}
			string changed = NavmeshSources.WhatChanged(nearWas, nearNow);
			if (changed == null)
			{
				changed = NavmeshSources.WhatChanged(farWas, farNow);
			}
			return(changed ?? SameSources);
		}

		/// <summary>
		/// Lays an edge's links again - at every Spacing along it, for each surface hit looking down, linking the navmesh
		/// just either side of the edge where the two sides don't already join within JoinedWalk and nothing solid stands
		/// between them (see Blocked) - noting the hashes of the sources its tiles were built from
		/// </summary>
		/// <param name="pathfinding">The game's pathfinding</param>
		/// <param name="key">The edge's key (see Key)</param>
		private static void Redo(Pathfinding pathfinding, Vector3Int key)
		{
			Vector3Int nearId = new Vector3Int(key.x, key.y, key.z / 2);
			int axis = key.z % 2;
			Vector3Int farId = nearId + ((axis == 0) ? new Vector3Int(1, 0, 0) : new Vector3Int(0, 1, 0));
			if (!pathfinding.m_tiles.TryGetValue(nearId, out Pathfinding.NavMeshTile near) || !pathfinding.m_tiles.TryGetValue(farId, out Pathfinding.NavMeshTile far) || !Built(pathfinding, near) || !Built(pathfinding, far))
			{
				return;
			}
			if (!edges.TryGetValue(key, out Edge edge))
			{
				edge = new Edge();
				edges[key] = edge;
			}
			RemoveLinks(edge);
			edge.BuiltNear = near.m_buildTime;
			edge.BuiltFar = far.m_buildTime;
			bool nearKnown = NavmeshSources.TryGet(nearId, out edge.SourcesNear);
			bool farKnown = NavmeshSources.TryGet(farId, out edge.SourcesFar);
			edge.SourcesKnown = (nearKnown && farKnown);
			edge.LaidAt = Time.time;
			Pathfinding.AgentSettings settings = pathfinding.GetSettings((Pathfinding.AgentType)nearId.z);
			NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = settings.m_build.agentTypeID, areaMask = settings.m_areaMask };
			if (path == null)
			{
				path = new NavMeshPath();
			}
			Vector3 across = Across(axis);
			float tileSize = pathfinding.m_tileSize;
			List<Vector3> starts = new List<Vector3>();
			for (float along = Spacing / 2f; along < tileSize; along += Spacing)
			{
				Vector3 top = EdgePoint(near.m_center, tileSize, axis, along);
				top.y = LookFrom;
				int count = Physics.RaycastNonAlloc(top, Vector3.down, found, LookReach, pathfinding.m_layers.value);
				starts.Clear();
				for (int i = 0; i < count; i++)
				{
					Vector3 edgePoint = new Vector3(top.x, found[i].point.y, top.z);
					if (!FindSide(edgePoint, -across, filter, out Vector3 from) || !FindSide(edgePoint, across, filter, out Vector3 to) || Mathf.Abs(to.y - from.y) > MostRise || Laid(starts, from))
					{
						continue;
					}
					if (Blocked(from, to, pathfinding.m_layers.value))
					{
						TestLog.Count("Seam links left out", "something solid between its ends");
						continue;
					}
					if (Joined(from, to, filter))
					{
						continue;
					}
					NavMeshLinkInstance link = NavMesh.AddLink(new NavMeshLinkData { startPosition = from, endPosition = to, width = LinkWidth, costModifier = pathfinding.m_linkCost, bidirectional = true, agentTypeID = settings.m_build.agentTypeID, area = LinkArea });
					if (NavMesh.IsLinkValid(link))
					{
						edge.Links.Add(link);
						starts.Add(from);
					}
				}
			}
		}

		/// <summary>
		/// Looks for the navmesh just to one side of a point on an edge, at its height
		/// </summary>
		/// <param name="edgePoint">The point on the edge</param>
		/// <param name="side">The direction across the edge toward the side</param>
		/// <param name="filter">The kind of creature's query filter</param>
		/// <param name="point">Set to the point found</param>
		/// <returns>True when one was found on that side, within SideSlip along the edge</returns>
		private static bool FindSide(Vector3 edgePoint, Vector3 side, NavMeshQueryFilter filter, out Vector3 point)
		{
			point = edgePoint;
			if (!NavMesh.SamplePosition(edgePoint + side * Probe, out NavMeshHit hit, SampleReach, filter) || !OnSide(edgePoint, side, hit.position, SideSlip))
			{
				return(false);
			}
			point = hit.position;
			return(true);
		}

		/// <summary>
		/// Checks whether something solid stands between a link's two ends, like a wall built on or beside the edge with
		/// the ground on one side and a house's floor on the other - looking along the way between them at a viking's
		/// knees and its body, as the game's own links are left out where a wall stands on the edge (see
		/// NavmeshStitch.Walled). The terrain doesn't count, nor does a leaf of a stake wall's gate, which the Vikings walk
		/// through (see WallGatePaths) - every navmesh these links join is one the Vikings walk on
		/// </summary>
		/// <param name="from">The link's end on one side</param>
		/// <param name="to">Its end on the other</param>
		/// <param name="layers">The layers the navmesh is built from</param>
		/// <returns>True when something stands between them</returns>
		private static bool Blocked(Vector3 from, Vector3 to, int layers)
		{
			if (terrainLayer < 0)
			{
				terrainLayer = LayerMask.NameToLayer("terrain");
			}
			int solid = ((terrainLayer >= 0) ? layers & ~(1 << terrainLayer) : layers);
			Vector3 way = to - from;
			float length = way.magnitude;
			if (length < 0.01f)
			{
				return(false);
			}
			Vector3 direction = way / length;
			foreach (float height in LookHeights)
			{
				int count = Physics.RaycastNonAlloc(from + Vector3.up * height, direction, blockHits, length, solid, QueryTriggerInteraction.Ignore);
				for (int i = 0; i < count; i++)
				{
					if (!VillageStakeWall.IsWallGateLeaf(blockHits[i].collider, out Door _))
					{
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// How far above a link's ends the way between them is looked along for something solid, in meters - a viking's
		/// knees and its body, as it's looked at for what holds a viking up
		/// </summary>
		private static readonly float[] LookHeights = { 0.4f, 1.2f };

		/// <summary>
		/// What's found between a link's ends, and the terrain's layer, left out of what counts, or -1 until it's looked up
		/// </summary>
		private static readonly RaycastHit[] blockHits = new RaycastHit[16];
		private static int terrainLayer = -1;

		/// <summary>
		/// Checks whether a link from near a point was laid at this point along the edge already, from another surface hit
		/// on the same floor
		/// </summary>
		/// <param name="starts">Where the links at this point start</param>
		/// <param name="from">Where this one would start</param>
		/// <returns>True when one was</returns>
		private static bool Laid(List<Vector3> starts, Vector3 from)
		{
			foreach (Vector3 start in starts)
			{
				if (Vector3.Distance(start, from) <= SameFloor)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether two points either side of an edge are joined already, by a way no longer than JoinedWalk
		/// </summary>
		/// <param name="from">The point on one side</param>
		/// <param name="to">The point on the other</param>
		/// <param name="filter">The kind of creature's query filter</param>
		/// <returns>True when they are</returns>
		private static bool Joined(Vector3 from, Vector3 to, NavMeshQueryFilter filter)
		{
			return(NavMesh.CalculatePath(from, to, filter, path) && path.status == NavMeshPathStatus.PathComplete && Kriona.Ground.NavmeshPoints.PathLength(path.corners) <= JoinedWalk);
		}

		/// <summary>
		/// Checks whether a tile is built and not being built again now
		/// </summary>
		/// <param name="pathfinding">The game's pathfinding</param>
		/// <param name="tile">The tile</param>
		/// <returns>True when it is</returns>
		private static bool Built(Pathfinding pathfinding, Pathfinding.NavMeshTile tile)
		{
			return(tile.m_buildTime >= 0f && tile != pathfinding.m_buildTile && tile.m_instance.valid);
		}

		/// <summary>
		/// Checks whether a kind of creature's navmesh is one the vikings walk on (see NavmeshRoofs.VikingAgents)
		/// </summary>
		/// <param name="agentType">The kind, as the game keys its tiles</param>
		/// <returns>True when it is</returns>
		private static bool IsVikings(int agentType)
		{
			foreach (Pathfinding.AgentType each in NavmeshRoofs.VikingAgents)
			{
				if ((int)each == agentType)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Takes an edge's links away
		/// </summary>
		/// <param name="edge">The edge</param>
		private static void RemoveLinks(Edge edge)
		{
			foreach (NavMeshLinkInstance link in edge.Links)
			{
				if (NavMesh.IsLinkValid(link))
				{
					NavMesh.RemoveLink(link);
				}
			}
			edge.Links.Clear();
		}
	}
}
