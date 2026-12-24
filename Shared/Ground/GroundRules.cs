using UnityEngine;

namespace Kriona.Ground
{
	/// <summary>
	/// How the game keeps a zone's ground - which square meter each cell of its paint covers, and how far the ground at a
	/// spot can be raised or dug
	/// </summary>
	internal static class GroundRules
	{
		/// <summary>
		/// The farthest the game lets the ground at a spot be raised or dug from where the world made it, in meters (see
		/// TerrainComp.LevelTerrain)
		/// </summary>
		internal const float MostDelta = 8f;

		/// <summary>
		/// How near a spot has to come to the height asked for to count as reaching it, in meters
		/// </summary>
		internal const float Tolerance = 0.01f;

		/// <summary>
		/// Gets how far east or north of a zone's middle the square meter of its ground paint at a column or row has its
		/// middle - the meter that Heightmap.IsCleared reads that column or row for
		/// </summary>
		/// <param name="pixel">The paint's column or row</param>
		/// <param name="half">Half the paint's width, rounded down (see Heightmap.WorldToVertexMask)</param>
		/// <param name="scale">The zone's meters a column</param>
		/// <returns>The offset, in meters</returns>
		internal static float MaskCellOffset(int pixel, int half, float scale)
		{
			return((pixel - half + 0.5f) * scale);
		}

		/// <summary>
		/// Finds the columns or rows of a zone's ground paint whose meters have their middles (see MaskCellOffset) from
		/// one coordinate up to but not including another, the edges Rect.Contains goes by
		/// </summary>
		/// <param name="from">The lowest east or north coordinate taken in, in meters</param>
		/// <param name="to">The coordinate past the last one taken in, in meters</param>
		/// <param name="middle">The zone's middle along the same direction, in meters</param>
		/// <param name="half">Half the paint's width, rounded down (see Heightmap.WorldToVertexMask)</param>
		/// <param name="scale">The zone's meters a column</param>
		/// <param name="count">How many columns or rows the paint has</param>
		/// <param name="first">Set to the first column or row taken in</param>
		/// <param name="last">Set to the last column or row taken in, below first when there's none</param>
		/// <returns>True when any column or row is taken in</returns>
		internal static bool MaskCellSpan(float from, float to, float middle, int half, float scale, int count, out int first, out int last)
		{
			// The guess from dividing is nudged to the cells the same sums as MaskCellOffset put on either side of the
			// edges, so float rounding can't take in a different cell than checking each cell's middle would
			first = Mathf.Clamp(Mathf.CeilToInt((from - middle) / scale + half - 0.5f), 0, count);
			while (first > 0 && middle + MaskCellOffset(first - 1, half, scale) >= from)
			{
				first--;
			}
			while (first < count && middle + MaskCellOffset(first, half, scale) < from)
			{
				first++;
			}
			last = Mathf.Clamp(Mathf.CeilToInt((to - middle) / scale + half - 0.5f) - 1, -1, count - 1);
			while (last < count - 1 && middle + MaskCellOffset(last + 1, half, scale) < to)
			{
				last++;
			}
			while (last >= 0 && middle + MaskCellOffset(last, half, scale) >= to)
			{
				last--;
			}
			return(first <= last);
		}

		/// <summary>
		/// Gets how far east or north of a zone's middle the points of its ground at a column or row stand
		/// </summary>
		/// <param name="point">The points' column or row</param>
		/// <param name="half">Half the zone's columns of ground (see Heightmap.m_width)</param>
		/// <param name="scale">The zone's meters a column</param>
		/// <returns>The offset, in meters</returns>
		internal static float PointOffset(int point, int half, float scale)
		{
			return((point - half) * scale);
		}

		/// <summary>
		/// Finds the columns or rows of a zone's ground whose points stand (see PointOffset) from one coordinate up to
		/// and including another. The points along a zone's edge are the next zone's too, so both zones take them in
		/// </summary>
		/// <param name="from">The lowest east or north coordinate taken in, in meters</param>
		/// <param name="to">The highest one taken in, in meters</param>
		/// <param name="middle">The zone's middle along the same direction, in meters</param>
		/// <param name="half">Half the zone's columns of ground (see Heightmap.m_width)</param>
		/// <param name="scale">The zone's meters a column</param>
		/// <param name="count">How many columns or rows of points the zone has</param>
		/// <param name="first">Set to the first column or row taken in</param>
		/// <param name="last">Set to the last column or row taken in, below first when there's none</param>
		/// <returns>True when any column or row is taken in</returns>
		internal static bool PointSpan(float from, float to, float middle, int half, float scale, int count, out int first, out int last)
		{
			// Nudged past float rounding the way MaskCellSpan is
			first = Mathf.Clamp(Mathf.CeilToInt((from - middle) / scale + half), 0, count);
			while (first > 0 && middle + PointOffset(first - 1, half, scale) >= from)
			{
				first--;
			}
			while (first < count && middle + PointOffset(first, half, scale) < from)
			{
				first++;
			}
			last = Mathf.Clamp(Mathf.FloorToInt((to - middle) / scale + half), -1, count - 1);
			while (last < count - 1 && middle + PointOffset(last + 1, half, scale) <= to)
			{
				last++;
			}
			while (last >= 0 && middle + PointOffset(last, half, scale) > to)
			{
				last--;
			}
			return(first <= last);
		}

		/// <summary>
		/// Works out a spot's new level change for it to stand at a height, the way the game's level operation does -
		/// folding its smoothing into the change and keeping it within MostDelta of the ground the world made (see
		/// TerrainComp.LevelTerrain)
		/// </summary>
		/// <param name="level">The spot's level change now</param>
		/// <param name="smooth">Its smoothing change now</param>
		/// <param name="height">Its height now, both changes included</param>
		/// <param name="target">The height it's to stand at</param>
		/// <param name="reached">Set to whether it gets all the way there</param>
		/// <returns>The new level change, its smoothing change being 0</returns>
		internal static float LevelDelta(float level, float smooth, float height, float target, out bool reached)
		{
			float wanted = level + smooth + target - height;
			float delta = Mathf.Clamp(wanted, -MostDelta, MostDelta);
			reached = (Mathf.Abs(delta - wanted) <= Tolerance);
			return(delta);
		}
	}
}
