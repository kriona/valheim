using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules a farm added to the world is placed by in each biome (see VillageSites), beyond the game's own for a
	/// farm - how far above the water its middle can stand, how uneven its ground can be when no spot is as even as the
	/// game puts a farm on, and whether it keeps to the part of its biome the game puts a farm in - and how many a biome
	/// still needs
	/// </summary>
	internal static class VillageSiteRules
	{
		/// <summary>
		/// One biome's rules - an altitude of NaN keeps the farm location's own
		/// </summary>
		internal struct Rules
		{
			/// <summary>
			/// How far above the water the farm's middle stands at the least and the most, in meters
			/// </summary>
			public float MinAltitude;
			public float MaxAltitude;

			/// <summary>
			/// The most the ground can rise and fall across a spot fallen back on, in meters
			/// </summary>
			public float LooseDelta;

			/// <summary>
			/// Whether the farm keeps to the part of its biome the game puts a farm in, its middle or its edge
			/// </summary>
			public bool BiomeArea;
		}

		/// <summary>
		/// The biomes the world gets villages added in, easiest first
		/// </summary>
		internal static readonly Heightmap.Biome[] Biomes = { Heightmap.Biome.Meadows, Heightmap.Biome.BlackForest, Heightmap.Biome.Swamp, Heightmap.Biome.Mountain, Heightmap.Biome.Plains };

		/// <summary>
		/// How far below the water a Swamp farm's middle can stand, in meters - its ground is raised out of the water as
		/// its village is laid out
		/// </summary>
		internal const float SwampMinAltitude = -1f;

		/// <summary>
		/// The most the ground can rise and fall across a Mountains farm fallen back on, in meters, which takes in the
		/// flatter parts of the mountains
		/// </summary>
		internal const float MountainsLooseDelta = 10f;

		/// <summary>
		/// The most the ground can rise and fall across a farm of any other biome fallen back on, in meters - the same as
		/// for the village a portal leads to
		/// </summary>
		internal const float LooseDelta = VillagePortalSites.LooseTerrainDelta;

		/// <summary>
		/// How far a village keeps from the Mistlands, from its fence at its widest, and how far apart the ground around
		/// it is looked at for them, in meters
		/// </summary>
		internal const float MistlandsGap = 100f;
		private const float MistlandsStep = 10f;

		/// <summary>
		/// How near the world's start the first Meadows village can stand, in meters, and how far out each ring around
		/// the start reaches that it's looked for in, one after another - so new players find a village easily
		/// </summary>
		internal const float FirstLeast = 250f;
		internal static readonly float[] FirstRings = { 500f, 1000f, 1500f };

		/// <summary>
		/// How far the first Meadows village keeps from every other farm, in meters - less than the others do, since the
		/// game's abandoned farms within FarmGap of each other would take up most of the ground around the start
		/// </summary>
		internal const float FirstFarmGap = 200f;

		/// <summary>
		/// How far apart the ground between the start and the first village is looked at, how deep the water can be to be
		/// waded, and how wide a stretch of deeper water can be, in meters
		/// </summary>
		private const float WalkStep = 10f;
		private const float WadeDepth = 1f;
		private const float WidestWater = 30f;

		/// <summary>
		/// Gets the ring around the world's start a spot is in (see FirstRings)
		/// </summary>
		/// <param name="distance">How far the spot is from the start, in meters</param>
		/// <returns>The ring's index, or -1 when it's too near the start or past the last ring</returns>
		internal static int FirstRing(float distance)
		{
			return((distance < FirstLeast) ? -1 : System.Array.FindIndex(FirstRings, (float reach) => distance <= reach));
		}

		/// <summary>
		/// Checks whether a player can walk in a line from one spot to another, with no water on the way that's wider
		/// than a short swim
		/// </summary>
		/// <param name="from">Where they start</param>
		/// <param name="to">Where they're going</param>
		/// <param name="altitude">The ground's height above the water at a point, by its x and z, in meters</param>
		/// <returns>True when they can</returns>
		internal static bool CanWalk(Vector2 from, Vector2 to, System.Func<float, float, float> altitude)
		{
			int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from, to) / WalkStep));
			float step = Vector2.Distance(from, to) / steps;
			float water = 0f;
			for (int i = 0; i <= steps; i++)
			{
				Vector2 point = Vector2.Lerp(from, to, (float)i / steps);
				water = ((altitude(point.x, point.y) < -WadeDepth) ? water + step : 0f);
				if (water > WidestWater)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a village's farm at a spot would stand too near the Mistlands (see MistlandsGap)
		/// </summary>
		/// <param name="spot">Where the farm would stand</param>
		/// <returns>True when it would</returns>
		internal static bool NearMistlands(Vector3 spot)
		{
			return(IsWithin(spot.x, spot.z, VillageFarmhouses.FenceRadiusGrown + MistlandsGap, (float x, float z) => WorldGenerator.instance.GetBiome(x, z) == Heightmap.Biome.Mistlands));
		}

		/// <summary>
		/// Checks whether any point within a distance of a spot is of a kind, looking every MistlandsStep
		/// </summary>
		/// <param name="x">The spot's x</param>
		/// <param name="z">The spot's z</param>
		/// <param name="reach">The distance, in meters</param>
		/// <param name="matches">Whether a point, by its x and z, is of the kind</param>
		/// <returns>True when one is</returns>
		internal static bool IsWithin(float x, float z, float reach, System.Func<float, float, bool> matches)
		{
			int side = Mathf.CeilToInt(reach / MistlandsStep);
			for (int i = -side; i <= side; i++)
			{
				for (int j = -side; j <= side; j++)
				{
					Vector2 offset = Vector2.ClampMagnitude(new Vector2(i, j) * MistlandsStep, reach);
					if (matches(x + offset.x, z + offset.y))
					{
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Gets the rules a farm added to a biome is placed by - a Swamp farm's middle can stand just under the water, and
		/// a Mountains farm stands at any height, anywhere in its biome, on ground more uneven than any other's
		/// </summary>
		/// <param name="biome">The biome</param>
		/// <returns>The rules</returns>
		internal static Rules For(Heightmap.Biome biome)
		{
			Rules rules = new Rules { MinAltitude = float.NaN, MaxAltitude = float.NaN, LooseDelta = LooseDelta, BiomeArea = true };
			if (biome == Heightmap.Biome.Swamp)
			{
				rules.MinAltitude = SwampMinAltitude;
			}
			else if (biome == Heightmap.Biome.Mountain)
			{
				rules.MaxAltitude = float.PositiveInfinity;
				rules.LooseDelta = MountainsLooseDelta;
				rules.BiomeArea = false;
			}
			return(rules);
		}

		/// <summary>
		/// Gets an altitude rule's value, or the farm location's own when the rule keeps it
		/// </summary>
		/// <param name="rule">The rule's altitude, or NaN</param>
		/// <param name="own">The farm location's own altitude</param>
		/// <returns>The altitude, in meters</returns>
		internal static float Altitude(float rule, float own)
		{
			return(float.IsNaN(rule) ? own : rule);
		}

		/// <summary>
		/// Works out how many farms a biome still needs to have as many villages as its setting asks for
		/// </summary>
		/// <param name="wanted">How many villages the setting asks for</param>
		/// <param name="have">How many farms the world plans whose villages are of the biome</param>
		/// <returns>How many more it needs, or 0 when it has enough</returns>
		internal static int Needed(int wanted, int have)
		{
			return(Mathf.Max(0, wanted - have));
		}

		/// <summary>
		/// Checks whether a spot is at least a distance from every one of some places, like the cities or the other farms
		/// </summary>
		/// <param name="spot">The spot, seen from above</param>
		/// <param name="places">Where the places stand, seen from above</param>
		/// <param name="gap">How far it keeps from them, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool FarFrom(Vector2 spot, IList<Vector2> places, float gap)
		{
			foreach (Vector2 place in places)
			{
				if (Vector2.Distance(place, spot) < gap)
				{
					return(false);
				}
			}
			return(true);
		}
	}
}
