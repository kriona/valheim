using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Works out points on the floor beside a bed, to test the way to it from - a bed's top stands above the floor by
	/// more than a step, so the navmesh on it, where its spawn point lies, is an island of its own that no path reaches
	/// </summary>
	internal static class BedSides
	{
		/// <summary>
		/// How far out from the edge of a bed's bounds, seen from above, a point beside it stands, in meters - past the
		/// agent's radius (0.4m), where the navmesh around the bed ends
		/// </summary>
		internal const float Out = 0.6f;

		/// <summary>
		/// How far above the floor a bed stands on a viking's feet can be and still be on that floor, in meters - less
		/// than a bed's top, which stands 0.38m above it
		/// </summary>
		internal const float FloorRise = 0.2f;

		/// <summary>
		/// How far from a point beside a bed the navmesh is looked for, and how far above or below the point it can be
		/// and still count as the point's floor, in meters (see NearNavmesh)
		/// </summary>
		internal const float NavmeshSnap = 0.3f;
		internal const float NavmeshRise = 0.3f;

		/// <summary>
		/// Checks whether the navmesh found near a point beside a bed is the floor the point stands on, within
		/// NavmeshRise of it, rather than a roof or a bed's top above or the floor below
		/// </summary>
		/// <param name="found">Whether any navmesh was found within NavmeshSnap of the point</param>
		/// <param name="rise">How far the navmesh found is above the point, in meters - below it when less than 0</param>
		/// <returns>True when it is</returns>
		internal static bool NearNavmesh(bool found, float rise)
		{
			return(found && Mathf.Abs(rise) <= NavmeshRise);
		}

		/// <summary>
		/// Picks where a viking getting out of bed stands among the points beside the bed with room for it, in their
		/// order (see Points) - the first near the navmesh (see NearNavmesh), so it never stands in a pocket between the
		/// bed and a wall with no way out, and otherwise the first of them
		/// </summary>
		/// <param name="nearNavmesh">For each point with room, whether it's near the navmesh</param>
		/// <returns>The point's index, or -1 when there's none</returns>
		internal static int Pick(IList<bool> nearNavmesh)
		{
			if (nearNavmesh.Count == 0)
			{
				return(-1);
			}
			int near = nearNavmesh.IndexOf(true);
			return((near >= 0) ? near : 0);
		}

		/// <summary>
		/// Checks whether a viking's feet stand on the floor a bed stands on, rather than up on the bed's top
		/// </summary>
		/// <param name="feet">How high its feet are</param>
		/// <param name="floor">How high the floor the bed stands on is</param>
		/// <returns>True when they're on the floor</returns>
		internal static bool OnFloor(float feet, float floor)
		{
			return(feet - floor <= FloorRise);
		}

		/// <summary>
		/// Checks whether a viking getting out of bed stands where it lay down from - beside the bed still, on the floor
		/// rather than up on the bed's top, and on the navmesh, so it isn't put back into a pocket between the bed and a
		/// wall that it lay down from
		/// </summary>
		/// <param name="toBed">How far the spot is from where it lies, seen from above, in meters</param>
		/// <param name="reach">The farthest that can be, in meters</param>
		/// <param name="feet">How high the spot is</param>
		/// <param name="floor">How high the floor the bed stands on is</param>
		/// <param name="nearNavmesh">Whether the spot is near the navmesh (see NearNavmesh)</param>
		/// <returns>True when it does</returns>
		internal static bool GetsUpWhereItLayDown(float toBed, float reach, float feet, float floor, bool nearNavmesh)
		{
			return(toBed <= reach && OnFloor(feet, floor) && nearNavmesh);
		}

		/// <summary>
		/// Works out the points beside a bed, at its floor's height - the one on the side facing the viking first, then
		/// the middle of each side of its bounds
		/// </summary>
		/// <param name="center">The middle of the bed's bounds</param>
		/// <param name="extents">Half the size of the bed's bounds</param>
		/// <param name="floor">The height of the floor it stands on</param>
		/// <param name="feet">Where the viking stands</param>
		/// <returns>The points</returns>
		internal static List<Vector3> Points(Vector3 center, Vector3 extents, float floor, Vector3 feet)
		{
			List<Vector3> points = new List<Vector3>();
			Vector3 toward = new Vector3(feet.x - center.x, 0f, feet.z - center.z);
			if (toward.sqrMagnitude > 0.0001f)
			{
				toward.Normalize();
				Vector3 facing = center + toward * (EdgeDistance(extents, toward) + Out);
				points.Add(new Vector3(facing.x, floor, facing.z));
			}
			points.Add(new Vector3(center.x + extents.x + Out, floor, center.z));
			points.Add(new Vector3(center.x - extents.x - Out, floor, center.z));
			points.Add(new Vector3(center.x, floor, center.z + extents.z + Out));
			points.Add(new Vector3(center.x, floor, center.z - extents.z - Out));
			return(points);
		}

		/// <summary>
		/// Works out how far from the middle of a box its edge is, seen from above, going one way
		/// </summary>
		/// <param name="extents">Half the box's size</param>
		/// <param name="direction">The way, level and of length 1</param>
		/// <returns>The distance, in meters</returns>
		internal static float EdgeDistance(Vector3 extents, Vector3 direction)
		{
			float x = ((Mathf.Abs(direction.x) > 0.0001f) ? extents.x / Mathf.Abs(direction.x) : float.MaxValue);
			float z = ((Mathf.Abs(direction.z) > 0.0001f) ? extents.z / Mathf.Abs(direction.z) : float.MaxValue);
			return(Mathf.Min(x, z));
		}
	}
}
