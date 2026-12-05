using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Rates each side of a city for a gate by the world's ground out past it, where the gate's farm and the way out
	/// would go - the open sides first, then the rough ones, cut into mountains or rising or falling far from the city's
	/// height, and those running into the water last (see CityLayout.PickGates)
	/// </summary>
	/// <remarks>
	/// The ground is read from the world's generator, as it was made, so every game rates a city's sides the same,
	/// whether or not its ground has loaded
	/// </remarks>
	internal static class CityGateSides
	{
		/// <summary>
		/// The ratings, worst first - a side running into the water, a rough side and an open one
		/// </summary>
		public const int Water = 0;
		public const int Rough = 1;
		public const int Open = 2;

		/// <summary>
		/// The ratings' names for the log, by rating
		/// </summary>
		public static readonly string[] Names = { "water", "rough", "open" };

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
		/// The most the ground past a side can rise or fall from the city's height for it to be open, in meters
		/// </summary>
		internal const float MostRise = 12f;

		/// <summary>
		/// Rates each side of a city by the world's ground out past it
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
			int[] ratings = new int[CityLayout.Sides.Length];
			for (int side = 0; side < ratings.Length; side++)
			{
				List<float> heights = new List<float>();
				bool mountains = false;
				foreach (Vector2 offset in SidePoints(side))
				{
					float x = anchor.x + offset.x;
					float z = anchor.z + offset.y;
					heights.Add(world.GetHeight(x, z));
					mountains |= (world.GetBiome(x, z) == Heightmap.Biome.Mountain);
				}
				ratings[side] = RateSide(heights, mountains, anchor.y, water);
			}
			return(ratings);
		}

		/// <summary>
		/// Lists where the ground past a side is read, out from the city's middle
		/// </summary>
		/// <param name="side">The side, an index into CityLayout.Sides</param>
		/// <returns>The points, from the city's middle</returns>
		internal static List<Vector2> SidePoints(int side)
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
		/// Rates a side by its ground's heights - running into the water when any lies under it, rough when any is in the
		/// mountains or rises or falls more than MostRise from the city's height, and open otherwise
		/// </summary>
		/// <param name="heights">The ground's heights past the side</param>
		/// <param name="mountains">Whether any of it is in the mountains</param>
		/// <param name="level">The city's height</param>
		/// <param name="water">The water's height</param>
		/// <returns>The rating</returns>
		internal static int RateSide(List<float> heights, bool mountains, float level, float water)
		{
			if (heights.Exists((float height) => height < water))
			{
				return(Water);
			}
			if (mountains || heights.Exists((float height) => Mathf.Abs(height - level) > MostRise))
			{
				return(Rough);
			}
			return(Open);
		}
	}
}
