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
