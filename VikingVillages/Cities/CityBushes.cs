using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The Plains' bushes a city gets scattered across the open spaces inside its walls - ground at least OpenRoom
	/// clear of the buildings, roads, paths, the plaza, the standing stone and everything else the designs put up (see
	/// CityStone.Of) - about one for every AreaPerBush square meters of it, at random spots Spacing apart, each turned
	/// and sized at random
	/// </summary>
	internal static class CityBushes
	{
		/// <summary>
		/// The bushes a city grows, one picked at random for each spot - the Plains' smaller bush, leaving out its larger
		/// shrub_2_heath
		/// </summary>
		internal static readonly string[] Prefabs = { "Bush01_heath" };

		/// <summary>
		/// The smallest and largest a bush is grown, as a share of its prefab's size
		/// </summary>
		internal const float ScaleMin = 0.8f;
		internal const float ScaleMax = 1.25f;

		/// <summary>
		/// Half the ground a bush takes either way at its largest, in meters
		/// </summary>
		internal const float Half = 1.5f;

		/// <summary>
		/// How far a bush's ground keeps from everything else in the city, in meters, which makes the open spaces it goes
		/// in at least 3 + 2 x 1.5 = 6 meters across
		/// </summary>
		internal const float OpenRoom = 1.5f;

		/// <summary>
		/// How far apart the spots looked at are, in meters, each standing for that much ground squared
		/// </summary>
		internal const float Step = 1f;

		/// <summary>
		/// How much open ground there is for each bush, in square meters, and how far apart bushes stand at the least, in
		/// meters
		/// </summary>
		internal const float AreaPerBush = 10f;
		internal const float Spacing = 2.5f;

		/// <summary>
		/// What the city's seed is mixed with for the random that picks the bushes, so it leaves the layout's picks as
		/// they are
		/// </summary>
		internal const int Salt = 0x5a1e2b9d;

		/// <summary>
		/// Adds bushes to the open spaces inside the city's walls
		/// </summary>
		/// <param name="plan">The city's plan, with its buildings, walls, paths, lanterns and standing stone</param>
		/// <param name="random">The bushes' random</param>
		/// <returns>How many bushes it added</returns>
		internal static int Add(CityPlan plan, System.Random random)
		{
			List<Vector2> open = OpenSpots(Obstacles(plan));
			List<Vector2> spots = Pick(open, CountFor(open.Count), random);
			foreach (Vector2 spot in spots)
			{
				string prefab = Prefabs[random.Next(Prefabs.Length)];
				float yaw = (float)(random.NextDouble() * 360.0);
				float scale = ScaleMin + (float)random.NextDouble() * (ScaleMax - ScaleMin);
				plan.Items.Add(new CityPlan.Item { Kind = CityPlan.ItemKind.Bush, Prefab = prefab, Position = new Vector3(spot.x, 0f, spot.y), Rotation = CityPlan.Yaw(yaw), Building = -1, Scale = scale });
			}
			return(spots.Count);
		}

		/// <summary>
		/// Gathers what the bushes keep clear of - what the standing stone does (see CityStone.Of), and the ground the
		/// stone and the dirt around its foot take, either way round
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <returns>What they keep clear of</returns>
		internal static CityStone.Obstacles Obstacles(CityPlan plan)
		{
			CityStone.Obstacles obstacles = CityStone.Of(plan);
			Vector2 unturned = CityStone.ClearHalf(false);
			Vector2 half = Vector2.one * Mathf.Max(unturned.x, unturned.y);
			foreach (CityPlan.Item item in plan.Items)
			{
				if (item.Kind == CityPlan.ItemKind.Prefab && item.Prefab == CityStone.Prefab)
				{
					obstacles.Boxes.Add(CityLayout.Box.Around(new Vector2(item.Position.x, item.Position.z), half));
				}
			}
			return(obstacles);
		}

		/// <summary>
		/// Lists the spots in the open spaces - every Step meters inside the walls' ring road, where a bush's ground
		/// lies at least OpenRoom from everything it keeps clear of
		/// </summary>
		/// <param name="obstacles">What the bushes keep clear of</param>
		/// <returns>The spots</returns>
		internal static List<Vector2> OpenSpots(CityStone.Obstacles obstacles)
		{
			List<Vector2> open = new List<Vector2>();
			Vector2 half = new Vector2(Half, Half);
			for (float x = obstacles.Inside.Min.x + Half; x <= obstacles.Inside.Max.x - Half; x += Step)
			{
				for (float z = obstacles.Inside.Min.y + Half; z <= obstacles.Inside.Max.y - Half; z += Step)
				{
					Vector2 center = new Vector2(x, z);
					if (CityStone.Room(obstacles, CityLayout.Box.Around(center, half), OpenRoom) >= OpenRoom)
					{
						open.Add(center);
					}
				}
			}
			return(open);
		}

		/// <summary>
		/// Works out how many bushes the open spots get - one for every AreaPerBush square meters they stand for
		/// </summary>
		/// <param name="spots">How many open spots there are</param>
		/// <returns>How many bushes</returns>
		internal static int CountFor(int spots)
		{
			return(Mathf.RoundToInt(spots * Step * Step / AreaPerBush));
		}

		/// <summary>
		/// Picks spots for the bushes at random from the open ones, each at least Spacing from those picked before, until
		/// there are enough or none is left that far from them
		/// </summary>
		/// <param name="open">The open spots</param>
		/// <param name="count">How many to pick at most</param>
		/// <param name="random">The random that picks them</param>
		/// <returns>The spots picked</returns>
		internal static List<Vector2> Pick(List<Vector2> open, int count, System.Random random)
		{
			List<Vector2> shuffled = new List<Vector2>(open);
			for (int i = shuffled.Count - 1; i > 0; i--)
			{
				int j = random.Next(i + 1);
				Vector2 swap = shuffled[i];
				shuffled[i] = shuffled[j];
				shuffled[j] = swap;
			}
			List<Vector2> picked = new List<Vector2>();
			foreach (Vector2 spot in shuffled)
			{
				if (picked.Count >= count)
				{
					break;
				}
				if (!picked.Exists((Vector2 other) => Vector2.Distance(other, spot) < Spacing))
				{
					picked.Add(spot);
				}
			}
			return(picked);
		}
	}
}
