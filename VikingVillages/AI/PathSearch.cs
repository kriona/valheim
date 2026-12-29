using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Kriona.Ground;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Experimental.AI;

// Unity marks its NavMeshQuery deprecated with no replacement, and it's the only path search that stops after a number
// of polygons
#pragma warning disable CS0618

namespace VikingVillages
{
	/// <summary>
	/// Tells whether the navmesh's path search between two points ends within a number of polygons - finding the second
	/// point or running out of navmesh to look through - before NavMesh.CalculatePath is asked for the path itself.
	/// CalculatePath looks through every polygon it can reach from the first point before giving up on a second it
	/// can't reach, which across a city's whole navmesh, as from the ground outside to a spot in a house with its doors
	/// shut, takes a few hundred milliseconds in one frame. It tells a point cut off from where a search starts from
	/// one that's only far, searching back from it (see WayBack and CutOff), and also tells whether a spot has a way to
	/// a village's open ground without searching the whole navmesh (see WayOrOpen)
	/// </summary>
	internal static class PathSearch
	{
		/// <summary>
		/// How far around the points the navmesh's polygons are looked for, in meters - small, as the points are on the
		/// navmesh already (see NavMesh.SamplePosition)
		/// </summary>
		private static readonly Vector3 MapExtents = new Vector3(0.5f, 0.5f, 0.5f);

		/// <summary>
		/// How many polygons the search's pool holds for each it looks through - each looked through adds its
		/// neighbors
		/// </summary>
		private const int PoolPerPolygon = 4;

		/// <summary>
		/// Whether the search failed with an exception, as on a version of the game whose Unity has no NavMeshQuery,
		/// so it isn't tried again and every search is left to CalculatePath
		/// </summary>
		private static bool broken;

		/// <summary>
		/// Checks whether the search for a path between two points on the navmesh ends within a number of polygons - it
		/// finds the second point, or runs out of navmesh it can reach from the first. A point with no polygon under it,
		/// or a search that can't be started, counts as ending, so CalculatePath decides
		/// </summary>
		/// <param name="from">Where the path starts, on the navmesh</param>
		/// <param name="to">Where it goes, on the navmesh</param>
		/// <param name="agentTypeID">The agent type whose navmesh it's on</param>
		/// <param name="areaMask">The areas it can cross</param>
		/// <param name="polygons">How many polygons the search can look through</param>
		/// <returns>False when the search was still going after that many polygons</returns>
		public static bool EndsWithin(Vector3 from, Vector3 to, int agentTypeID, int areaMask, int polygons)
		{
			if (broken)
			{
				return(true);
			}
			try
			{
				return(Search(from, to, agentTypeID, areaMask, polygons));
			}
			catch (System.Exception exception)
			{
				broken = true;
				Plugin.Log.LogWarning("Couldn't search the navmesh for paths within a number of polygons, so doors' paths and the ways out for trapped vikings are searched in full: " + exception.Message);
				return(true);
			}
		}

		/// <summary>
		/// Whether a search given up found the point it went to cut off from where it started (see
		/// EndsWithin(from, to, agentTypeID, areaMask, polygons, out cutOff))
		/// </summary>
		internal enum CutOff
		{
			No,
			Found,
			Known
		}

		/// <summary>
		/// How many polygons the search back from a point looks through to find it cut off (see EndsWithin) - more than
		/// a pen or a small patch of navmesh holds, while a search toward the rest of a city is cut short
		/// </summary>
		internal const int CutOffPolygons = 512;

		/// <summary>
		/// The points found cut off (see EndsWithin) from walks alone and from walks and jumps, remembered for 30 seconds,
		/// and how near a point has to be to one of them to be searched toward from its end first, in meters
		/// </summary>
		private static readonly CutOffTargets cutOffWalking = new CutOffTargets(0.5f, 30f);
		private static readonly CutOffTargets cutOffJumping = new CutOffTargets(0.5f, 30f);

