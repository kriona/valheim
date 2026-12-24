using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Finds the way into ground cut off on foot by following the jumps that land on it back to where they're taken from
	/// - a jump link only goes one way (see JumpLinks), so a path search back from the ground can't cross it
	/// </summary>
	internal static class JumpWays
	{
		/// <summary>
		/// How many polygons beginning a search counts as on top of those it looks through, so the searches of a tiny
		/// patch of ground for every jump in a city end too
		/// </summary>
		internal const int SearchCost = 8;

		/// <summary>
		/// Searches for a walk between two points, with no jumps
		/// </summary>
		/// <param name="from">Where the walk starts</param>
		/// <param name="to">Where it goes</param>
		/// <param name="looked">Set to how many polygons it looked through</param>
		/// <returns>What it found</returns>
		internal delegate PathSearch.Way Walk(Vector3 from, Vector3 to, out int looked);

		/// <summary>
		/// Checks whether jumps lead from one point to another that no walk gets to - finding the jumps that land on the
		/// second point's ground, then whether a walk leads from the first point to where one is taken from, and going on
		/// the same way from the ground each is taken from when none does. The search for each jump's landing starts from
		/// the ground cut off, so it runs out as soon as that ground does
		/// </summary>
		/// <param name="from">Where the way starts</param>
		/// <param name="to">Where it goes, on ground a search on foot ran out on</param>
		/// <param name="jumps">The jumps, those landing nearest the second point first</param>
		/// <param name="walk">Searches for a walk, which goes both ways</param>
		/// <param name="most">How many polygons the searches can look through before no more jumps are tried</param>
		/// <param name="ranOut">Set to whether they stopped at that many, with jumps left to try</param>
		/// <returns>Whole when jumps lead there, None when none were found to, or Unsettled when a jump lands there from
		/// ground too large to tell whether the first point is on it</returns>
		internal static PathSearch.Way Into(Vector3 from, Vector3 to, List<JumpLinks.Link> jumps, Walk walk, int most, out bool ranOut)
		{
			ranOut = false;
			int spent = 0;
			PathSearch.Way Search(Vector3 start, Vector3 end)
			{
				PathSearch.Way found = walk(start, end, out int looked);
				spent += looked + SearchCost;
				return(found);
			}
			List<Vector3> grounds = new List<Vector3> { to };
			bool[] followed = new bool[jumps.Count];
			for (int ground = 0; ground < grounds.Count; ground++)
			{
				for (int i = 0; i < jumps.Count; i++)
				{
					if (followed[i])
					{
						continue;
					}
					if (spent >= most)
					{
						ranOut = true;
						return(PathSearch.Way.None);
					}
					if (Search(grounds[ground], jumps[i].End) != PathSearch.Way.Whole)
					{
						continue;
					}
					followed[i] = true;
					Vector3 start = jumps[i].Start;
					if (grounds.Exists((Vector3 each) => Search(each, start) == PathSearch.Way.Whole))
					{
						continue;
					}
					PathSearch.Way way = Search(start, from);
					if (way != PathSearch.Way.None)
					{
						return(way);
					}
					grounds.Add(start);
				}
			}
			return(PathSearch.Way.None);
		}
	}
}
