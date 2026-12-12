namespace VikingVillages
{
	/// <summary>
	/// Where the path from a viking taken for penned toward the open ground ends, for the test log and its totals (see
	/// VillageLife.PenPathNote) - so a viking shut in a pen can be told from one cut off where two navmesh tiles meet
	/// </summary>
	internal static class PenPaths
	{
		/// <summary>
		/// Names where the path from a viking taken for penned toward the open ground ends - none found at all, a whole
		/// path found this time, the viking standing in a pen, the path ending at a navmesh tile's edge (within
		/// CityWallTops.TileEdgeReach of it), or ending somewhere else
		/// </summary>
		/// <param name="found">True when a path was found, whole or not</param>
		/// <param name="whole">True when it was whole</param>
		/// <param name="inPen">True when the viking stands in one of its village's pens or fenced in</param>
		/// <param name="edgeDistance">How far the path's end lies from the nearest tile edge, in meters</param>
		/// <returns>Where it ends, like "at a tile edge"</returns>
		internal static string WhereItEnds(bool found, bool whole, bool inPen, float edgeDistance)
		{
			if (!found)
			{
				return("no path at all");
			}
			if (whole)
			{
				return("a whole path this time");
			}
			if (inPen)
			{
				return("the viking in a pen");
			}
			if (edgeDistance <= CityWallTops.TileEdgeReach)
			{
				return("at a tile edge");
			}
			return("elsewhere");
		}
	}
}
