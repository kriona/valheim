using System;
using Kriona.Vikings;
using UnityEngine;

namespace KrionaDevTools
{
	/// <summary>
	/// What Viking Villages adds to the navmesh for its Vikings - the links up ladders, those over jumps and how it joins
	/// the navmesh tiles - asked of it through its Link class. With the mod missing or turned off, there's none
	/// </summary>
	/// <remarks>
	/// Each method names a Link method that Viking Villages keeps for as long as it's released (see ModLink), and answers
	/// its fallback when the installed version doesn't have it
	/// </remarks>
	internal static class VikingNavmesh
	{
		private static readonly ModLink link = new ModLink("kriona.VikingVillages", "VikingVillages.Link");

		/// <summary>
		/// Gets the ends of the links the Vikings climb ladders by
		/// </summary>
		/// <returns>Each link's foot followed by its head, empty when there are none</returns>
		public static Vector3[] LadderEnds()
		{
			Func<Vector3[]> ends = link.Get<Func<Vector3[]>>("LadderEnds");
			return((ends != null) ? ends() : Array.Empty<Vector3>());
		}

		/// <summary>
		/// Gets the navmesh areas the Vikings' paths can cross that no other creature's do
		/// </summary>
		/// <returns>The areas, as a mask, or 0 for none</returns>
		public static int PathAreas()
		{
			Func<int> areas = link.Get<Func<int>>("PathAreas");
			return((areas != null) ? areas() : 0);
		}

		/// <summary>
		/// Describes the ladders within a radius of a spot and whether the Vikings can climb them
		/// </summary>
		/// <param name="at">The spot</param>
		/// <param name="radius">How far out from it to look, in meters</param>
		/// <returns>The description, or empty when Viking Villages isn't there to ask</returns>
		public static string DescribeLadders(Vector3 at, float radius)
		{
			Func<Vector3, float, string> describe = link.Get<Func<Vector3, float, string>>("DescribeLadders");
			return((describe != null) ? describe(at, radius) : "");
		}

		/// <summary>
		/// Describes the floors joined along the navmesh tile edge nearest a spot
		/// </summary>
		/// <param name="at">The spot</param>
		/// <returns>The description, or empty when Viking Villages isn't there to ask</returns>
		public static string DescribeTileEdge(Vector3 at)
		{
			Func<Vector3, string> describe = link.Get<Func<Vector3, string>>("DescribeTileEdge");
			return((describe != null) ? describe(at) : "");
		}
	}
}
