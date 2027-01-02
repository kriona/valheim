using System;
using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Works out where an Ashlands city could stand - a walled city on dry land, with nothing outside its walls - from the
	/// world's plan, apart from the game so it can be tested. The vv_scanashlands command reports on it (see
	/// AshlandsSiteScan), and no Ashlands city is placed yet
	/// </summary>
	/// <remarks>
	/// The Ashlands is flat, but lava lies over about a quarter of it, and next to no stretch a city's size is without any.
	/// So lava never turns a spot down, and how much of it a city would have to clear decides which spots come first
	/// </remarks>
	internal static class AshlandsSites
	{
		/// <summary>
		/// How far from its plaza a city's ground reaches along x and z unless the command says, its walls and a little
		/// past them, in meters
		/// </summary>
		internal const float DefaultReach = 80f;

		/// <summary>
		/// The most lava that should lie over a city's ground, from 0 to 1, when the world has spots enough with less
		/// </summary>
		internal const float LavaWanted = 0.2f;

		/// <summary>
		/// How far past a city's ground the world's own is checked, where a bank runs from one to the other, in meters
		/// </summary>
		internal const float BankReach = CityPlan.BankMax;

		/// <summary>
		/// How much of the lava's paint ground has for it to burn (see Heightmap.IsLava)
		/// </summary>
		internal const float LavaMask = 0.6f;

		/// <summary>
		/// The world's plan as a spot is measured by it - the water's level, and the ground's height, its biome and whether
		/// it's lava at a point, each by the point's x and z
		/// </summary>
		internal class World
		{
			public float Water;
			public Func<float, float, float> Height;
			public Func<float, float, Heightmap.Biome> Biome;
			public Func<float, float, bool> Lava;
		}

		/// <summary>
		/// What was found measuring a spot for a city (see Measure)
		/// </summary>
		internal struct Survey
		{
			/// <summary>
			/// Where its plaza would stand, seen from above, and why a city can't go there, or null when it can
			/// </summary>
			public Vector2 Spot;
			public string Failed;

			/// <summary>
			/// The height its ground would be leveled to, about, and how far the ground under the city and around it stands
			/// from that at most, in meters
			/// </summary>
			public float Level;
			public float GroundRise;
			public float BankRise;

			/// <summary>
			/// How much of its ground is lava, from 0 to 1
			/// </summary>
			public float LavaShare;
		}

		/// <summary>
		/// Measures a spot for a city - all of its ground in the Ashlands, by the corners of the zones under it too, since
		/// the game goes by those (see CitySites.Measure), and at least CitySites.AboveWater over the water
		/// </summary>
		/// <param name="spot">Where its plaza would stand, seen from above</param>
		/// <param name="reach">How far from there its ground reaches along x and z, in meters</param>
		/// <param name="world">The world's plan</param>
		/// <returns>What was found</returns>
		internal static Survey Measure(Vector2 spot, float reach, World world)
		{
			Survey survey = new Survey { Spot = spot };
			if (world.Biome(spot.x, spot.y) != Heightmap.Biome.AshLands)
			{
				survey.Failed = "their middle out of the Ashlands";
				return(survey);
			}
			if (world.Height(spot.x, spot.y) < world.Water + CitySites.AboveWater)
			{
				survey.Failed = "their middle in the water";
				return(survey);
			}
			int side = Mathf.CeilToInt(reach / CitySites.SampleStep);
			List<float> heights = new List<float>();
			int lava = 0;
			for (int i = -side; i <= side; i++)
			{
				for (int j = -side; j <= side; j++)
				{
					Vector2 at = spot + new Vector2(i, j) * (reach / side);
					float height = world.Height(at.x, at.y);
					if (height < world.Water + CitySites.AboveWater)
					{
						survey.Failed = "their ground reaching into the water";
						return(survey);
					}
					heights.Add(height);
					lava += (world.Lava(at.x, at.y) ? 1 : 0);
				}
			}
			foreach (Vector2 corner in CitySites.ZoneCorners(spot - Vector2.one * reach, spot + Vector2.one * reach))
			{
				if (world.Biome(corner.x, corner.y) != Heightmap.Biome.AshLands)
				{
					survey.Failed = "their ground reaching out of the Ashlands";
					return(survey);
				}
			}
			survey.LavaShare = lava / (float)heights.Count;
			heights.Sort();
			survey.Level = heights[heights.Count / 2];
			survey.GroundRise = Mathf.Max(heights[heights.Count - 1] - survey.Level, survey.Level - heights[0]);
			int around = Mathf.FloorToInt((reach + BankReach) / CitySites.SampleStep);
			for (int i = -around; i <= around; i++)
			{
				for (int j = -around; j <= around; j++)
				{
					Vector2 offset = new Vector2(i, j) * CitySites.SampleStep;
					if (Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.y)) > reach)
					{
						survey.BankRise = Mathf.Max(survey.BankRise, CitySites.Stands(world.Height(spot.x + offset.x, spot.y + offset.y), survey.Level, world.Water));
					}
				}
			}
			return(survey);
		}

		/// <summary>
		/// Checks whether a spot that will do is a good one - no more lava than LavaWanted, and the ground around it near
		/// enough its height for the bank a Plains city has
		/// </summary>
		/// <param name="survey">What was found there</param>
		/// <returns>True when it is</returns>
		internal static bool IsGood(Survey survey)
		{
			return(survey.Failed == null && survey.LavaShare <= LavaWanted && survey.BankRise <= CitySites.BankRise);
		}

		/// <summary>
		/// Orders two spots that will do, the one with less lava first, then the one with flatter ground around it
		/// </summary>
		/// <param name="a">One</param>
		/// <param name="b">The other</param>
		/// <returns>Less than 0 when the first comes first</returns>
		internal static int Easier(Survey a, Survey b)
		{
			return((a.LavaShare != b.LavaShare) ? a.LavaShare.CompareTo(b.LavaShare) : a.BankRise.CompareTo(b.BankRise));
		}

		/// <summary>
		/// Lists the steps of spots cities are picked from, the best first - the good ones, then all that will do, and last
		/// those again nearer each other (see CitySites.PickInTiers)
		/// </summary>
		/// <param name="found">What was found at each spot that will do</param>
		/// <returns>The steps, each with its easiest spots first</returns>
		internal static List<CitySites.Tier> TiersOf(List<Survey> found)
		{
			List<Survey> sorted = new List<Survey>(found);
			sorted.Sort(Easier);
			List<Vector2> good = sorted.FindAll(IsGood).ConvertAll((Survey survey) => survey.Spot);
			List<Vector2> any = sorted.ConvertAll((Survey survey) => survey.Spot);
			return(new List<CitySites.Tier>
			{
				new CitySites.Tier { Name = "a good spot", Spots = good, Gap = CitySites.CityGap },
				new CitySites.Tier { Name = "more lava or steeper ground around it than a city wants", Spots = any, Gap = CitySites.CityGap },
				new CitySites.Tier { Name = "nearer another city than a city wants", Spots = any, Gap = CitySites.NearCityGap }
			});
		}
	}
}
