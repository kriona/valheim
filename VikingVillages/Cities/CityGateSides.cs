using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Rates each side of a city for a gate by the world's ground out past it, where the gate's farm would go (see
	/// RateFarms) - the open sides first, no farther from the city's height than CitySites.FarmRise, then the steep ones,
	/// the flattest two first, then those reaching into the water, whose farm is raised out of it (see CityPlan.Make),
	/// and last those out of the Plains, where a farm's crops don't grow (see CityLayout.PickGates). Every site picked
	/// for a city has at least two sides of Plains above the water (see CitySites.Measure), so the first two gates,
	/// which get the farms, only take one of the last two kinds in a city spawned where none would go. A gate past those
	/// two has no farm, so its side only needs a way out - a narrower, shorter strip past the gate's road, out past
	/// where the moat's bank meets the world's ground, open whatever its biome (see RateWays)
	/// </summary>
	/// <remarks>
	/// The ground is read from the world's generator, as it was made, so every game rates a city's sides the same,
	/// whether or not its ground has loaded
	/// </remarks>
	internal static class CityGateSides
	{
		/// <summary>
		/// The ratings, worst first - a side out of the Plains, one of Plains reaching into the water, a steep side with
		/// flatter ones enough for the farms, a steep side the farms need, and an open one
		/// </summary>
		public const int NoFarm = 0;
		public const int Water = 1;
		public const int Steeper = 2;
		public const int Steep = 3;
		public const int Open = 4;

		/// <summary>
		/// The ratings' names for the log, by rating
		/// </summary>
		public static readonly string[] Names = { "no farm", "water", "steeper", "steep", "open" };

		/// <summary>
		/// Where the ground past a side is read - from how far out from the city's middle to how far, how far either side
		/// of the side's middle, and how far apart the points are, in meters. It reaches past the walls to the far edge
		/// of the city's ground, as wide as a farm
		/// </summary>
		internal const float From = 50f;
		internal const float To = CitySites.SiteReach;
		internal const float Aside = CityFarms.MostAside;
		internal const float Step = 10f;

		/// <summary>
		/// The most the ground past a side can rise or fall from the city's height for a way out, in meters
		/// </summary>
		internal const float MostRise = 12f;

		/// <summary>
		/// Where the ground past a side is read for a gate with no farm - from From out past the farthest the moat's bank
		/// reaches by WayPast, how far either side of the gate's road, and how far apart the points are, in meters
		/// </summary>
		internal const float WayPast = 20f;
		internal const float WayTo = CitySites.BankReach + WayPast;
		internal const float WayAside = 10f;
		internal const float WayStep = 5f;

		/// <summary>
		/// Rates each side of a city by the world's ground out past it, for a gate with a farm
		/// </summary>
		/// <param name="anchor">Where the city's anchor stands, on the ground</param>
		/// <returns>Each side's rating, by its index into CityLayout.Sides, or null with no world to read</returns>
		public static int[] Rate(Vector3 anchor)
		{
			WorldGenerator world = WorldGenerator.instance;
			if (world == null)
			{
				return(null);
			}
			float water = ((ZoneSystem.instance != null) ? ZoneSystem.instance.m_waterLevel : ZoneSystem.c_WaterLevel);
			Vector2 spot = new Vector2(anchor.x, anchor.z);
			float level = CitySites.LevelAt(spot);
			bool[] plains = new bool[CityLayout.Sides.Length];
			float[] rises = new float[CityLayout.Sides.Length];
			for (int side = 0; side < rises.Length; side++)
			{
				plains[side] = Farmable(spot, side);
				rises[side] = (plains[side] ? FarmGround(spot, side, level, water) : float.PositiveInfinity);
			}
			return(RateFarms(plains, rises));
		}

		/// <summary>
		/// Rates each side of a city for a gate with a farm by what was found past it - of the steep ones, only as many
		/// as the farms need with the flatter sides are rated Steep, so the farms go on the sides the city's site was
		/// measured by (see CitySites.FarmRiseOf)
		/// </summary>
		/// <param name="plains">Whether the ground past each side is Plains (see Farmable)</param>
		/// <param name="rises">How far the ground past each side stands from the city's height, infinite for a side
		/// reaching into the water (see FarmGround)</param>
		/// <returns>Each side's rating</returns>
		internal static int[] RateFarms(bool[] plains, float[] rises)
		{
			float needed = CitySites.FarmRiseOf(rises);
			int[] ratings = new int[rises.Length];
			for (int side = 0; side < ratings.Length; side++)
			{
				if (!plains[side])
				{
					ratings[side] = NoFarm;
				}
				else if (float.IsPositiveInfinity(rises[side]))
				{
					ratings[side] = Water;
				}
				else if (rises[side] <= CitySites.FarmRise)
				{
					ratings[side] = Open;
				}
				else
				{
					ratings[side] = ((rises[side] <= needed) ? Steep : Steeper);
				}
			}
			return(ratings);
		}

		/// <summary>
		/// Checks each side of a city for a way out past a gate with no farm, on the ground past the gate's road (see
		/// IsWay), whatever its biome or room for a farm
		/// </summary>
		/// <param name="anchor">Where the city's anchor stands, on the ground</param>
		/// <returns>Whether each side has a way out, by its index into CityLayout.Sides, or null with no world to
		/// read</returns>
		public static bool[] RateWays(Vector3 anchor)
		{
			WorldGenerator world = WorldGenerator.instance;
			if (world == null)
			{
				return(null);
			}
			float water = ((ZoneSystem.instance != null) ? ZoneSystem.instance.m_waterLevel : ZoneSystem.c_WaterLevel);
			float level = CitySites.LevelAt(new Vector2(anchor.x, anchor.z));
			bool[] ways = new bool[CityLayout.Sides.Length];
			for (int side = 0; side < ways.Length; side++)
			{
				List<float> heights = new List<float>();
				bool mountains = false;
				foreach (Vector2 offset in WayPointLists[side])
				{
					float x = anchor.x + offset.x;
					float z = anchor.z + offset.y;
					heights.Add(world.GetHeight(x, z));
					mountains |= (world.GetBiome(x, z) == Heightmap.Biome.Mountain);
				}
				ways[side] = IsWay(heights, mountains, level, water);
			}
			return(ways);
		}

		/// <summary>
		/// Where the ground past each side is read for a gate with no farm, by side (see MakeWayPoints)
		/// </summary>
		private static readonly List<Vector2>[] WayPointLists = MakeAllWayPoints();

		/// <summary>
		/// Lists where the ground past each side is read for a gate with no farm
		/// </summary>
		/// <returns>The points, by side</returns>
		private static List<Vector2>[] MakeAllWayPoints()
		{
			List<Vector2>[] all = new List<Vector2>[CityLayout.Sides.Length];
			for (int side = 0; side < all.Length; side++)
			{
				all[side] = MakeWayPoints(side);
			}
			return(all);
		}

		/// <summary>
		/// Lists where the ground past a side is read for a gate with no farm, out from the city's middle - a strip
		/// WayAside either side of the side's middle line, which the gate and its road sit on, from From to WayTo in rows
		/// spaced evenly at most WayStep apart, so the last row lies at WayTo
		/// </summary>
		/// <param name="side">The side, an index into CityLayout.Sides</param>
		/// <returns>The points, from the city's middle</returns>
		internal static List<Vector2> MakeWayPoints(int side)
		{
			List<Vector2> points = new List<Vector2>();
			Vector2 outward = CityLayout.Sides[side];
			Vector2 across = new Vector2(outward.y, -outward.x);
			int rows = Mathf.CeilToInt((WayTo - From) / WayStep - 0.001f);
			for (int row = 0; row <= rows; row++)
			{
				float distance = Mathf.Lerp(From, WayTo, row / (float)rows);
				for (float aside = -WayAside; aside <= WayAside + 0.001f; aside += WayStep)
				{
					points.Add(outward * distance + across * aside);
				}
			}
			return(points);
		}

		/// <summary>
		/// Works out how far the ground past a side stands from a city's height for a farm - the farthest any point read
		/// past it does - or infinite when it has no ground for a farm: out of the Plains (see Farmable) or less than
		/// CitySites.AboveWater over the water
		/// </summary>
		/// <param name="spot">Where the city's plaza stands, seen from above</param>
		/// <param name="side">The side, an index into CityLayout.Sides</param>
		/// <param name="level">The city's height</param>
		/// <param name="water">The water's height</param>
		/// <returns>How far, in meters</returns>
		internal static float FarmGround(Vector2 spot, int side, float level, float water)
		{
			if (!Farmable(spot, side))
			{
				return(float.PositiveInfinity);
			}
			WorldGenerator world = WorldGenerator.instance;
			float most = 0f;
			IReadOnlyList<Vector2> points = SidePoints(side);
			for (int i = 0; i < points.Count; i++)
			{
				float height = world.GetHeight(spot.x + points[i].x, spot.y + points[i].y);
				if (height < water + CitySites.AboveWater)
				{
					return(float.PositiveInfinity);
				}
				most = Mathf.Max(most, Mathf.Abs(height - level));
			}
			return(most);
		}

		/// <summary>
		/// Checks whether the ground past a side is Plains for a farm's crops to grow on - every point read past it, and
		/// every corner of the zones under that strip, since a zone's heightmap gives what's on it the biome of its
		/// nearest corner
		/// </summary>
		/// <param name="spot">Where the city's plaza stands, seen from above</param>
		/// <param name="side">The side, an index into CityLayout.Sides</param>
		/// <returns>True when it is</returns>
		internal static bool Farmable(Vector2 spot, int side)
		{
			WorldGenerator world = WorldGenerator.instance;
			IReadOnlyList<Vector2> points = SidePoints(side);
			for (int i = 0; i < points.Count; i++)
			{
				if (world.GetBiome(spot.x + points[i].x, spot.y + points[i].y) != Heightmap.Biome.Plains)
				{
					return(false);
				}
			}
			CityLayout.Box strip = Strip(side);
			List<Vector2> corners = CitySites.ScratchFarmCorners();
			CitySites.ZoneCorners(spot + strip.Min, spot + strip.Max, corners);
			for (int i = 0; i < corners.Count; i++)
			{
				if (world.GetBiomeSector(corners[i].x, corners[i].y).Biome != Heightmap.Biome.Plains)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Gets the strip of ground past a side whose points are read, out from the city's middle
		/// </summary>
		/// <param name="side">The side, an index into CityLayout.Sides</param>
		/// <returns>The strip</returns>
		internal static CityLayout.Box Strip(int side)
		{
			Vector2 outward = CityLayout.Sides[side];
			Vector2 across = new Vector2(outward.y, -outward.x);
			return(CityLayout.Box.Of(outward * From - across * Aside, outward * To + across * Aside));
		}

		/// <summary>
		/// Where the ground past each side is read, by side (see MakeSidePoints)
		/// </summary>
		private static readonly List<Vector2>[] SidePointLists = MakeAllSidePoints();

		/// <summary>
		/// Lists where the ground past each side is read
		/// </summary>
		/// <returns>The points, by side</returns>
		private static List<Vector2>[] MakeAllSidePoints()
		{
			List<Vector2>[] all = new List<Vector2>[CityLayout.Sides.Length];
			for (int side = 0; side < all.Length; side++)
			{
				all[side] = MakeSidePoints(side);
			}
			return(all);
		}

		/// <summary>
		/// Gets where the ground past a side is read, out from the city's middle - the same list each time, which
		/// mustn't be changed
		/// </summary>
		/// <param name="side">The side, an index into CityLayout.Sides</param>
		/// <returns>The points, from the city's middle</returns>
		internal static IReadOnlyList<Vector2> SidePoints(int side)
		{
			return(SidePointLists[side]);
		}

		/// <summary>
		/// Lists where the ground past a side is read, out from the city's middle
		/// </summary>
		/// <param name="side">The side, an index into CityLayout.Sides</param>
		/// <returns>The points, from the city's middle</returns>
		internal static List<Vector2> MakeSidePoints(int side)
		{
			List<Vector2> points = new List<Vector2>();
			Vector2 outward = CityLayout.Sides[side];
			Vector2 across = new Vector2(outward.y, -outward.x);
			for (float distance = From; distance <= To + 0.001f; distance += Step)
			{
				for (float aside = -Aside; aside <= Aside + 0.001f; aside += Step)
				{
					points.Add(outward * distance + across * aside);
				}
			}
			return(points);
		}

		/// <summary>
		/// Checks whether a side's ground gives a way out - none of it under the water or in the mountains, or rising or
		/// falling more than MostRise from the city's height
		/// </summary>
		/// <param name="heights">The ground's heights past the side</param>
		/// <param name="mountains">Whether any of it is in the mountains</param>
		/// <param name="level">The city's height</param>
		/// <param name="water">The water's height</param>
		/// <returns>True when it does</returns>
		internal static bool IsWay(List<float> heights, bool mountains, float level, float water)
		{
			return(!mountains && !heights.Exists((float height) => height < water || Mathf.Abs(height - level) > MostRise));
		}
	}
}
