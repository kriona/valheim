using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What breaks up the banks a city's farms slope back to the world's ground along, so they aren't one smooth
	/// sheet - bumps rising and dipping across each bank, which still starts and ends flat and stays between
	/// the heights it runs between, and small Plains rocks scattered over the farms' steeper banks
	/// </summary>
	internal static class CityBanks
	{
		/// <summary>
		/// What the city's seed is mixed with for the bumps' seed and the rocks' random, so they leave the layout's
		/// picks as they are
		/// </summary>
		internal const int BumpSalt = 0x2b7e1516;
		internal const int RockSalt = 0x6a09e667;

		/// <summary>
		/// The lengths of the bumps' waves, longest first, in meters, and how much of the bumps each makes up - adding
		/// up to 1
		/// </summary>
		private static readonly float[] BumpWaves = { 8f, 3f };
		private static readonly float[] BumpWeights = { 0.6f, 0.4f };

		/// <summary>
		/// How far the bumps move how far across a bank a point seems to lie, at their highest and lowest, as a share
		/// of the most they can move it and keep the bank between the heights it runs between - at most 1
		/// </summary>
		internal const float BumpShare = 1f;

		/// <summary>
		/// The rocks scattered on the farms' banks - the Plains' low rock, ready to mine like one the world grew
		/// </summary>
		internal const string RockPrefab = "Rock_4_plains";

		/// <summary>
		/// How far apart the spots a rock may go are, each moved anywhere within its square, in meters, and the chance
		/// of a rock at each
		/// </summary>
		internal const float RockSpacing = 3f;
		internal const float RockChance = 0.3f;

		/// <summary>
		/// The least a bank climbs or drops for rocks to go on it, in meters, and how far across it they go, as shares
		/// of its width from its foot at the farm - leaving out the flat ground where it starts and ends
		/// </summary>
		internal const float RockRiseLeast = 1f;
		internal const float RockFrom = 0.1f;
		internal const float RockTo = 0.85f;

		/// <summary>
		/// How far a rock stays from the moat's far side, in meters
		/// </summary>
		internal const float RockMoatClear = 3f;

		/// <summary>
		/// The chance a rock is a big one rather than a small one, and each one's size, as a share of its prefab's -
		/// a small one about ankle-high, a big one up to knee-high and nearly 2 meters across
		/// </summary>
		internal const float BigRockChance = 0.25f;
		internal const float SmallRockLeast = 0.15f;
		internal const float SmallRockMost = 0.35f;
		internal const float BigRockLeast = 0.4f;
		internal const float BigRockMost = 0.8f;

		/// <summary>
		/// How far a rock is sunk into the ground at its prefab's own size, so its downhill side doesn't stand off the
		/// slope, in meters, and the most it's tipped either way, in degrees
		/// </summary>
		internal const float RockSink = 0.3f;
		internal const float RockTilt = 15f;

		/// <summary>
		/// Gets how high the bumps rise or dip at a point - smooth noise in waves of BumpWaves meters, from -1 to 1
		/// </summary>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <param name="seed">The bumps' seed (see CityPlan.BumpSeed)</param>
		/// <returns>The bump, from -1 to 1</returns>
		internal static float Bump(Vector2 point, int seed)
		{
			float sum = 0f;
			for (int i = 0; i < BumpWaves.Length; i++)
			{
				sum += BumpWeights[i] * Noise(point / BumpWaves[i], seed + i);
			}
			return(sum);
		}

		/// <summary>
		/// Moves how far across a bank a point seems to lie by a bump - nothing at its foot or top, where the bank is
		/// flat, and most in its middle, never past either end, so the ground stays between the heights the bank runs
		/// between and still starts and ends flat
		/// </summary>
		/// <param name="past">How far across the bank the point lies, eased, from 0 at its foot to 1 at its top</param>
		/// <param name="bump">The bump there, from -1 to 1 (see Bump)</param>
		/// <returns>How far across it the point seems to lie, from 0 to 1</returns>
		internal static float Bumped(float past, float bump)
		{
			return(past + BumpShare * bump * past * (1f - past));
		}

		/// <summary>
		/// Gets smooth noise at a point - a random height at each whole meter, eased between them
		/// </summary>
		/// <param name="point">The point, in waves</param>
		/// <param name="seed">The noise's seed</param>
		/// <returns>The noise, from -1 to 1</returns>
		internal static float Noise(Vector2 point, int seed)
		{
			int x = Mathf.FloorToInt(point.x);
			int z = Mathf.FloorToInt(point.y);
			float u = Ease(point.x - x);
			float v = Ease(point.y - z);
			float south = Mathf.Lerp(Lattice(x, z, seed), Lattice(x + 1, z, seed), u);
			float north = Mathf.Lerp(Lattice(x, z + 1, seed), Lattice(x + 1, z + 1, seed), u);
			return(Mathf.Lerp(south, north, v));
		}

		/// <summary>
		/// Eases how far between two whole meters a point lies, so the noise has no creases where they meet
		/// </summary>
		/// <param name="t">How far between them, from 0 to 1</param>
		/// <returns>The eased fraction</returns>
		private static float Ease(float t)
		{
			return(t * t * (3f - 2f * t));
		}

		/// <summary>
		/// Gets the noise's random height at a whole meter, the same every time for the same seed
		/// </summary>
		/// <param name="x">The meter's x</param>
		/// <param name="z">The meter's z</param>
		/// <param name="seed">The noise's seed</param>
		/// <returns>The height, from -1 to 1</returns>
		private static float Lattice(int x, int z, int seed)
		{
			unchecked
			{
				uint hash = (uint)x * 0x8da6b343u ^ (uint)z * 0xd8163841u ^ (uint)seed * 0xcb1ab31fu;
				hash ^= hash >> 15;
				hash *= 0x2c1b3c6du;
				hash ^= hash >> 12;
				hash *= 0x297a2d39u;
				hash ^= hash >> 15;
				return((hash / (float)uint.MaxValue) * 2f - 1f);
			}
		}

		/// <summary>
		/// Adds a city's rocks to its plan - one at a spot RockSpacing apart now and then, on a farm's bank that climbs or
		/// drops at least RockRiseLeast, between RockFrom and RockTo of the way across it, clear of the moat and every
		/// farm's and landing's leveled ground, on the ground as the city leaves it
		/// </summary>
		/// <param name="plan">The city's plan, its farms laid out</param>
		/// <param name="fromLevel">The world's own height at a point in the city's coordinates, from the city's height</param>
		/// <param name="random">The rocks' random</param>
		internal static void AddRocks(CityPlan plan, System.Func<Vector2, float> fromLevel, System.Random random)
		{
			List<CityFarms.Farm> leveled = new List<CityFarms.Farm>(plan.Farms);
			leveled.AddRange(plan.Landings);
			CityLayout.Box moat = plan.Walls.Line.Grow(plan.MoatTo);
			HashSet<Vector2Int> tried = new HashSet<Vector2Int>();
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				CityLayout.Box area = farm.Box.Grow(CityPlan.FarmMargin + CityPlan.FarmBankMax);
				int west = Mathf.FloorToInt(area.Min.x / RockSpacing);
				int east = Mathf.FloorToInt(area.Max.x / RockSpacing);
				int south = Mathf.FloorToInt(area.Min.y / RockSpacing);
				int north = Mathf.FloorToInt(area.Max.y / RockSpacing);
				for (int x = west; x <= east; x++)
				{
					for (int z = south; z <= north; z++)
					{
						// Where two farms' banks meet, each spot is tried once
						if (!tried.Add(new Vector2Int(x, z)))
						{
							continue;
						}
						float roll = (float)random.NextDouble();
						Vector2 point = new Vector2((x + (float)random.NextDouble()) * RockSpacing, (z + (float)random.NextDouble()) * RockSpacing);
						bool big = (random.NextDouble() < BigRockChance);
						float size = (float)random.NextDouble();
						if (roll >= RockChance || !OnBank(plan, leveled, moat, point, fromLevel(point)))
						{
							continue;
						}
						float scale = (big ? Mathf.Lerp(BigRockLeast, BigRockMost, size) : Mathf.Lerp(SmallRockLeast, SmallRockMost, size));
						float height = plan.GroundAt(point, fromLevel(point));
						plan.Items.Add(new CityPlan.Item { Kind = CityPlan.ItemKind.Rock, Position = new Vector3(point.x, height, point.y), Rotation = Quaternion.identity, Building = -1, Prefab = RockPrefab, Scale = scale });
					}
				}
			}
		}

		/// <summary>
		/// Checks whether a point is on a farm's bank where a rock can go - on the city's ground, clear of the moat, off
		/// the roads and paths, nearest a farm rather than a landing, and between RockFrom and RockTo of the way across a
		/// bank that climbs or drops at least RockRiseLeast
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="leveled">The farms, then the landings</param>
		/// <param name="moat">The moat's far side, from the walls' line</param>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <param name="ground">How high the world made the ground there, from the city's height</param>
		/// <returns>True when a rock can go there</returns>
		internal static bool OnBank(CityPlan plan, List<CityFarms.Farm> leveled, CityLayout.Box moat, Vector2 point, float ground)
		{
			if (!plan.InSite(point) || CityPlan.DistanceOutside(moat, point) < RockMoatClear || plan.OnRoad(point) || plan.OnFarmPath(point))
			{
				return(false);
			}
			int nearest = -1;
			float distance = float.MaxValue;
			for (int i = 0; i < leveled.Count; i++)
			{
				float from = leveled[i].DistanceFrom(point, CityPlan.FarmMargin);
				if (from < distance)
				{
					nearest = i;
					distance = from;
				}
			}
			if (nearest < 0 || nearest >= plan.Farms.Count || distance <= 0f)
			{
				return(false);
			}
			float rise = ground - leveled[nearest].LevelAt(point);
			if (Mathf.Abs(rise) < RockRiseLeast)
			{
				return(false);
			}
			float across = distance / CityPlan.BankWidth(rise, CityPlan.FarmBlend, CityPlan.FarmBankMax);
			return(across >= RockFrom && across <= RockTo);
		}
	}
}
