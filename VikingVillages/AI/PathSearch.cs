using System.Runtime.CompilerServices;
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
	/// shut, takes a few hundred milliseconds in one frame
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
			NavMeshQuery query = new NavMeshQuery(world, Allocator.Persistent, polygons * PoolPerPolygon);
			try
			{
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
			finally
			{
				query.Dispose();
			}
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
