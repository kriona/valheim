using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Finds where a harbor layout with stairs down to land (see HarborTryLayout.Shore) can stand on a shore near a
	/// player - its stairs coming down on dry ground flat enough to walk on from and its decks over the water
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
		/// The most places that fit a layout whose boats' ways out are looked for before giving up, since that takes much
		/// longer than the rest
		/// </summary>
		private const int MostSailed = 5;

		/// <summary>
		/// How far inland from the stairs a player stands clear of the layout, in meters
		/// </summary>
		private const float StandBeyond = 5f;

		/// <summary>
		/// A place to try
		/// </summary>
		private struct Spot
		{
			public Vector3 Origin;
			public Quaternion Turn;
			public float Cost;

			/// <summary>
			/// How much the ground inland from the stairs rises and falls, in whole meters
			/// </summary>
			public int Rise;
		}

		/// <summary>
		/// Finds the spot near the player where a layout's stairs come down on land and its decks stand over the water with
		/// the flattest ground inland from the stairs (see HarborLanding). Among those as flat to the meter, it's the
		/// nearest, rather one that heads out the way the player faces
		/// </summary>
		/// <param name="layout">The layout</param>
		/// <param name="ground">Gives the ground's height at a spot in the world, or null where it hasn't loaded</param>
		/// <param name="solid">Gives the height of the ground or of what stands on it that can't be cleared away (see
		/// HarborRocks), or null where it hasn't loaded</param>
		/// <param name="taken">What's in the way, like pieces already built</param>
		/// <param name="player">Where the player stands</param>
		/// <param name="facing">The way they face, level and 1 long</param>
		/// <param name="water">The sea's level</param>
		/// <param name="deck">How high the decks' tops go</param>
		/// <param name="origin">Where the layout goes</param>
		/// <param name="turn">How it's turned</param>
		/// <param name="sails">Whether the boats of a layout standing there, turned that way, all have a way out to open
		/// water, or null to leave that out</param>
		/// <returns>False when it has no stairs, or fits nowhere near the player with ground flat enough to walk past them</returns>
		internal static bool OnShore(HarborTryLayout layout, System.Func<Vector3, float?> ground, System.Func<Vector3, float?> solid, List<Vector3> taken, Vector3 player, Vector3 facing, float water, float deck, out Vector3 origin, out Quaternion turn, System.Func<Vector3, Quaternion, bool> sails = null)
		{
			origin = Vector3.zero;
			turn = Quaternion.identity;
			Vector3? stairs = StairsFoot(layout);
			if (stairs == null)
			{
				return(false);
			}
			Vector3 foot = stairs.Value;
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
			List<Spot> spots = new List<Spot>();
			foreach (Spot spot in Spots(foot, rough, player, facing, water, deck))
			{
				if (!Fits(layout, rough, taken, spot, water, out List<VillageBlueprints.Part> added))
				{
					continue;
				}
				float rise = Landing(ground, spot, foot, added, water);
				if (!float.IsInfinity(rise))
				{
					Spot flat = spot;
					flat.Rise = Mathf.CeilToInt(rise);
					spots.Add(flat);
				}
			}
			spots.Sort((Spot first, Spot second) => ((first.Rise != second.Rise) ? first.Rise.CompareTo(second.Rise) : first.Cost.CompareTo(second.Cost)));
			int sailed = 0;
			foreach (Spot spot in spots)
			{
				if (!Fits(layout, ground, taken, spot, water, out _) || !Fits(layout, solid, taken, spot, water, out List<VillageBlueprints.Part> added) || float.IsInfinity(Landing(solid, spot, foot, added, water)))
				{
					continue;
				}
				if (sails == null || sails(spot.Origin, spot.Turn))
				{
					origin = spot.Origin;
					turn = spot.Turn;
					return(true);
				}
				sailed++;
				if (sailed >= MostSailed)
				{
					break;
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds where the first stairs added to a layout go, in the middle of the row of them
		/// </summary>
		/// <param name="layout">The layout</param>
		/// <returns>The spot in the layout, or null when it has no stairs down to land</returns>
		internal static Vector3? StairsFoot(HarborTryLayout layout)
		{
			List<HarborStairs> stairs = HarborStairs.Find(layout.Parts);
			if (stairs.Count == 0)
			{
				return(null);
			}
			Vector3 foot = Vector3.zero;
			foreach (HarborStairs stair in stairs)
			{
				foot += stair.Next / stairs.Count;
			}
			return(foot);
		}

		/// <summary>
		/// Works out where a layout stands with its stairs coming down at a point
		/// </summary>
		/// <param name="foot">Where its stairs come down in the layout (see StairsFoot)</param>
		/// <param name="point">The point</param>
		/// <param name="inland">The way the stairs come down, level and 1 long</param>
		/// <param name="deck">How high the decks' tops go</param>
		/// <param name="turn">Set to how it's turned</param>
		/// <returns>Where it stands</returns>
		internal static Vector3 OriginAt(Vector3 foot, Vector3 point, Vector3 inland, float deck, out Quaternion turn)
		{
			turn = HarborTryLayout.Turn(Vector3.forward, inland);
			Vector3 origin = point - turn * foot;
			origin.y = deck;
			return(origin);
		}

		/// <summary>
		/// Works out how much the ground inland from a layout's stairs rises and falls, where the layout stands
		/// </summary>
		/// <param name="layout">The layout</param>
		/// <param name="foot">Where its stairs come down in it (see StairsFoot)</param>
		/// <param name="ground">Gives the ground's height at a spot in the world</param>
		/// <param name="origin">Where the layout stands</param>
		/// <param name="turn">How it's turned</param>
		/// <param name="water">The sea's level</param>
		/// <param name="stand">Set to a spot for the player clear of it, from which OnShore tries this very place - whole
		/// SpotSteps from where the stairs come down</param>
		/// <returns>How much, in meters, infinite when the layout doesn't fit there or the ground can't be walked</returns>
		internal static float RiseAt(HarborTryLayout layout, Vector3 foot, System.Func<Vector3, float?> ground, Vector3 origin, Quaternion turn, float water, out Vector3 stand)
		{
			stand = Vector3.zero;
			Spot spot = new Spot { Origin = origin, Turn = turn };
			if (!Fits(layout, ground, new List<Vector3>(), spot, water, out List<VillageBlueprints.Part> added))
			{
				return(float.PositiveInfinity);
			}
			Vector3 away = turn * Vector3.forward * (End(foot, added).z - foot.z + StandBeyond);
			stand = origin + turn * foot + new Vector3(Mathf.Round(away.x / SpotStep), 0f, Mathf.Round(away.z / SpotStep)) * SpotStep;
			return(Landing(ground, spot, foot, added, water));
		}

		/// <summary>
		/// Works out how much the ground inland from the foot of a layout's stairs rises and falls
		/// </summary>
		/// <param name="ground">Gives the height at a spot in the world, or null where it hasn't loaded</param>
		/// <param name="spot">Where the layout stands</param>
		/// <param name="next">Where the first stair added to it goes, in the middle of the row of them</param>
		/// <param name="added">The stairs and pillars that carry its stairs on down, along the layout's z</param>
		/// <param name="water">The sea's level</param>
		/// <returns>How much, in meters, infinite when it can't be walked (see HarborLanding)</returns>
		private static float Landing(System.Func<Vector3, float?> ground, Spot spot, Vector3 next, List<VillageBlueprints.Part> added, float water)
		{
			return(HarborLanding.Rise(ground, spot.Origin + spot.Turn * End(next, added), spot.Turn * Vector3.forward, water - FootUnder));
		}

		/// <summary>
		/// Finds the foot of the last of a layout's stairs, once they're carried on down
		/// </summary>
		/// <param name="next">Where the first stair added to it goes, in the middle of the row of them</param>
		/// <param name="added">The stairs and pillars added, along the layout's z</param>
		/// <returns>The spot in the layout</returns>
		private static Vector3 End(Vector3 next, List<VillageBlueprints.Part> added)
		{
			Vector3 end = next + new Vector3(0f, HarborStairs.Drop, -HarborStairs.HalfRun);
			foreach (VillageBlueprints.Part part in added)
			{
				if (!HarborTryLayout.IsPillar(part) && part.Position.z + HarborStairs.HalfRun > end.z)
				{
					end.y = part.Position.y;
					end.z = part.Position.z + HarborStairs.HalfRun;
				}
			}
			return(end);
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
						Vector3 origin = OriginAt(foot, point, inland, deck, out Quaternion turn);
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
		/// <param name="added">The stairs and pillars that carry its stairs on down into the ground there</param>
		/// <returns>True when its stairs reach dry ground, its decks are over the water, the water is deep enough for its
		/// boats, the shore under its landing is lower than the deck and nothing is in the way</returns>
		private static bool Fits(HarborTryLayout layout, System.Func<Vector3, float?> ground, List<Vector3> taken, Spot spot, float water, out List<VillageBlueprints.Part> added)
		{
			added = null;
			Vector3 origin = spot.Origin;
			Quaternion turn = spot.Turn;
			if (layout.InWater.Exists((HarborTryLayout.Box box) => TooHigh(ground, origin, turn, box.Min, box.Max, water) != null) || layout.OnLand.Exists((HarborTryLayout.Box box) => TooHigh(ground, origin, turn, box.Min, box.Max, origin.y) != null) || layout.Moored.Exists((HarborTryLayout.Hull hull) => TooHigh(ground, origin, turn, hull.Min, hull.Max, water - hull.Draft) != null))
			{
				return(false);
			}
			if (layout.StairsDown((Vector3 point) => ground(origin + turn * point) - origin.y, out List<VillageBlueprints.Part> carried) != null)
			{
				return(false);
			}
			added = carried;
			if (carried.Exists((VillageBlueprints.Part part) => !HarborTryLayout.IsPillar(part) && origin.y + part.Position.y < water - FootUnder))
			{
				return(false);
			}
			Vector3 half = new Vector3(HarborStairs.HalfWidth, 0f, HarborStairs.HalfWidth);
			return(!taken.Exists((Vector3 point) => HarborTryLayout.Covers(point, origin, turn, layout.Min, layout.Max) || carried.Exists((VillageBlueprints.Part part) => HarborTryLayout.Covers(point, origin, turn, part.Position - half, part.Position + half))));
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
