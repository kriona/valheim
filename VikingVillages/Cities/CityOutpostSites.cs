using System;
using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Works out where a city's farm in the Meadows could stand (see CityOutpost) from the world's plan, apart from the
	/// game so it can be tested - flat, dry ground with the Meadows all around it, the flattest first
	/// </summary>
	internal static class CityOutpostSites
	{
		/// <summary>
		/// How far apart the spots looked at are, and how far apart the heights under each are measured, in meters
		/// </summary>
		internal const float SearchStep = 75f;
		internal const float SampleStep = 4f;

		/// <summary>
		/// How high over the water a farm's ground stands at the least, and how far any of it can stand from the height
		/// it's leveled to, in meters
		/// </summary>
		internal const float AboveWater = 2f;
		internal const float MostRise = 2f;

		/// <summary>
		/// How far from the world's middle the spots looked at start, so no farm stands where players do, in meters
		/// </summary>
		internal const float Nearest = 600f;

		/// <summary>
		/// The world's plan as a spot is measured by it - the water's level, and the ground's height and biome at a point,
		/// each by the point's x and z
		/// </summary>
		internal class World
		{
			public float Water;
			public Func<float, float, float> Height;
			public Func<float, float, Heightmap.Biome> Biome;
		}

		/// <summary>
		/// What was found measuring a spot - where the farm's middle would stand, seen from above, whether a farm can go
		/// there, the height its ground would be leveled to and how far any of it stands from that, in meters
		/// </summary>
		internal struct Survey
		{
			public Vector2 Spot;
			public bool Fits;
			public float Level;
			public float Rise;
		}

		/// <summary>
		/// Measures a spot for a farm
		/// </summary>
		/// <param name="spot">Where its middle would stand, seen from above</param>
		/// <param name="half">Half its size, in meters</param>
		/// <param name="world">The world's plan</param>
		/// <returns>What was found</returns>
		internal static Survey Measure(Vector2 spot, Vector2 half, World world)
		{
			Survey survey = new Survey { Spot = spot };
			if (world.Biome(spot.x, spot.y) != Heightmap.Biome.Meadows || world.Height(spot.x, spot.y) < world.Water + AboveWater)
			{
				return(survey);
			}
			float low = float.MaxValue;
			float high = float.MinValue;
			List<float> heights = new List<float>();
			int across = Mathf.Max(1, Mathf.CeilToInt(half.x / SampleStep));
			int along = Mathf.Max(1, Mathf.CeilToInt(half.y / SampleStep));
			for (int i = -across; i <= across; i++)
			{
				for (int j = -along; j <= along; j++)
				{
					Vector2 at = spot + new Vector2(half.x * i / across, half.y * j / along);
					float height = world.Height(at.x, at.y);
					low = Mathf.Min(low, height);
					high = Mathf.Max(high, height);
					// No height between the two would be near enough both
					if (height < world.Water + AboveWater || high - low > MostRise * 2f || world.Biome(at.x, at.y) != Heightmap.Biome.Meadows)
					{
						return(survey);
					}
					heights.Add(height);
				}
			}
			// The game grows crops by the biome of the corners of the zone they're in
			foreach (Vector2 corner in CitySites.ZoneCorners(spot - half, spot + half))
			{
				if (world.Biome(corner.x, corner.y) != Heightmap.Biome.Meadows)
				{
					return(survey);
				}
			}
			heights.Sort();
			survey.Level = heights[heights.Count / 2];
			survey.Rise = Mathf.Max(high - survey.Level, survey.Level - low);
			survey.Fits = (survey.Rise <= MostRise);
			return(survey);
		}

		/// <summary>
		/// Picks the flattest of the spots a farm fits on that the rest of the world leaves free
		/// </summary>
		/// <param name="found">What was found at each spot, in any order, sorted</param>
		/// <param name="free">Checks whether nothing else stands near a spot</param>
		/// <param name="picked">Set to the spot picked</param>
		/// <returns>False when there's none</returns>
		internal static bool Pick(List<Survey> found, Predicate<Vector2> free, out Survey picked)
		{
			found.Sort((Survey a, Survey b) => a.Rise.CompareTo(b.Rise));
			foreach (Survey survey in found)
			{
				if (survey.Fits && free(survey.Spot))
				{
					picked = survey;
					return(true);
				}
			}
			picked = default(Survey);
			return(false);
		}
	}
}