		/// <summary>
		/// Checks whether the search for a path between two points on the navmesh ends within a number of polygons, the
		/// way EndsWithin(from, to, agentTypeID, areaMask, polygons) does, telling a point cut off from the first - on a
		/// patch of navmesh of its own, like a spot behind a pen's shut gate - apart from one that's only far. The search
		/// toward a point cut off looks through every polygon it reaches until it gives up, so once a search is given up
		/// the second point is searched back from within CutOffPolygons, which runs out of navmesh at once when it's cut
		/// off (see WayBack). A point found cut off is remembered, and the next search toward it starts from that end,
		/// skipping the long search while that one still runs out - on foot alone, so a jump laid to it since is found
		/// once it's forgotten
		/// </summary>
		/// <param name="from">Where the path starts, on the navmesh</param>
		/// <param name="to">Where it goes, on the navmesh</param>
		/// <param name="agentTypeID">The agent type whose navmesh it's on</param>
		/// <param name="areaMask">The areas it can cross</param>
		/// <param name="polygons">How many polygons the search can look through</param>
		/// <param name="cutOff">Set to whether the second point was found cut off, after the long search or from being
		/// remembered, or No</param>
		/// <returns>False when the search was still going after that many polygons, or the second point is cut off</returns>
		public static bool EndsWithin(Vector3 from, Vector3 to, int agentTypeID, int areaMask, int polygons, out CutOff cutOff)
		{
			cutOff = CutOff.No;
			float now = Time.time;
			CutOffTargets cutOffTargets = (((areaMask & JumpLinks.AreaMask) != 0) ? cutOffJumping : cutOffWalking);
			if (cutOffTargets.Near(to, now))
			{
				if (WayWithin(to, from, agentTypeID, areaMask & ~JumpLinks.AreaMask, CutOffPolygons) == Way.None)
				{
					cutOff = CutOff.Known;
					return(false);
				}
				cutOffTargets.Forget(to);
			}
			if (EndsWithin(from, to, agentTypeID, areaMask, polygons))
			{
				return(true);
			}
			if (WayBack(from, to, agentTypeID, areaMask, CutOffPolygons, out bool _) == Way.None)
			{
				cutOffTargets.Note(to, now);
				cutOff = CutOff.Found;
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a point is cut off from where a humanoid stands - the search back from the point, within
		/// CutOffPolygons, runs out of navmesh without reaching it, as for a spot behind a pen's shut gate, and no jump the
		/// humanoid can make leads there either (see WayBackOrOn). A point only far, or one behind a gate standing open,
		/// isn't, and nor is a point or a spot with no navmesh within SnapReach
		/// </summary>
		/// <param name="from">Where the humanoid stands</param>
		/// <param name="to">The point</param>
		/// <returns>True when it's cut off</returns>
		public static bool CutOffFrom(Vector3 from, Vector3 to)
		{
			Pathfinding pathfinding = Pathfinding.instance;
			Pathfinding.AgentSettings settings = ((pathfinding != null) ? pathfinding.GetSettings(Pathfinding.AgentType.Humanoid) : null);
			if (settings == null || !NavmeshPoints.FindValidPoint(out Vector3 start, from, SnapReach, Pathfinding.AgentType.Humanoid) || !NavmeshPoints.FindValidPoint(out Vector3 end, to, SnapReach, Pathfinding.AgentType.Humanoid))
			{
				return(false);
			}
			return(WayBackOrOn(start, end, settings.m_build.agentTypeID, settings.m_areaMask, CutOffPolygons) == Way.None);
		}

		/// <summary>
		/// Searches for a path between two points on the navmesh back from the one it goes to, within a number of
		/// polygons - on foot first, since every walk, ladder and link between tiles goes both ways while a jump link
		/// goes only one (see JumpLinks). When that runs out, and the path can cross the jump links, the jumps landing on
		/// the ground it ran out on are followed back to where they're taken from (see JumpWays), looking through no more
		/// than ShortSearchPolygons in all. With no jump links to cross, it's the one search
		/// </summary>
		/// <param name="from">Where the path starts, on the navmesh</param>
		/// <param name="to">Where it goes, on the navmesh</param>
		/// <param name="agentTypeID">The agent type whose navmesh it's on</param>
		/// <param name="areaMask">The areas it can cross</param>
		/// <param name="polygons">How many polygons each search can look through</param>
		/// <param name="ranOut">Set to whether it found no way with jumps still left to follow</param>
		/// <returns>What it found</returns>
		private static Way WayBack(Vector3 from, Vector3 to, int agentTypeID, int areaMask, int polygons, out bool ranOut)
		{
			ranOut = false;
			int walked = areaMask & ~JumpLinks.AreaMask;
			Way way = WayWithin(to, from, agentTypeID, walked, polygons);
			if (way != Way.None || walked == areaMask)
			{
				return(way);
			}
			List<JumpLinks.Link> jumps = JumpLinks.LandingNearest(to, agentTypeID);
			if (jumps.Count == 0)
			{
				return(way);
			}
			way = JumpWays.Into(from, to, jumps, (Vector3 start, Vector3 end, out int looked) => WayWithin(start, end, agentTypeID, walked, polygons, out looked), ShortSearchPolygons, out ranOut);
			TestLog.Count("Points cut off on foot, by the jumps to them", ((way == Way.Whole) ? "a jump leads there" : ((way == Way.Unsettled) ? "a jump lands there from ground too large to search" : (ranOut ? "none found before the search ran out" : "none leads there"))));
			return(way);
		}

		/// <summary>
		/// Searches for a path between two points the way WayBack does, and once it has run out with jumps still left to
		/// follow, searches on from the first point across the jumps, within the same number of polygons - a path that
		/// one doesn't reach the end of either counts as none, so a point cut off never takes a search through the whole
		/// navmesh
		/// </summary>
		/// <param name="from">Where the path starts, on the navmesh</param>
		/// <param name="to">Where it goes, on the navmesh</param>
		/// <param name="agentTypeID">The agent type whose navmesh it's on</param>
		/// <param name="areaMask">The areas it can cross</param>
		/// <param name="polygons">How many polygons each search can look through</param>
		/// <returns>What it found</returns>
		private static Way WayBackOrOn(Vector3 from, Vector3 to, int agentTypeID, int areaMask, int polygons)
		{
			Way way = WayBack(from, to, agentTypeID, areaMask, polygons, out bool ranOut);
			if (!ranOut)
			{
				return(way);
			}
			return(((WayWithin(from, to, agentTypeID, areaMask, polygons) == Way.Whole) ? Way.Whole : Way.None));
		}

		/// <summary>
		/// How many polygons the search for a way to a village's open ground looks through before the spot it starts
		/// from is taken to be out in the open (see WayOrOpen) - far more than a pen or a house's rooms hold, while a
		/// search across a city's whole navmesh is cut short
		/// </summary>
		public const int OpenGroundPolygons = 2048;

		/// <summary>
		/// Checks whether a spot has a way to a village's open ground for a humanoid - a whole path there (see
		/// Pathfinding.HavePath), or else more navmesh around it than OpenGroundPolygons, which a spot shut in a pen or a
		/// room never has, so the spot is out in the open even when the path itself isn't whole. The path is only asked
		/// for once the search has ended within that many polygons, since it looks through every polygon it can reach
		/// before giving up on a point it can't, which across a city takes a few hundred milliseconds. A spot or open
		/// ground with no navmesh within a meter is left to the game's path alone
		/// </summary>
		/// <param name="from">The spot</param>
		/// <param name="open">The open ground</param>
		/// <returns>True when it has</returns>
		public static bool WayOrOpen(Vector3 from, Vector3 open)
		{
			return(WayOrOpen(from, open, null));
		}

		/// <summary>
		/// Checks whether a spot has a way to a village's open ground the way WayOrOpen(from, open) does, giving the
		/// whole path's corners when it found one
		/// </summary>
		/// <param name="from">The spot</param>
		/// <param name="open">The open ground</param>
		/// <param name="path">Given the whole path's corners, or left empty when there's none, as for a spot taken to be
		/// out in the open from a long search - or null when they aren't wanted</param>
		/// <returns>True when it has</returns>
		public static bool WayOrOpen(Vector3 from, Vector3 open, List<Vector3> path)
		{
			if (path != null)
			{
				path.Clear();
			}
			Pathfinding pathfinding = Pathfinding.instance;
			if (pathfinding == null)
			{
				return(false);
			}
			Pathfinding.AgentSettings settings = pathfinding.GetSettings(Pathfinding.AgentType.Humanoid);
			if (settings != null && NavmeshPoints.FindValidPoint(out Vector3 start, from, SnapReach, Pathfinding.AgentType.Humanoid) && NavmeshPoints.FindValidPoint(out Vector3 end, open, SnapReach, Pathfinding.AgentType.Humanoid))
			{
				long timed = PerfLog.Start();
				bool ends = EndsWithin(start, end, settings.m_build.agentTypeID, settings.m_areaMask, OpenGroundPolygons);
				PerfLog.End(PerfLog.GameGroup, (ends ? "way to the open ground: search" : "way to the open ground: search, out in the open"), timed);
				if (!ends)
				{
					TestLog.Count("Ways to the open ground taken from a long search", "past " + OpenGroundPolygons + " polygons");
					return(true);
				}
			}
			// The game's HavePath, which asks for a whole path the same way, giving its corners as they are
			return(pathfinding.GetPath(from, open, path, Pathfinding.AgentType.Humanoid, true, false, true));
		}

		/// <summary>
		/// How far from a spot the navmesh is looked for before a search starts there (see WayOrOpen), in meters
		/// </summary>
		private const float SnapReach = 1f;

		/// <summary>
		/// Runs the search for EndsWithin with Unity's NavMeshQuery, in a method of its own so a Unity without it fails
		/// inside EndsWithin's try as this method is compiled
		/// </summary>
		/// <param name="from">Where the path starts, on the navmesh</param>
		/// <param name="to">Where it goes, on the navmesh</param>
		/// <param name="agentTypeID">The agent type whose navmesh it's on</param>
		/// <param name="areaMask">The areas it can cross</param>
		/// <param name="polygons">How many polygons the search can look through</param>
		/// <returns>False when the search was still going after that many polygons</returns>
		[MethodImpl(MethodImplOptions.NoInlining)]
		private static bool Search(Vector3 from, Vector3 to, int agentTypeID, int areaMask, int polygons)
		{
			NavMeshWorld world = NavMeshWorld.GetDefaultWorld();
			if (!world.IsValid())
			{
				return(true);
			}
			NavMeshQuery query = QueryFor(world, polygons);
			NavMeshLocation start = query.MapLocation(from, MapExtents, agentTypeID, areaMask);
			NavMeshLocation end = query.MapLocation(to, MapExtents, agentTypeID, areaMask);
			if (!query.IsValid(start) || !query.IsValid(end))
			{
				return(true);
			}
			PathQueryStatus status = query.BeginFindPath(start, end, areaMask);
			if ((status & PathQueryStatus.InProgress) != 0)
			{
				status = query.UpdateFindPath(polygons, out _);
			}
			return(Ended(status));
		}

		/// <summary>
		/// The searches kept for each number of polygons searched within, made once and used for every search of that
		/// size - making one allocates a pool for all its polygons, and the doors and trapped vikings search hundreds of
		/// times a second in a city
		/// </summary>
		private static readonly Dictionary<int, NavMeshQuery> queries = new Dictionary<int, NavMeshQuery>();

		/// <summary>
		/// Gives the search kept for a number of polygons, making it the first time - each search is begun, run and read
		/// within one call, so one search serves them all
		/// </summary>
		/// <param name="world">The navmesh's world</param>
		/// <param name="polygons">How many polygons the search can look through</param>
		/// <returns>The search</returns>
		private static NavMeshQuery QueryFor(NavMeshWorld world, int polygons)
		{
			if (!queries.TryGetValue(polygons, out NavMeshQuery query))
			{
				query = new NavMeshQuery(world, Allocator.Persistent, polygons * PoolPerPolygon);
				queries[polygons] = query;
			}
			return(query);
		}

		/// <summary>
		/// What a search short of a whole path search found (see WayWithin)
		/// </summary>
		internal enum Way
		{
			Whole,
			None,
			Unsettled
		}

		/// <summary>
		/// How many polygons the search from one end of a path looks through before it's left to the game's (see HavePath
		/// and HaveWayOut), and those following jumps back look through in all (see WayBack)
		/// </summary>
		public const int ShortSearchPolygons = 2048;

		/// <summary>
		/// Checks whether there's a whole path for a humanoid from one point to another (see the HavePath that takes the
		/// kind of agent)
		/// </summary>
		/// <param name="from">Where the path starts</param>
		/// <param name="to">Where it goes</param>
		/// <returns>True when there's a whole path</returns>
		public static bool HavePath(Vector3 from, Vector3 to)
		{
			return(HavePath(from, to, Pathfinding.AgentType.Humanoid));
		}

		/// <summary>
		/// Checks whether there's a whole path for a kind of agent from one point to another, the way
		/// Pathfinding.HavePath does, searching first from the point it goes to within ShortSearchPolygons - a point cut
		/// off from the rest, like loot on a ledge, has little navmesh around it, so a search from it runs out at once,
		/// where the game's search from the other end looks through all the navmesh it can reach first, across a city a
		/// few hundred milliseconds in one frame. A point cut off on foot still has a path when a jump leads to it (see
		/// WayBackOrOn), but not when one only leads away. When the short search doesn't settle it, or either point has no
		/// navmesh within a meter, the game's own search answers
		/// </summary>
		/// <param name="from">Where the path starts</param>
		/// <param name="to">Where it goes</param>
		/// <param name="agentType">The kind of agent whose navmesh the path runs over, like the one a viking's AI walks
		/// as</param>
		/// <returns>True when there's a whole path</returns>
		public static bool HavePath(Vector3 from, Vector3 to, Pathfinding.AgentType agentType)
		{
			return(HavePath(from, to, agentType, true));
		}

		/// <summary>
		/// Checks whether there's a whole path for a kind of agent from one point to another (see HavePath) with the ways up
		/// and down ladders let in or left out (see LadderLinks), whichever the agent's paths have now
		/// </summary>
		/// <param name="from">Where the path starts</param>
		/// <param name="to">Where it goes</param>
		/// <param name="agentType">The kind of agent whose navmesh the path runs over</param>
		/// <param name="ladders">True to let the path go over ladders, false to keep it off them</param>
		/// <returns>True when there's a whole path</returns>
		public static bool HavePathOverLadders(Vector3 from, Vector3 to, Pathfinding.AgentType agentType, bool ladders)
		{
			Pathfinding.AgentSettings settings = ((Pathfinding.instance != null) ? Pathfinding.instance.GetSettings(agentType) : null);
			if (settings == null)
			{
				return(false);
			}
			int mask = settings.m_areaMask;
			settings.m_areaMask = (ladders ? (mask | LadderLinks.AreaMask) : (mask & ~LadderLinks.AreaMask));
			try
			{
				return(HavePath(from, to, agentType));
			}
			finally
			{
				settings.m_areaMask = mask;
			}
		}

		/// <summary>
		/// Checks whether there's a whole path for a humanoid out of a spot likely to be cut off, like a closed-in
		/// balcony, to a point - the way HavePath does, but searching first from the spot itself, so one with little
		/// navmesh around it costs little. That search runs the way the path does, so it crosses the jumps out of the spot
		/// </summary>
		/// <param name="from">The spot</param>
		/// <param name="to">The point</param>
		/// <returns>True when there's a whole path</returns>
		public static bool HaveWayOut(Vector3 from, Vector3 to)
		{
			return(HavePath(from, to, Pathfinding.AgentType.Humanoid, false));
		}

		/// <summary>
		/// Checks whether there's a whole path for a kind of agent from one point to another, searching within
		/// ShortSearchPolygons from the end more likely to be cut off before asking the game (see HavePath and HaveWayOut)
		/// </summary>
		/// <param name="from">Where the path starts</param>
		/// <param name="to">Where it goes</param>
		/// <param name="agentType">The kind of agent whose navmesh the path runs over</param>
		/// <param name="back">Whether it's searched back from where it goes rather than from where it starts</param>
		/// <returns>True when there's a whole path</returns>
		private static bool HavePath(Vector3 from, Vector3 to, Pathfinding.AgentType agentType, bool back)
		{
			Pathfinding pathfinding = Pathfinding.instance;
			if (pathfinding == null)
			{
				return(false);
			}
			Pathfinding.AgentSettings settings = pathfinding.GetSettings(agentType);
			if (settings != null && NavmeshPoints.FindValidPoint(out Vector3 start, from, SnapReach, agentType) && NavmeshPoints.FindValidPoint(out Vector3 end, to, SnapReach, agentType))
			{
				long timed = PerfLog.Start();
				int agentTypeID = settings.m_build.agentTypeID;
				Way way = (back ? WayBackOrOn(start, end, agentTypeID, settings.m_areaMask, ShortSearchPolygons) : WayWithin(start, end, agentTypeID, settings.m_areaMask, ShortSearchPolygons));
				PerfLog.End(PerfLog.GameGroup, ((way == Way.Unsettled) ? "short path search, left to the game's" : "short path search"), timed);
				if (way != Way.Unsettled)
				{
					return(way == Way.Whole);
				}
			}
			return(pathfinding.HavePath(from, to, agentType));
		}

		/// <summary>
		/// Finds a whole path for a humanoid between two points near each other, like two spots in one house, looking
		/// through no more than CutOffPolygons - so it costs little even when there's none, or only one that goes a long
		/// way round, which counts as none
		/// </summary>
		/// <param name="from">Where the path starts - the point more likely to be cut off, since a search from it runs out
		/// at once</param>
		/// <param name="to">Where it goes</param>
		/// <param name="path">Given the path's corners, or left empty when there's none</param>
		/// <returns>True when it finds one</returns>
		public static bool ShortWay(Vector3 from, Vector3 to, List<Vector3> path)
		{
			path.Clear();
			Pathfinding pathfinding = Pathfinding.instance;
			Pathfinding.AgentSettings settings = ((pathfinding != null) ? pathfinding.GetSettings(Pathfinding.AgentType.Humanoid) : null);
			if (settings == null || !NavmeshPoints.FindValidPoint(out Vector3 start, from, SnapReach, Pathfinding.AgentType.Humanoid) || !NavmeshPoints.FindValidPoint(out Vector3 end, to, SnapReach, Pathfinding.AgentType.Humanoid))
			{
				return(false);
			}
			// Where the bounded search doesn't work at all, the game's answers alone
			if (WayWithin(start, end, settings.m_build.agentTypeID, settings.m_areaMask, CutOffPolygons) != Way.Whole && !broken)
			{
				return(false);
			}
			return(pathfinding.GetPath(start, end, path, Pathfinding.AgentType.Humanoid, true, false, true));
		}

		/// <summary>
		/// Searches for a path between two points on the navmesh within a number of polygons, saying whether it found a
		/// whole path, found there's none, or didn't settle it - still going, out of room in its pool, or unable to
		/// start, as on a version of the game whose Unity has no NavMeshQuery
		/// </summary>
		/// <param name="from">Where the path starts, on the navmesh</param>
		/// <param name="to">Where it goes, on the navmesh</param>
		/// <param name="agentTypeID">The agent type whose navmesh it's on</param>
		/// <param name="areaMask">The areas it can cross</param>
		/// <param name="polygons">How many polygons the search can look through</param>
		/// <returns>What it found</returns>
		public static Way WayWithin(Vector3 from, Vector3 to, int agentTypeID, int areaMask, int polygons)
		{
			return(WayWithin(from, to, agentTypeID, areaMask, polygons, out int _));
		}

		/// <summary>
		/// Searches for a path between two points on the navmesh within a number of polygons the way WayWithin(from, to,
		/// agentTypeID, areaMask, polygons) does, telling how many it looked through
		/// </summary>
		/// <param name="from">Where the path starts, on the navmesh</param>
		/// <param name="to">Where it goes, on the navmesh</param>
		/// <param name="agentTypeID">The agent type whose navmesh it's on</param>
		/// <param name="areaMask">The areas it can cross</param>
		/// <param name="polygons">How many polygons the search can look through</param>
		/// <param name="looked">Set to how many it looked through</param>
		/// <returns>What it found</returns>
		private static Way WayWithin(Vector3 from, Vector3 to, int agentTypeID, int areaMask, int polygons, out int looked)
		{
			looked = 0;
			if (broken)
			{
				return(Way.Unsettled);
			}
			try
			{
				return(SearchWay(from, to, agentTypeID, areaMask, polygons, out looked));
			}
			catch (System.Exception exception)
			{
				broken = true;
				Plugin.Log.LogWarning("Couldn't search the navmesh for paths within a number of polygons, so doors' paths and the ways out for trapped vikings are searched in full: " + exception.Message);
				return(Way.Unsettled);
			}
		}

		/// <summary>
		/// Runs the search for WayWithin with Unity's NavMeshQuery, in a method of its own so a Unity without it fails
		/// inside WayWithin's try as this method is compiled
		/// </summary>
		/// <param name="from">Where the path starts, on the navmesh</param>
		/// <param name="to">Where it goes, on the navmesh</param>
		/// <param name="agentTypeID">The agent type whose navmesh it's on</param>
		/// <param name="areaMask">The areas it can cross</param>
		/// <param name="polygons">How many polygons the search can look through</param>
		/// <param name="looked">Set to how many it looked through</param>
		/// <returns>What it found</returns>
		[MethodImpl(MethodImplOptions.NoInlining)]
		private static Way SearchWay(Vector3 from, Vector3 to, int agentTypeID, int areaMask, int polygons, out int looked)
		{
			looked = 0;
			NavMeshWorld world = NavMeshWorld.GetDefaultWorld();
			if (!world.IsValid())
			{
				return(Way.Unsettled);
			}
			NavMeshQuery query = QueryFor(world, polygons);
			NavMeshLocation start = query.MapLocation(from, MapExtents, agentTypeID, areaMask);
			NavMeshLocation end = query.MapLocation(to, MapExtents, agentTypeID, areaMask);
			if (!query.IsValid(start) || !query.IsValid(end))
			{
				return(Way.Unsettled);
			}
			PathQueryStatus searched = query.BeginFindPath(start, end, areaMask);
			if ((searched & PathQueryStatus.InProgress) != 0)
			{
				searched = query.UpdateFindPath(polygons, out looked);
			}
			if (!Ended(searched) || (searched & PathQueryStatus.Failure) != 0)
			{
				return(Way.Unsettled);
			}
			return(WayOf(query.EndFindPath(out _)));
		}

		/// <summary>
		/// Reads what a finished path search found from the status of finishing it - a whole path unless it fell short of
		/// the end it went to, and unsettled when finishing failed
		/// </summary>
		/// <param name="finished">The status of finishing the search</param>
		/// <returns>What it found</returns>
		internal static Way WayOf(PathQueryStatus finished)
		{
			if ((finished & PathQueryStatus.Success) == 0)
			{
				return(Way.Unsettled);
			}
			return((((finished & PathQueryStatus.PartialResult) != 0) ? Way.None : Way.Whole));
		}

		/// <summary>
		/// Checks whether a path search's status says it ended - found the end or ran out of navmesh to look through,
		/// rather than still going or stopped by running out of room in its pool
		/// </summary>
		/// <param name="status">The search's status</param>
		/// <returns>True when it ended</returns>
		internal static bool Ended(PathQueryStatus status)
		{
			return((status & PathQueryStatus.InProgress) == 0 && (status & PathQueryStatus.OutOfNodes) == 0);
		}
	}
}
