using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Finds where a harbor layout with stairs down to land (see HarborTryLayout.Shore) can stand on a shore near a
	/// player - its stairs coming down on dry ground and its decks over the water
	/// </summary>
	internal static class HarborSite
	{
		/// <summary>
		/// How far from the player the stairs can come down, how far apart the spots tried are, and how many ways the
		/// layout is turned at each, the ways a player can turn a piece to (see VillageLayout.BuildStep)
		/// </summary>
		internal const float Reach = 40f;
		private const float SpotStep = 2f;
		private const int Ways = 16;

		/// <summary>
		/// How far apart the ground under a layout is checked, in meters
		/// </summary>
		private const float CheckStep = 2f;

		/// <summary>
		/// How much farther off a spot counts when the layout there heads the other way from where the player faces, in
		/// meters
		/// </summary>
		private const float TurnCost = 20f;

		/// <summary>
		/// How far under the water the foot of the last stair can be, in meters, so stairs built in whole steps down from
		/// the deck still count as reaching dry ground
		/// </summary>
		private const float FootUnder = 0.1f;

		/// <summary>
		/// A place to try
		/// </summary>
		private struct Spot
		{
			public Vector3 Origin;
			public Quaternion Turn;
			public float Cost;
		}

		/// <summary>
		/// Finds the spot nearest the player where a layout's stairs come down on land and its decks stand over the water,
		/// rather one that heads out the way the player faces
		/// </summary>
		/// <param name="layout">The layout</param>
		/// <param name="ground">Gives the ground's height at a spot in the world, or null where it hasn't loaded</param>
		/// <param name="taken">What's in the way, like pieces already built</param>
		/// <param name="player">Where the player stands</param>
		/// <param name="facing">The way they face, level and 1 long</param>
		/// <param name="water">The sea's level</param>
		/// <param name="deck">How high the decks' tops go</param>
		/// <param name="origin">Where the layout goes</param>
		/// <param name="turn">How it's turned</param>
		/// <returns>False when it has no stairs or fits nowhere near the player</returns>
		internal static bool OnShore(HarborTryLayout layout, System.Func<Vector3, float?> ground, List<Vector3> taken, Vector3 player, Vector3 facing, float water, float deck, out Vector3 origin, out Quaternion turn)
		{
			origin = Vector3.zero;
			turn = Quaternion.identity;
			List<HarborStairs> stairs = HarborStairs.Find(layout.Parts);
			if (stairs.Count == 0)
			{
				return(false);
			}
			Vector3 foot = Vector3.zero;
			foreach (HarborStairs stair in stairs)
			{
				foot += stair.Next / stairs.Count;
			}
			// Heights to the nearest meter are looked up once each, since thousands of spots share the same ground
			Dictionary<Vector2Int, float?> heights = new Dictionary<Vector2Int, float?>();
			System.Func<Vector3, float?> rough = (Vector3 point) =>
			{
				Vector2Int key = new Vector2Int(Mathf.RoundToInt(point.x), Mathf.RoundToInt(point.z));
				if (!heights.TryGetValue(key, out float? height))
				{
					height = ground(new Vector3(key.x, 0f, key.y));
					heights[key] = height;
				}
				return(height);
			};
			List<Spot> spots = Spots(foot, rough, player, facing, water, deck);
			spots.Sort((Spot first, Spot second) => first.Cost.CompareTo(second.Cost));
			foreach (Spot spot in spots)
			{
				if (Fits(layout, rough, taken, spot, water) && Fits(layout, ground, taken, spot, water))
				{
					origin = spot.Origin;
					turn = spot.Turn;
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Lists the places to try, each with the stairs coming down on dry ground lower than the deck
		/// </summary>
		/// <param name="foot">Where the stairs come down in the layout</param>
		/// <param name="ground">Gives the ground's height at a spot in the world, or null where it hasn't loaded</param>
		/// <param name="player">Where the player stands</param>
		/// <param name="facing">The way they face</param>
		/// <param name="water">The sea's level</param>
		/// <param name="deck">How high the decks' tops go</param>
		/// <returns>The places</returns>
		private static List<Spot> Spots(Vector3 foot, System.Func<Vector3, float?> ground, Vector3 player, Vector3 facing, float water, float deck)
		{
			List<Spot> spots = new List<Spot>();
			for (float x = -Reach; x <= Reach; x += SpotStep)
			{
				for (float z = -Reach; z <= Reach; z += SpotStep)
				{
					Vector3 point = new Vector3(player.x + x, 0f, player.z + z);
					float away = Mathf.Sqrt(x * x + z * z);
					float? height = ((away <= Reach) ? ground(point) : null);
					if (height == null || height.Value < water || height.Value >= deck)
					{
						continue;
					}
					for (int way = 0; way < Ways; way++)
					{
						float yaw = way * VillageLayout.BuildStep * Mathf.Deg2Rad;
						Vector3 inland = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
						Quaternion turn = HarborTryLayout.Turn(Vector3.forward, inland);
						Vector3 origin = point - turn * foot;
						origin.y = deck;
						spots.Add(new Spot { Origin = origin, Turn = turn, Cost = away + TurnCost * (1f + Vector3.Dot(inland, facing)) / 2f });
					}
				}
			}
			return(spots);
		}

		/// <summary>
		/// Checks whether a layout can stand at a place
		/// </summary>
		/// <param name="layout">The layout</param>
		/// <param name="ground">Gives the ground's height at a spot in the world, or null where it hasn't loaded</param>
		/// <param name="taken">What's in the way</param>
		/// <param name="spot">The place</param>
		/// <param name="water">The sea's level</param>
		/// <returns>True when its stairs reach dry ground, its decks are over the water, the shore under its landing is
		/// lower than the deck and nothing is in the way</returns>
		private static bool Fits(HarborTryLayout layout, System.Func<Vector3, float?> ground, List<Vector3> taken, Spot spot, float water)
		{
			Vector3 origin = spot.Origin;
			Quaternion turn = spot.Turn;
			if (TooHigh(ground, origin, turn, layout.Min, layout.WaterMax, water) != null || TooHigh(ground, origin, turn, layout.LandMin, layout.Max, origin.y) != null)
			{
				return(false);
			}
			if (layout.StairsDown((Vector3 point) => ground(origin + turn * point) - origin.y, out List<VillageBlueprints.Part> added) != null)
			{
				return(false);
			}
			if (added.Exists((VillageBlueprints.Part part) => !HarborTryLayout.IsPillar(part) && origin.y + part.Position.y < water - FootUnder))
			{
				return(false);
			}
			Vector3 half = new Vector3(HarborStairs.HalfWidth, 0f, HarborStairs.HalfWidth);
			return(!taken.Exists((Vector3 point) => HarborTryLayout.Covers(point, origin, turn, layout.Min, layout.Max) || added.Exists((VillageBlueprints.Part part) => HarborTryLayout.Covers(point, origin, turn, part.Position - half, part.Position + half))));
		}

		/// <summary>
		/// Finds ground too high for part of a layout
		/// </summary>
		/// <param name="ground">Gives the ground's height at a spot in the world, or null where it hasn't loaded</param>
		/// <param name="origin">Where the layout stands</param>
		/// <param name="turn">How it's turned</param>
		/// <param name="min">The part's low corner in the layout</param>
		/// <param name="max">Its high corner</param>
		/// <param name="highest">The height the ground has to be under</param>
		/// <returns>The first spot found that's too high or hasn't loaded, or null when there's none</returns>
		internal static Vector3? TooHigh(System.Func<Vector3, float?> ground, Vector3 origin, Quaternion turn, Vector3 min, Vector3 max, float highest)
		{
			for (float x = min.x; x < max.x + CheckStep; x += CheckStep)
			{
				for (float z = min.z; z < max.z + CheckStep; z += CheckStep)
				{
					Vector3 point = origin + turn * new Vector3(Mathf.Min(x, max.x), 0f, Mathf.Min(z, max.z));
					float? height = ground(point);
					if (height == null || height.Value >= highest)
					{
						return(point);
					}
				}
			}
			return(null);
		}
	}
}
