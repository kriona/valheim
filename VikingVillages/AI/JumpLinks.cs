using System.Collections.Generic;
using System.Diagnostics;
using Kriona.Ground;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Joins the vikings' navmesh with a link wherever they can jump from one floor to another the way a player does -
	/// up onto a ledge, down off one or across a gap (see JumpArc) - so their paths plan the jump rather than ending at
	/// the ledge, and a viking jumps it as its path reaches it (see VillageLife.StartLinkJump and
	/// DvergrLife.UpdateLinkJump). Each navmesh tile near a viking is looked through a meter at a time for the navmesh's
	/// edges, and from each edge out across it for where a jump lands. A jump is linked when it lands where a short walk
	/// doesn't reach already, on ground the viking can stand on, never onto or off a roof, onto a stone fence, into water, by a fire's flames, or into or out of a pen
	/// or field, nor along one floor where a door's leaf swings
	/// </summary>
	/// <remarks>
	/// The links are in a navmesh area of their own, which the humanoids' area masks leave out, so the other creatures
	/// that walk as humanoids, which can't jump them, never take them. A living viking's AI lets it back in while it
	/// runs (see NavmeshRoofs.StartAvoiding). Each client links the tiles near the vikings it has loaded. A link a
	/// viking misses FailsMax times running is taken out until DeadFor has passed, when its tile is looked through again
	///
	/// The game builds a tile again every few seconds while creatures find paths across it, mostly the same as before.
	/// A look through a tile notes the hash of the sources it was built from (see NavmeshSources), and a tile built
	/// again is only looked through again once it's built from other sources, or RelookAfter after its last look, for
	/// what changes its jumps without changing its navmesh, like a field marked out - or at once when a ladder's link
	/// near it changes (see LookAgainNear). A tile no viking is near any more
	/// loses its links but keeps its jumps until then, and has them laid again without a look when a viking comes back
	/// near it while it's built from the same sources
	/// </remarks>
	internal static class JumpLinks
	{
		/// <summary>
		/// The navmesh area the links are in, after the ladders', and as a mask
		/// </summary>
		public const int JumpArea = 11;
		public const int AreaMask = 1 << JumpArea;

		/// <summary>
		/// How often the tiles are looked through for those to link again, in seconds, how long after a tile was last
		/// linked a build of it again is checked for a change to its navmesh, and how long after it's looked through
		/// again whatever the navmesh
		/// </summary>
		private const float ScanInterval = 2f;
		private const float RescanAfter = 30f;
		internal const float RelookAfter = 600f;

		/// <summary>
		/// How long the looks through tiles can take in a frame, and in a second, in milliseconds - the second's budget
		/// keeps a faster frame rate from spending more
		/// </summary>
		internal const double FrameBudget = 1.0;
		internal const double SecondBudget = 20.0;

		/// <summary>
		/// How far from a tile, seen from above, a viking has to be for the tile to be linked, in meters
		/// </summary>
		private const float VikingReach = 32f;

		/// <summary>
		/// How far apart the spots looked down at are, how near the navmesh's edge one has to be for its edge to be
		/// looked across, and how near the tile's side an edge has to be for a jump straight across it to be left out,
		/// as the game's own links join the tiles there, in meters
		/// </summary>
		private const float Spacing = 1f;
		private const float EdgeReach = 0.75f;
		private const float BorderReach = 0.75f;

		/// <summary>
		/// How near both ends of two links going the same way have to be for the second to be left out as the same jump,
		/// in meters (see Same)
		/// </summary>
		private const float SameLink = 1.5f;

		/// <summary>
		/// How long a walk between a jump's two ends can be and still count as joined already, in meters, and how many
		/// polygons the search for it looks through before counting them as not
		/// </summary>
		private const float JoinedWalk = 8f;
		private const int JoinedPolygons = 64;

		/// <summary>
		/// How far past a viking's body a fire's flames keep a jump from landing, in meters
		/// </summary>
		private const float FlameClear = 1f;

		/// <summary>
		/// How far past a door's leaf the navmesh keeps its paths back from it, in meters - the humanoids' radius (see
		/// Pathfinding.SetupAgents)
		/// </summary>
		private const float LeafClear = 0.4f;

		/// <summary>
		/// How high the game looks down from, and how far
		/// </summary>
		private const float LookFrom = 6000f;
		private const float LookReach = 10000f;

		/// <summary>
		/// How far from a link's start a viking can stand to jump it, across the ground and up or down, and how near its
		/// end the next corner of the viking's path has to be for the path to go through it, in meters
		/// </summary>
		internal const float StartReach = 1f;
		internal const float StartRise = 0.6f;
		internal const float EndReach = 0.5f;

		/// <summary>
		/// How near its end a viking has to land for a jump to count as made, across the ground and up or down, in meters
		/// </summary>
		internal const float LandedReach = 1.5f;
		internal const float LandedRise = 0.6f;

		/// <summary>
		/// How near each end of a jump has to be to the other end of the last one to count as going back over it, in
		/// meters, and how soon after landing, in seconds (see GoesBack)
		/// </summary>
		private const float BackReach = 1f;
		private const float BackWithin = 4f;

		/// <summary>
		/// How many times running the vikings can miss a jump before its link is taken out, and for how long, in seconds
		/// </summary>
		private const int FailsMax = 2;
		private const float DeadFor = 300f;

		/// <summary>
		/// How wide the squares the links are found by are, in meters
		/// </summary>
		private const float CellSize = 4f;

		/// <summary>
		/// A jump from one spot on the navmesh to another
		/// </summary>
		internal class Link
		{
			public Vector3 Start;
			public Vector3 End;
			public NavMeshLinkInstance Instance;
			public int Fails;
			public Vector3Int Tile;
		}

		/// <summary>
		/// Whether a tile's links are up to date, or why it's looked through (see Due)
		/// </summary>
		internal enum TileState
		{
			UpToDate,
			Check,
			New,
			Changed,
			Revived,
			Stale,
			LaddersChanged
		}

		/// <summary>
		/// A tile's links, the game's build of the tile they were found in or last found the same in, when they were
		/// found, the hash of the sources the tile was built from as the look began (see NavmeshSources) and whether
		/// they were noted, whether a jump taken out of it has come back, and whether a ladder's link near it changed
		/// </summary>
		private class TileLinks
		{
			public float Built = -1f;
			public float LinkedAt;
			public List<Link> Links = new List<Link>();
			public NavmeshSources.Hashes Sources;
			public bool SourcesKnown;
			public bool Revived;
			public bool LaddersChanged;
		}

		/// <summary>
		/// The jumps a tile had as it dropped out of the links (see Drop), when they were found and the hash of the
		/// sources the tile was built from then
		/// </summary>
		private class Dropped
		{
			public float LinkedAt;
			public NavmeshSources.Hashes Sources;
			public List<Link> Links;
		}

		/// <summary>
		/// How many dropped tiles' jumps are kept at most - the oldest found go first
		/// </summary>
		internal const int DroppedMax = 256;

		/// <summary>
		/// A look through a tile in progress - the tile, when the game built it, the hash of the sources it was built
		/// from and whether they were noted, why it's looked through, whether a ladder's link near it changed since the look
		/// began, the spot looked down at next, how fast an unskilled viking's jump goes up, the edges looked across so far
		/// and the jumps found
		/// </summary>
		private class Look
		{
			public Vector3Int Tile;
			public Vector3 Center;
			public float Built;
			public NavmeshSources.Hashes Sources;
			public bool SourcesKnown;
			public TileState Why;
			public bool LaddersChanged;
			public int Next;
			public float Up;
			public NavMeshQueryFilter Filter;
			public readonly HashSet<Vector3Int> Edges = new HashSet<Vector3Int>();
			public readonly List<Link> Found = new List<Link>();
		}

		/// <summary>
		/// Each linked tile's links, by the game's key for the tile, the tiles waiting to be looked through with why, and
		/// the one being looked through now
		/// </summary>
		private static readonly Dictionary<Vector3Int, TileLinks> tiles = new Dictionary<Vector3Int, TileLinks>();
		private static readonly Queue<Vector3Int> due = new Queue<Vector3Int>();
		private static readonly Dictionary<Vector3Int, TileState> waiting = new Dictionary<Vector3Int, TileState>();
		private static Look current;

		/// <summary>
		/// The jumps of tiles that dropped out of the links, by the game's key for the tile, to lay again without a look
		/// when the tile comes back built from the same sources (see LayAgain)
		/// </summary>
		private static readonly Dictionary<Vector3Int, Dropped> dropped = new Dictionary<Vector3Int, Dropped>();

		/// <summary>
		/// The links by the square their start is in, for finding the one a viking stands at
		/// </summary>
		private static readonly Dictionary<Vector2Int, List<Link>> byCell = new Dictionary<Vector2Int, List<Link>>();

		/// <summary>
		/// The jumps taken out for being missed, by their ends' squares (see DeadKey), until when, and the tile each was
		/// found in
		/// </summary>
		private static readonly Dictionary<(Vector3Int, Vector3Int), (float Until, Vector3Int Tile)> dead = new Dictionary<(Vector3Int, Vector3Int), (float Until, Vector3Int Tile)>();

		/// <summary>
		/// The game's pathfinding the links were made in and its humanoids' area masks set for, when the tiles are next
		/// looked through, the surfaces hit looking down, a path to check two ends are joined in, the vikings' places, a
		/// clock for the budgets, how long the looks took in the second so far and when that second ends
		/// </summary>
		private static Pathfinding linkedIn;
		private static float nextScan;
		private static readonly RaycastHit[] found = new RaycastHit[64];
		private static NavMeshPath path;
		private static readonly List<Vector3> vikings = new List<Vector3>();
		private static readonly Stopwatch clock = new Stopwatch();
		private static double spentThisSecond;
		private static float secondEnds;

		/// <summary>
		/// How many links are laid now
		/// </summary>
		public static int Count
		{
			get
			{
				int count = 0;
				foreach (TileLinks each in tiles.Values)
				{
					count += each.Links.Count;
				}
				return(count);
			}
		}

		/// <summary>
		/// Leaves the links' area out of the humanoids' area masks once the game's pathfinding is up, every ScanInterval
		/// seconds queues the tiles near a viking whose links aren't up to date (see Scan), and looks through the next
		/// tile within FrameBudget and SecondBudget
		/// </summary>
		public static void Update()
		{
			Pathfinding pathfinding = Pathfinding.instance;
			if (pathfinding == null)
			{
				// Compared by reference, since Unity's == finds a destroyed Pathfinding equal to null
				if (!ReferenceEquals(linkedIn, null))
				{
					RemoveAll();
					linkedIn = null;
				}
				return;
			}
			if (pathfinding != linkedIn)
			{
				RemoveAll();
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
			if (Time.time >= nextScan)
			{
				nextScan = Time.time + ScanInterval;
				Scan(pathfinding);
			}
			Work(pathfinding);
		}

		/// <summary>
		/// Takes every link away and forgets the tiles, as the world is left or the mod is turned off
		/// </summary>
		public static void RemoveAll()
		{
			foreach (TileLinks each in tiles.Values)
			{
				RemoveLinks(each);
			}
			tiles.Clear();
			dropped.Clear();
			due.Clear();
			waiting.Clear();
			byCell.Clear();
			dead.Clear();
			current = null;
			linkedIn = null;
			nextScan = 0f;
			spentThisSecond = 0.0;
			secondEnds = 0f;
		}

		/// <summary>
		/// Queues each built tile of the vikings' kinds of creature near a viking (see NearViking) whose links aren't up
		/// to date (see Due), checking a tile built again for a change to its navmesh first, and takes away the links of
		/// tiles that are gone or have no viking near, keeping their jumps (see Drop). A tile back near a viking that's
		/// built from the same sources as when its jumps were found has them laid again without a look (see LayAgain). A
		/// tile the game is building now keeps its links until it's built
		/// </summary>
		/// <param name="pathfinding">The game's pathfinding</param>
		private static void Scan(Pathfinding pathfinding)
		{
			vikings.Clear();
			foreach (VillageLife life in VillageLife.All)
			{
				if (life != null && life.isActiveAndEnabled)
				{
					vikings.Add(life.transform.position);
				}
			}
			foreach (DvergrLife life in DvergrLife.All)
			{
				if (life != null && life.isActiveAndEnabled)
				{
					vikings.Add(life.transform.position);
				}
			}
			Revive();
			ForgetDropped(Time.time);
			HashSet<Vector3Int> seen = new HashSet<Vector3Int>();
			foreach (KeyValuePair<Vector3Int, Pathfinding.NavMeshTile> each in pathfinding.m_tiles)
			{
				if (!IsVikings(each.Key.z) || !NearViking(each.Value.m_center, pathfinding.m_tileSize / 2f))
				{
					continue;
				}
				seen.Add(each.Key);
				if (!Built(pathfinding, each.Value) || waiting.ContainsKey(each.Key) || (current != null && current.Tile == each.Key))
				{
					continue;
				}
				TileState state = TileState.New;
				if (tiles.TryGetValue(each.Key, out TileLinks linked))
				{
					state = (linked.LaddersChanged ? TileState.LaddersChanged : Due(linked.Revived, linked.Built, each.Value.m_buildTime, linked.LinkedAt, Time.time));
				}
				else if (dropped.TryGetValue(each.Key, out Dropped kept))
				{
					dropped.Remove(each.Key);
					string changed = "its sources not noted";
					if (NavmeshSources.TryGet(each.Key, out NavmeshSources.Hashes sourcesNow))
					{
						changed = NavmeshSources.WhatChanged(kept.Sources, sourcesNow);
					}
					if (changed == null)
					{
						LayAgain(pathfinding, each.Key, each.Value.m_buildTime, kept);
						TestLog.Count("Jump links rechecked", "back in reach built from the same sources, links laid again");
						continue;
					}
					TestLog.Count("Jump links rechecked", "back in reach, " + changed + ", looked through again");
				}
				if (state == TileState.Check)
				{
					string changed = "its sources not noted";
					if (linked.SourcesKnown && NavmeshSources.TryGet(each.Key, out NavmeshSources.Hashes now))
					{
						changed = NavmeshSources.WhatChanged(linked.Sources, now);
					}
					if (changed == null)
					{
						linked.Built = each.Value.m_buildTime;
						TestLog.Count("Jump links rechecked", "built from the same sources, links kept");
						continue;
					}
					state = TileState.Changed;
					TestLog.Count("Jump links rechecked", changed + ", looked through again");
				}
				if (state != TileState.UpToDate)
				{
					waiting[each.Key] = state;
					due.Enqueue(each.Key);
				}
			}
			List<Vector3Int> gone = new List<Vector3Int>();
			foreach (KeyValuePair<Vector3Int, TileLinks> each in tiles)
			{
				if (!seen.Contains(each.Key))
				{
					Drop(each.Key, each.Value);
					gone.Add(each.Key);
				}
			}
			foreach (Vector3Int key in gone)
			{
				tiles.Remove(key);
			}
			if (gone.Count > 0)
			{
				Reindex();
			}
		}

		/// <summary>
		/// Forgets the jumps taken out whose DeadFor has passed, marking the tiles they were found in, for each of the
		/// vikings' kinds of creature, to be looked through again so the jumps come back - and forgetting the jumps kept
		/// for those tiles if they dropped out of the links, so they're looked through as they come back
		/// </summary>
		private static void Revive()
		{
			List<(Vector3Int, Vector3Int)> revived = new List<(Vector3Int, Vector3Int)>();
			foreach (KeyValuePair<(Vector3Int, Vector3Int), (float Until, Vector3Int Tile)> each in dead)
			{
				if (Time.time >= each.Value.Until)
				{
					revived.Add(each.Key);
				}
			}
			foreach ((Vector3Int, Vector3Int) key in revived)
			{
				Vector3Int tile = dead[key].Tile;
				dead.Remove(key);
				foreach (Pathfinding.AgentType agent in NavmeshRoofs.VikingAgents)
				{
					Vector3Int agentTile = new Vector3Int(tile.x, tile.y, (int)agent);
					if (tiles.TryGetValue(agentTile, out TileLinks linked))
					{
						linked.Revived = true;
					}
					dropped.Remove(agentTile);
				}
			}
		}

		/// <summary>
		/// Marks the tiles near the ends of ladder links that changed to be looked through again, and forgets the jumps
		/// kept for those that dropped out of the links, since the walk that leaves a jump out can go by a ladder (see
		/// Joined) and the ladders' links aren't among the sources a tile is checked by. A tile being looked through is
		/// looked through once more after
		/// </summary>
		/// <param name="ends">The links' ends</param>
		public static void LookAgainNear(List<Vector3> ends)
		{
			if (ends.Count == 0 || linkedIn == null)
			{
				return;
			}
			float half = linkedIn.m_tileSize / 2f;
			foreach (KeyValuePair<Vector3Int, TileLinks> each in tiles)
			{
				if (NearAny(linkedIn.GetTilePos(each.Key), half, ends))
				{
					each.Value.LaddersChanged = true;
				}
			}
			List<Vector3Int> forgotten = new List<Vector3Int>();
			foreach (Vector3Int key in dropped.Keys)
			{
				if (NearAny(linkedIn.GetTilePos(key), half, ends))
				{
					forgotten.Add(key);
				}
			}
			foreach (Vector3Int key in forgotten)
			{
				dropped.Remove(key);
			}
			if (current != null && NearAny(current.Center, half, ends))
			{
				current.LaddersChanged = true;
			}
		}

		/// <summary>
		/// Checks whether any of some points lies in a tile or within JoinedWalk of it, seen from above, so a walk between
		/// a jump's ends there can go by it
		/// </summary>
		/// <param name="center">The tile's middle</param>
		/// <param name="half">Half the tile's width, in meters</param>
		/// <param name="points">The points</param>
		/// <returns>True when one does</returns>
		internal static bool NearAny(Vector3 center, float half, List<Vector3> points)
		{
			foreach (Vector3 point in points)
			{
				if (InTile(center, half, point, -JoinedWalk))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Takes away the links of a tile that dropped out of the links, keeping its jumps to lay again when it comes
		/// back built from the same sources (see KeepDropped) - and once more than DroppedMax tiles' are kept, forgetting
		/// those found longest ago
		/// </summary>
		/// <param name="key">The game's key for the tile</param>
		/// <param name="linked">The tile's links</param>
		private static void Drop(Vector3Int key, TileLinks linked)
		{
			if (!linked.LaddersChanged && KeepDropped(linked.SourcesKnown, linked.Revived, linked.LinkedAt, Time.time))
			{
				dropped[key] = new Dropped { LinkedAt = linked.LinkedAt, Sources = linked.Sources, Links = linked.Links };
			}
			RemoveLinks(linked);
			while (dropped.Count > DroppedMax)
			{
				Vector3Int oldest = key;
				float oldestAt = float.MaxValue;
				foreach (KeyValuePair<Vector3Int, Dropped> each in dropped)
				{
					if (each.Value.LinkedAt < oldestAt)
					{
						oldest = each.Key;
						oldestAt = each.Value.LinkedAt;
					}
				}
				dropped.Remove(oldest);
			}
		}

		/// <summary>
		/// Checks whether a tile dropping out of the links has its jumps kept - when the sources it was built from were
		/// noted as they were found, no jump taken out of it has come back since, and RelookAfter hasn't passed since
		/// they were found
		/// </summary>
		/// <param name="sourcesKnown">Whether the tile's sources were noted as its jumps were found</param>
		/// <param name="revived">Whether a jump taken out of it has come back</param>
		/// <param name="linkedAt">When its jumps were found</param>
		/// <param name="now">The time now</param>
		/// <returns>True when they're kept</returns>
		internal static bool KeepDropped(bool sourcesKnown, bool revived, float linkedAt, float now)
		{
			return(sourcesKnown && !revived && now - linkedAt < RelookAfter);
		}

		/// <summary>
		/// Forgets the jumps kept for dropped tiles that were found RelookAfter or longer ago
		/// </summary>
		/// <param name="now">The time now</param>
		private static void ForgetDropped(float now)
		{
			List<Vector3Int> old = null;
			foreach (KeyValuePair<Vector3Int, Dropped> each in dropped)
			{
				if (now - each.Value.LinkedAt >= RelookAfter)
				{
					if (old == null)
					{
						old = new List<Vector3Int>();
					}
					old.Add(each.Key);
				}
			}
			if (old == null)
			{
				return;
			}
			foreach (Vector3Int key in old)
			{
				dropped.Remove(key);
			}
		}

		/// <summary>
		/// Lays the jumps kept for a tile that dropped out of the links again, as it comes back built from the same
		/// sources, keeping when they were found so the tile is still looked through again RelookAfter after that - all
		/// but those taken out for being missed since
		/// </summary>
		/// <param name="pathfinding">The game's pathfinding</param>
		/// <param name="key">The game's key for the tile</param>
		/// <param name="built">The game's build of the tile now</param>
		/// <param name="kept">The jumps kept</param>
		private static void LayAgain(Pathfinding pathfinding, Vector3Int key, float built, Dropped kept)
		{
			Pathfinding.AgentSettings settings = pathfinding.GetSettings((Pathfinding.AgentType)key.z);
			TileLinks linked = new TileLinks { Built = built, LinkedAt = kept.LinkedAt, Sources = kept.Sources, SourcesKnown = true };
			tiles[key] = linked;
			if (settings != null)
			{
				foreach (Link link in kept.Links)
				{
					if (Dead(link.Start, link.End))
					{
						continue;
					}
					link.Fails = 0;
					if (AddInstance(link, settings.m_build.agentTypeID))
					{
						linked.Links.Add(link);
					}
				}
			}
			Reindex();
		}

		/// <summary>
		/// Adds a link's jump to the navmesh
		/// </summary>
		/// <param name="link">The link</param>
		/// <param name="agentTypeID">The agent whose navmesh it joins</param>
		/// <returns>True when it was added</returns>
		private static bool AddInstance(Link link, int agentTypeID)
		{
			float length = Vector3.Distance(link.Start, link.End);
			link.Instance = NavMesh.AddLink(new NavMeshLinkData { startPosition = link.Start, endPosition = link.End, width = 0f, costModifier = JumpArc.LinkCost(length), bidirectional = false, agentTypeID = agentTypeID, area = JumpArea });
			return(NavMesh.IsLinkValid(link.Instance));
		}

		/// <summary>
		/// Works out whether a linked tile's links are up to date - looked through again once a jump taken out of it has
		/// come back, or RelookAfter after its last look, and otherwise checked for a change to its navmesh once the
		/// game has built it again RescanAfter or more after its last look
		/// </summary>
		/// <param name="revived">Whether a jump taken out of it has come back</param>
		/// <param name="checkedBuild">The game's build of the tile its links were found in or last found the same in</param>
		/// <param name="built">The game's build of the tile now</param>
		/// <param name="linkedAt">When its links were found</param>
		/// <param name="now">The time now</param>
		/// <returns>UpToDate, Check, Revived or Stale</returns>
		internal static TileState Due(bool revived, float checkedBuild, float built, float linkedAt, float now)
		{
			if (revived)
			{
				return(TileState.Revived);
			}
			if (now - linkedAt >= RelookAfter)
			{
				return(TileState.Stale);
			}
			if (built == checkedBuild || now - linkedAt < RescanAfter)
			{
				return(TileState.UpToDate);
			}
			return(TileState.Check);
		}

		/// <summary>
		/// Checks whether a viking stands within VikingReach of a tile, seen from above
		/// </summary>
		/// <param name="center">The tile's middle</param>
		/// <param name="half">Half the tile's width, in meters</param>
		/// <returns>True when one does</returns>
		private static bool NearViking(Vector3 center, float half)
		{
			foreach (Vector3 viking in vikings)
			{
				if (Mathf.Abs(viking.x - center.x) <= half + VikingReach && Mathf.Abs(viking.z - center.z) <= half + VikingReach)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Looks through the tile in progress, or the next one waiting, for as long as the budgets leave (see
		/// FrameAllowance), laying its links once it's done - leaving a tile that's gone
		/// </summary>
		/// <param name="pathfinding">The game's pathfinding</param>
		private static void Work(Pathfinding pathfinding)
		{
			if (Time.time >= secondEnds)
			{
				secondEnds = Time.time + 1f;
				spentThisSecond = 0.0;
			}
			double allowed = FrameAllowance(spentThisSecond);
			if (allowed <= 0.0)
			{
				return;
			}
			if (current == null)
			{
				if (due.Count == 0)
				{
					return;
				}
				Vector3Int key = due.Dequeue();
				TileState why = waiting[key];
				waiting.Remove(key);
				current = Begin(pathfinding, key, why);
				if (current == null)
				{
					return;
				}
			}
			if (!pathfinding.m_tiles.TryGetValue(current.Tile, out Pathfinding.NavMeshTile tile))
			{
				current = null;
				return;
			}
			// The game builds a tile again every few seconds while creatures find paths across it, mostly the same as
			// before, so the look carries on across a build rather than starting over - only waiting while it's built
			if (!Built(pathfinding, tile))
			{
				return;
			}
			int perSide = Mathf.RoundToInt(pathfinding.m_tileSize / Spacing);
			int spots = perSide * perSide;
			clock.Restart();
			while (current.Next < spots && clock.Elapsed.TotalMilliseconds < allowed)
			{
				LookDown(pathfinding, current, current.Next % perSide, current.Next / perSide);
				current.Next++;
			}
			if (current.Next >= spots)
			{
				Lay(pathfinding, current);
				current = null;
			}
			spentThisSecond += clock.Elapsed.TotalMilliseconds;
		}

		/// <summary>
		/// Works out how long the looks through tiles can take this frame - FrameBudget, or what's left of SecondBudget
		/// when that's less
		/// </summary>
		/// <param name="spentThisSecond">How long they've taken in the second so far, in milliseconds</param>
		/// <returns>How long they can take, in milliseconds - 0 or less when the second's budget is spent</returns>
		internal static double FrameAllowance(double spentThisSecond)
		{
			return(System.Math.Min(FrameBudget, SecondBudget - spentThisSecond));
		}

		/// <summary>
		/// Starts the look through a tile
		/// </summary>
		/// <param name="pathfinding">The game's pathfinding</param>
		/// <param name="key">The game's key for the tile</param>
		/// <param name="why">Why it's looked through</param>
		/// <returns>The look, or null when the tile is gone or being built, or the vikings' prefab is missing</returns>
		private static Look Begin(Pathfinding pathfinding, Vector3Int key, TileState why)
		{
			if (!pathfinding.m_tiles.TryGetValue(key, out Pathfinding.NavMeshTile tile) || !Built(pathfinding, tile))
			{
				return(null);
			}
			Pathfinding.AgentSettings settings = pathfinding.GetSettings((Pathfinding.AgentType)key.z);
			GameObject prefab = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(VikingCore.PCPrefabName) : null);
			if (settings == null || prefab == null || !prefab.TryGetComponent(out Character viking))
			{
				return(null);
			}
			// The look finds the jumps taken out that have come back by now, so the tile needs no other look for them
			if (tiles.TryGetValue(key, out TileLinks linked))
			{
				linked.Revived = false;
				linked.LaddersChanged = false;
			}
			bool known = NavmeshSources.TryGet(key, out NavmeshSources.Hashes sources);
			return(new Look { Tile = key, Center = tile.m_center, Built = tile.m_buildTime, Sources = sources, SourcesKnown = known, Why = why, Up = viking.m_jumpForce, Filter = new NavMeshQueryFilter { agentTypeID = settings.m_build.agentTypeID, areaMask = settings.m_areaMask | LadderLinks.AreaMask } });
		}

		/// <summary>
		/// Looks down at one spot of a tile for every floor there, and across the navmesh's edge near each floor for a
		/// jump (see TryLink), once for each stretch of edge
		/// </summary>
		/// <param name="pathfinding">The game's pathfinding</param>
		/// <param name="look">The look through the tile</param>
		/// <param name="column">How many spots along x from the tile's side</param>
		/// <param name="row">How many spots along z from the tile's side</param>
		private static void LookDown(Pathfinding pathfinding, Look look, int column, int row)
		{
			float half = pathfinding.m_tileSize / 2f;
			Vector3 top = new Vector3(look.Center.x - half + (column + 0.5f) * Spacing, LookFrom, look.Center.z - half + (row + 0.5f) * Spacing);
			int count = Physics.RaycastNonAlloc(top, Vector3.down, found, LookReach, pathfinding.m_layers.value, QueryTriggerInteraction.Ignore);
			for (int i = 0; i < count; i++)
			{
				if (!NavMesh.SamplePosition(found[i].point, out NavMeshHit onMesh, EdgeReach, look.Filter))
				{
					continue;
				}
				if (!NavMesh.FindClosestEdge(onMesh.position, out NavMeshHit edge, look.Filter) || edge.distance > EdgeReach)
				{
					continue;
				}
				Vector3 outward = edge.position - onMesh.position;
				outward.y = 0f;
				if (outward.sqrMagnitude < 0.0025f || !InTile(look.Center, half, edge.position, 0f) || !look.Edges.Add(EdgeKey(edge.position)))
				{
					continue;
				}
				TryLink(look, edge.position, outward.normalized, half);
			}
		}

		/// <summary>
		/// Looks out across the navmesh's edge for a jump (see JumpArc.FindLanding), noting it as a link when it lands
		/// where the vikings go (see Lands) on a floor that a short walk doesn't reach already (see Joined), and isn't
		/// the same jump as one noted already, nor a level one where a door's leaf swings (see VikingDoors.InLeafSwing)
		/// </summary>
		/// <param name="look">The look through the tile</param>
		/// <param name="start">The edge, where the jump is taken from</param>
		/// <param name="outward">The way out across the edge, level and of length 1</param>
		/// <param name="half">Half the tile's width, in meters</param>
		private static void TryLink(Look look, Vector3 start, Vector3 outward, float half)
		{
			if (!JumpArc.FindLanding(start, start, true, outward, look.Filter, look.Up, Mathf.Max(1f, -Physics.gravity.y), out Vector3 end))
			{
				return;
			}
			// The game's own links join the tiles along their sides, where the navmesh of each tile ends
			if (Mathf.Abs(end.y - start.y) < JumpArc.LeastRise && !InTile(look.Center, half, start, BorderReach))
			{
				return;
			}
			if (Same(look.Found, start, end) || Dead(start, end) || !Lands(start, end))
			{
				return;
			}
			if (Joined(start, end, look.Filter))
			{
				TestLog.Count("Jump links left out", "a short walk there already");
				return;
			}
			// The navmesh has each door's leaf where it stood as the tile was built, shut or part way through a swing, which
			// leaves a gap in the floor there long after the leaf has moved
			if (Mathf.Abs(end.y - start.y) < JumpArc.LeastRise && VikingDoors.InLeafSwing(start, end, LeafClear, JumpArc.BodyHeight))
			{
				TestLog.Count("Jump links left out", "a door's leaf swings there");
				return;
			}
			look.Found.Add(new Link { Start = start, End = end, Tile = look.Tile });
		}

		/// <summary>
		/// Checks whether a jump between two spots takes the vikings anywhere they go - both on ground they can stand
		/// on, neither on a roof or in water, not across a gap in a harbor's decks, where the barrier would stop them (see
		/// HarborEdge), the landing clear of a fire's flames, and both in or both out of a pen or field
		/// </summary>
		/// <param name="start">Where the jump is taken from</param>
		/// <param name="end">Where it lands</param>
		/// <returns>True when it does</returns>
		private static bool Lands(Vector3 start, Vector3 end)
		{
			float water = ((ZoneSystem.instance != null) ? ZoneSystem.instance.m_waterLevel : float.NegativeInfinity);
			if (start.y < water || end.y < water)
			{
				return(false);
			}
			if (HarborEdge.OverWater((start + end) / 2f))
			{
				TestLog.Count("Jump links left out", "over a harbor's water");
				return(false);
			}
			if (!JumpArc.StandableUnder(start) || !JumpArc.StandableUnder(end) || NavmeshRoofs.OnRoof(start) || NavmeshRoofs.OnRoof(end))
			{
				TestLog.Count("Jump links left out", "onto, off or from a roof or furniture");
				return(false);
			}
			if (FireSafety.FlamesNear(end + Vector3.up * 0.5f, JumpArc.BodyRadius + FlameClear, out Vector3 _, out float _))
			{
				TestLog.Count("Jump links left out", "by a fire's flames");
				return(false);
			}
			if (Village.InFarmPlot(start) != Village.InFarmPlot(end) || Village.FencedIn(start) != Village.FencedIn(end))
			{
				TestLog.Count("Jump links left out", "into or out of a pen or field");
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Checks whether the two ends of a jump are joined already by a walk no longer than JoinedWalk - a search that
		/// runs past JoinedPolygons counts as no such walk
		/// </summary>
		/// <param name="start">Where the jump is taken from, on the navmesh</param>
		/// <param name="end">Where it lands, on the navmesh</param>
		/// <param name="filter">The navmesh the walk is on and the areas it crosses</param>
		/// <returns>True when they are</returns>
		internal static bool Joined(Vector3 start, Vector3 end, NavMeshQueryFilter filter)
		{
			if (PathSearch.WayWithin(start, end, filter.agentTypeID, filter.areaMask, JoinedPolygons) != PathSearch.Way.Whole)
			{
				return(false);
			}
			if (path == null)
			{
				path = new NavMeshPath();
			}
			return(NavMesh.CalculatePath(start, end, filter, path) && path.status == NavMeshPathStatus.PathComplete && NavmeshPoints.PathLength(path.corners) <= JoinedWalk);
		}

		/// <summary>
		/// Checks whether a jump is the same as one already noted - both its ends within SameLink of that one's, and going
		/// the same way, up or down included. The ends of a jump shorter than SameLink lie that near those of the jump
		/// back over it, and of the jump down the far side of a low wall it goes up onto, which are jumps apart from it
		/// </summary>
		/// <param name="links">The jumps noted</param>
		/// <param name="start">Where this one is taken from</param>
		/// <param name="end">Where it lands</param>
		/// <returns>True when it is</returns>
		internal static bool Same(List<Link> links, Vector3 start, Vector3 end)
		{
			foreach (Link link in links)
			{
				if (Vector3.Distance(link.Start, start) <= SameLink && Vector3.Distance(link.End, end) <= SameLink && Vector3.Dot(link.End - link.Start, end - start) > 0f)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Lays the links found in a look through a tile in place of those it had, noting the hash of the sources the tile
		/// was built from as the look began, and writes to the log how many and why the tile was looked through
		/// </summary>
		/// <param name="pathfinding">The game's pathfinding</param>
		/// <param name="look">The finished look</param>
		private static void Lay(Pathfinding pathfinding, Look look)
		{
			if (!tiles.TryGetValue(look.Tile, out TileLinks linked))
			{
				linked = new TileLinks();
				tiles[look.Tile] = linked;
			}
			RemoveLinks(linked);
			dropped.Remove(look.Tile);
			linked.Built = look.Built;
			linked.LinkedAt = Time.time;
			linked.Sources = look.Sources;
			linked.SourcesKnown = look.SourcesKnown;
			linked.LaddersChanged = look.LaddersChanged;
			foreach (Link link in look.Found)
			{
				if (AddInstance(link, look.Filter.agentTypeID))
				{
					linked.Links.Add(link);
				}
			}
			Reindex();
			TestLog.Count("Jump links laid", ((linked.Links.Count > 0) ? "in a tile with some" : "in a tile with none"));
			TestLog.Count("Jump link tiles looked through", WhyText(look.Why));
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Jump links: laid " + linked.Links.Count + " in the " + ((Pathfinding.AgentType)look.Tile.z) + " tile at " + Coords.Of(look.Center, "F0") + ", from " + look.Edges.Count + " stretches of the navmesh's edge, " + Count + " in all - looked through as " + WhyText(look.Why));
			}
		}

		/// <summary>
		/// Puts why a tile was looked through into words for the log
		/// </summary>
		/// <param name="why">Why it was looked through</param>
		/// <returns>The words</returns>
		private static string WhyText(TileState why)
		{
			switch (why)
			{
				case TileState.Changed:
					return("it was built from other sources");
				case TileState.Revived:
					return("a jump taken out of it came back");
				case TileState.Stale:
					return(RelookAfter.ToString("F0") + "s passed since its last look");
				case TileState.LaddersChanged:
					return("a ladder's link near it changed");
				default:
					return("it was new to the links");
			}
		}

		/// <summary>
		/// Lists the links laid now for an agent, those landing nearest a point first
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="agentTypeID">The agent whose navmesh they join</param>
		/// <returns>The links</returns>
		public static List<Link> LandingNearest(Vector3 point, int agentTypeID)
		{
			List<Link> links = new List<Link>();
			foreach (KeyValuePair<Vector3Int, TileLinks> each in tiles)
			{
				if (each.Value.Links.Count == 0)
				{
					continue;
				}
				Pathfinding.AgentSettings settings = ((linkedIn != null) ? linkedIn.GetSettings((Pathfinding.AgentType)each.Key.z) : null);
				if (settings != null && settings.m_build.agentTypeID == agentTypeID)
				{
					links.AddRange(each.Value.Links);
				}
			}
			links.Sort((Link a, Link b) => (a.End - point).sqrMagnitude.CompareTo((b.End - point).sqrMagnitude));
			return(links);
		}

		/// <summary>
		/// Finds the link a viking's path goes through from where it stands - its start within StartReach of the
		/// viking's feet, and its end the path's next corner, or the one after when the next is its start (see Leads)
		/// </summary>
		/// <param name="feet">Where the viking stands</param>
		/// <param name="corners">The corners of its path ahead of it</param>
		/// <param name="link">Set to the link</param>
		/// <returns>True when there's one</returns>
		public static bool Next(Vector3 feet, List<Vector3> corners, out Link link)
		{
			link = null;
			Vector2Int cell = CellOf(feet);
			for (int x = -1; x <= 1; x++)
			{
				for (int z = -1; z <= 1; z++)
				{
					if (!byCell.TryGetValue(new Vector2Int(cell.x + x, cell.y + z), out List<Link> links))
					{
						continue;
					}
					foreach (Link each in links)
					{
						if (Leads(each.Start, each.End, feet, corners))
						{
							link = each;
							return(true);
						}
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a viking's path goes through a jump from where it stands - the jump's start within StartReach
		/// of its feet across the ground and StartRise up or down, and its end within EndReach of the path's next
		/// corner, or of the one after when the next is within EndReach of the start. A level jump whose end it stands
		/// nearer than its start is behind it already - one up or down can start from right under the ledge's edge
		/// </summary>
		/// <param name="start">Where the jump is taken from</param>
		/// <param name="end">Where it lands</param>
		/// <param name="feet">Where the viking stands</param>
		/// <param name="corners">The corners of its path ahead of it</param>
		/// <returns>True when it does</returns>
		internal static bool Leads(Vector3 start, Vector3 end, Vector3 feet, IList<Vector3> corners)
		{
			if (corners.Count == 0 || Utils.DistanceXZ(start, feet) > StartReach || Mathf.Abs(start.y - feet.y) > StartRise)
			{
				return(false);
			}
			if (Mathf.Abs(end.y - start.y) < JumpArc.LeastRise && Utils.DistanceXZ(end, feet) < Utils.DistanceXZ(start, feet))
			{
				return(false);
			}
			if (Vector3.Distance(corners[0], end) <= EndReach)
			{
				return(true);
			}
			return(corners.Count > 1 && Vector3.Distance(corners[0], start) <= EndReach && Vector3.Distance(corners[1], end) <= EndReach);
		}

		/// <summary>
		/// Takes the corner a jump started at off a viking's path once the viking has landed, when the path still begins
		/// with it and then the jump's end. A jump starts up to StartReach short of that corner, and left on the path it
		/// would lead the viking back over the jump. The end stays, so the viking walks on from there along the navmesh
		/// </summary>
		/// <param name="start">Where the jump was taken from</param>
		/// <param name="end">Where it landed</param>
		/// <param name="corners">The corners of the viking's path, changed here</param>
		/// <returns>True when the corner was taken off</returns>
		internal static bool DropStart(Vector3 start, Vector3 end, List<Vector3> corners)
		{
			if (corners.Count < 2 || Vector3.Distance(corners[0], start) > EndReach || Vector3.Distance(corners[1], end) > EndReach)
			{
				return(false);
			}
			corners.RemoveAt(0);
			return(true);
		}

		/// <summary>
		/// Checks whether a jump goes back over the last one a viking landed, for the test log's count - each starting
		/// within BackReach of the other's end, no more than BackWithin seconds after the landing
		/// </summary>
		/// <param name="last">The link the viking last landed a jump over, or null</param>
		/// <param name="next">The link it jumps now</param>
		/// <param name="sinceLanded">How long ago it landed, in seconds</param>
		/// <returns>True when it does</returns>
		internal static bool GoesBack(Link last, Link next, float sinceLanded)
		{
			return(last != null && sinceLanded <= BackWithin && Vector3.Distance(last.End, next.Start) <= BackReach && Vector3.Distance(last.Start, next.End) <= BackReach);
		}

		/// <summary>
		/// Checks whether a viking's jump over a link took it there - within LandedReach of its end across the ground and
		/// LandedRise up or down
		/// </summary>
		/// <param name="link">The link</param>
		/// <param name="feet">Where the viking's feet are once it's down</param>
		/// <returns>True when it did</returns>
		internal static bool Landed(Link link, Vector3 feet)
		{
			return(LandedAt(link.End, feet));
		}

		/// <summary>
		/// Checks whether a viking's jump took it to the spot it aimed at - within LandedReach of it across the ground and
		/// LandedRise up or down
		/// </summary>
		/// <param name="end">The spot it aimed at</param>
		/// <param name="feet">Where the viking's feet are once it's down</param>
		/// <returns>True when it did</returns>
		internal static bool LandedAt(Vector3 end, Vector3 feet)
		{
			return(Utils.DistanceXZ(end, feet) <= LandedReach && Mathf.Abs(end.y - feet.y) <= LandedRise);
		}

		/// <summary>
		/// Notes how a viking's jump over a link went - a jump made clears the misses, and FailsMax missed in a row take
		/// the link out, with any other link for the same jump, until DeadFor has passed
		/// </summary>
		/// <param name="link">The link</param>
		/// <param name="made">Whether the viking got there</param>
		/// <returns>True when the link was taken out</returns>
		public static bool Jumped(Link link, bool made)
		{
			if (made)
			{
				link.Fails = 0;
				return(false);
			}
			link.Fails++;
			if (link.Fails < FailsMax)
			{
				return(false);
			}
			dead[DeadKey(link.Start, link.End)] = (Time.time + DeadFor, link.Tile);
			foreach (TileLinks each in tiles.Values)
			{
				for (int i = each.Links.Count - 1; i >= 0; i--)
				{
					Link other = each.Links[i];
					if (Vector3.Distance(other.Start, link.Start) <= EndReach && Vector3.Distance(other.End, link.End) <= EndReach)
					{
						RemoveInstance(other);
						each.Links.RemoveAt(i);
					}
				}
			}
			Reindex();
			TestLog.Count("Jump links taken out", "missed " + FailsMax + " times running");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Jump links: took out the jump from " + Coords.Of(link.Start, "F1") + " to " + Coords.Of(link.End, "F1") + " for " + DeadFor.ToString("F0") + "s, missed " + FailsMax + " times running");
			}
			return(true);
		}

		/// <summary>
		/// Keeps the ends of a jump in a path the game is cleaning up, which leaves out the corners it can see past on
		/// the navmesh - and can see past a jump's start along a floor under the one it lands on. Of the corners from the
		/// one it starts at to the one it picked as the next to keep, the first jump's start is kept instead, or its end
		/// when the jump starts at the corner it starts at
		/// </summary>
		/// <param name="corners">The path's corners</param>
		/// <param name="start">The corner it starts at</param>
		/// <param name="next">The corner it picked as the next to keep</param>
		/// <returns>The next corner to keep</returns>
		public static int KeepLinks(List<Vector3> corners, int start, int next)
		{
			if (byCell.Count == 0)
			{
				return(next);
			}
			for (int i = start; i < next && i + 1 < corners.Count; i++)
			{
				if (IsLink(corners[i], corners[i + 1]))
				{
					return((i == start) ? i + 1 : i);
				}
			}
			return(next);
		}

		/// <summary>
		/// Checks whether two corners of a path, one after the other, are the two ends of a link
		/// </summary>
		/// <param name="from">The first corner</param>
		/// <param name="to">The next</param>
		/// <returns>True when they are</returns>
		private static bool IsLink(Vector3 from, Vector3 to)
		{
			if (!byCell.TryGetValue(CellOf(from), out List<Link> links))
			{
				return(false);
			}
			foreach (Link link in links)
			{
				if (Vector3.Distance(link.Start, from) <= EndReach && Vector3.Distance(link.End, to) <= EndReach)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Files every link by the square its start is in again
		/// </summary>
		private static void Reindex()
		{
			byCell.Clear();
			foreach (TileLinks each in tiles.Values)
			{
				foreach (Link link in each.Links)
				{
					Vector2Int cell = CellOf(link.Start);
					if (!byCell.TryGetValue(cell, out List<Link> links))
					{
						links = new List<Link>();
						byCell[cell] = links;
					}
					links.Add(link);
				}
			}
		}

		/// <summary>
		/// Finds the square a point is in, CellSize across
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The square</returns>
		internal static Vector2Int CellOf(Vector3 point)
		{
			return(new Vector2Int(Mathf.FloorToInt(point.x / CellSize), Mathf.FloorToInt(point.z / CellSize)));
		}

		/// <summary>
		/// Makes the key a stretch of the navmesh's edge is looked across once by - the half meter it's in, across the
		/// ground and up
		/// </summary>
		/// <param name="point">A point on the edge</param>
		/// <returns>The key</returns>
		internal static Vector3Int EdgeKey(Vector3 point)
		{
			return(new Vector3Int(Mathf.FloorToInt(point.x * 2f), Mathf.FloorToInt(point.y * 2f), Mathf.FloorToInt(point.z * 2f)));
		}

		/// <summary>
		/// Makes the key a jump taken out is remembered by - the half meters its two ends are in
		/// </summary>
		/// <param name="start">Where the jump is taken from</param>
		/// <param name="end">Where it lands</param>
		/// <returns>The key</returns>
		private static (Vector3Int, Vector3Int) DeadKey(Vector3 start, Vector3 end)
		{
			return((EdgeKey(start), EdgeKey(end)));
		}

		/// <summary>
		/// Checks whether a jump was taken out for being missed and hasn't come back yet
		/// </summary>
		/// <param name="start">Where the jump is taken from</param>
		/// <param name="end">Where it lands</param>
		/// <returns>True when it was</returns>
		private static bool Dead(Vector3 start, Vector3 end)
		{
			return(dead.TryGetValue(DeadKey(start, end), out (float Until, Vector3Int Tile) taken) && Time.time < taken.Until);
		}

		/// <summary>
		/// Checks whether a point lies inside a tile, seen from above, at least a margin in from its sides
		/// </summary>
		/// <param name="center">The tile's middle</param>
		/// <param name="half">Half the tile's width, in meters</param>
		/// <param name="point">The point</param>
		/// <param name="margin">How far in from the sides it has to be, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool InTile(Vector3 center, float half, Vector3 point, float margin)
		{
			return(Mathf.Abs(point.x - center.x) <= half - margin && Mathf.Abs(point.z - center.z) <= half - margin);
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
		/// Takes a tile's links out of the navmesh
		/// </summary>
		/// <param name="linked">The tile's links</param>
		private static void RemoveLinks(TileLinks linked)
		{
			foreach (Link link in linked.Links)
			{
				RemoveInstance(link);
			}
			linked.Links = new List<Link>();
		}

		/// <summary>
		/// Takes a link out of the navmesh
		/// </summary>
		/// <param name="link">The link</param>
		private static void RemoveInstance(Link link)
		{
			if (NavMesh.IsLinkValid(link.Instance))
			{
				NavMesh.RemoveLink(link.Instance);
			}
		}
	}
}
