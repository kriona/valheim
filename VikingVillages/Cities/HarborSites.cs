using System;
using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Works out where a harbor could stand - a Mistlands city over the water, joined to the sea, with a shore to connect
	/// to - from the world's plan, apart from the game so it can be tested. The vv_scanharbors command reports on it (see
	/// HarborSiteScan), and no harbor is placed yet
	/// </summary>
	/// <remarks>
	/// A harbor's ground can be raised as far as its pillars need, so deep water never turns a spot down. How deep it is
	/// only decides which spots come first (see Easier)
	/// </remarks>
	internal static class HarborSites
	{
		/// <summary>
		/// How many harbors a world has to have room for
		/// </summary>
		internal const int HarborCount = 6;

		/// <summary>
		/// How far from its middle a harbor reaches over the water unless the command says, and how far past that the
		/// middle of the ground for its buildings on land can be, in meters
		/// </summary>
		internal const float DefaultReach = 80f;
		internal const float LandBeyond = 30f;

		/// <summary>
		/// How much of a harbor should be over water, and the least that will do when the world has too few others
		/// </summary>
		internal const float WaterWanted = 0.7f;
		internal const float WaterLeast = 0.5f;

		/// <summary>
		/// How deep water has to be for a boat to sail it, in meters, and how much of a harbor has to be that deep, for its
		/// berths
		/// </summary>
		internal const float BoatDepth = TravelPlanner.SailDepth;
		internal const float BoatShare = 0.2f;

		/// <summary>
		/// How far around its middle the ground for a harbor's buildings on land reaches, how far above the water all of it
		/// stands, how much it should rise and fall at most, and the most that will do when the world has too few others,
		/// in meters
		/// </summary>
		internal const float LandRadius = 15f;
		internal const float LandAbove = 1f;
		internal const float LandRiseWanted = 6f;
		internal const float LandRiseMost = 16f;

		/// <summary>
		/// How much land the shore has to be part of, so a harbor isn't connected to a small island, in square meters, and
		/// how far apart the points it's followed over are, in meters
		/// </summary>
		internal const float MainlandArea = 100000f;
		private const float MainlandStep = 20f;

		/// <summary>
		/// How far apart the ground is read across a harbor, for a first look at the biomes around it, and across the
		/// ground for its buildings on land, in meters
		/// </summary>
		private const float SampleStep = 10f;
		private const float LookStep = 40f;
		private const float LandStep = 3f;

		/// <summary>
		/// How many of the flattest places on the shore are read closely
		/// </summary>
		private const int LandTries = 5;

		/// <summary>
		/// Gate.blueprint's size, in meters - how far out from the foot of its stairs its deck starts, how far that foot is
		/// under the deck's top, how far the deck runs on out, how far it and the pieces on it reach either side, and how
		/// far apart the ground under it is checked
		/// </summary>
		internal const float GateOut = 15f;
		internal const float GateFoot = 1f;
		internal const float GateDeck = 19f;
		internal const float GateHalfWidth = 12f;
		private const float GateStep = 6f;

		/// <summary>
		/// How little the ground past the Gate's stairs rises and falls for the search for its place to stop there, in
		/// meters, and how many ways the Gate can be turned, those a player can turn a piece to
		/// </summary>
		internal const float GateRiseWanted = 3f;
		private const int GateWays = 16;

		/// <summary>
		/// The ways to the points beside one on a grid, and how far apart the ground is read to find where it meets the
		/// water between two, in meters
		/// </summary>
		private static readonly Vector2Int[] Sides = { new Vector2Int(0, 1), new Vector2Int(0, -1), new Vector2Int(-1, 0), new Vector2Int(1, 0) };
		private const float ShoreStep = 2f;

		/// <summary>
		/// The world's plan as a harbor's spot is measured by it - the water's level, the ground's height and its biome at
		/// a point, and whether the water there boils, each by the point's x and z
		/// </summary>
		internal class World
		{
			public float Water;
			public Func<float, float, float> Height;
			public Func<float, float, Heightmap.Biome> Biome;
			public Func<float, float, bool> Boils;

			/// <summary>
			/// The squares of water known not to reach the sea (see VillageBoatSite.ReachesSea)
			/// </summary>
			public readonly HashSet<long> Landlocked = new HashSet<long>();

			/// <summary>
			/// The harbor a spot has to have room for, its boats' water in Moored, or null to only find the Gate a place
			/// </summary>
			public HarborTryLayout Harbor;

			/// <summary>
			/// The ground's height under that harbor, as the game builds it (see HarborGround), and whether its boats all
			/// have a way out to open water that runs on to the sea where it stands, turned as given
			/// </summary>
			public Func<float, float, float> Ground;
			public Func<Vector3, Quaternion, bool> Sails;
		}

		/// <summary>
		/// What was found measuring a spot for a harbor (see Measure)
		/// </summary>
		internal struct Survey
		{
			/// <summary>
			/// Where the harbor's middle would be, seen from above, and why it can't go there, or null when it can
			/// </summary>
			public Vector2 Spot;
			public string Failed;

			/// <summary>
			/// How much of it would be over water, from 0 to 1, and how deep that water is in the middle of its depths and
			/// at its deepest, in meters
			/// </summary>
			public float WaterShare;
			public float Depth;
			public float Deepest;

			/// <summary>
			/// Where the middle of the ground for its buildings on land is, seen from above, and how much that ground rises
			/// and falls, in meters
			/// </summary>
			public Vector2 Land;
			public float LandRise;

			/// <summary>
			/// Where the Gate's stairs come down on the shore and the way inland from there, seen from above, and how much
			/// the ground past them rises and falls, in meters
			/// </summary>
			public Vector2 Gate;
			public Vector2 GateInland;
			public float GateRise;

			/// <summary>
			/// With a harbor to have room for, where its middle goes and where a player stands for vv_tryharbor to build it
			/// there, seen from above
			/// </summary>
			public Vector2 Harbor;
			public Vector2 Stand;
		}

		/// <summary>
		/// Measures a spot for a harbor - its middle over water a boat can sail, no part of it in the Ashlands, the Deep
		/// North or boiling water, enough of it over water and deep enough for boats, ground on a Mistlands shore for its
		/// buildings on land, water that runs on to the sea, and a place on the shore for the Gate. The quickest checks
		/// come first
		/// </summary>
		/// <param name="spot">Where its middle would be, seen from above</param>
		/// <param name="reach">How far from its middle it reaches over the water, in meters</param>
		/// <param name="world">The world's plan</param>
		/// <returns>What was found</returns>
		internal static Survey Measure(Vector2 spot, float reach, World world)
		{
			Survey survey = new Survey { Spot = spot };
			if (world.Height(spot.x, spot.y) > world.Water - BoatDepth)
			{
				survey.Failed = "their middle on land or in water too shallow for a boat";
				return(survey);
			}
			float landReach = reach + LandBeyond;
			if (!LooksRight(spot, reach, landReach, world, out survey.Failed))
			{
				return(survey);
			}
			int side = Mathf.CeilToInt(landReach / SampleStep);
			float[,] heights = new float[side * 2 + 1, side * 2 + 1];
			List<float> depths = new List<float>();
			int points = 0;
			int sailed = 0;
			for (int i = -side; i <= side; i++)
			{
				for (int j = -side; j <= side; j++)
				{
					Vector2 offset = new Vector2(i, j) * SampleStep;
					float height = world.Height(spot.x + offset.x, spot.y + offset.y);
					heights[i + side, j + side] = height;
					if (offset.magnitude > reach)
					{
						continue;
					}
					points++;
					if (height < world.Water)
					{
						depths.Add(world.Water - height);
					}
					if (height <= world.Water - BoatDepth)
					{
						sailed++;
					}
				}
			}
			depths.Sort();
			survey.WaterShare = depths.Count / (float)points;
			survey.Depth = depths[depths.Count / 2];
			survey.Deepest = depths[depths.Count - 1];
			if (survey.WaterShare < WaterLeast)
			{
				survey.Failed = "less than " + Mathf.RoundToInt(WaterLeast * 100f) + "% of the harbor over water";
				return(survey);
			}
			if (sailed < points * BoatShare)
			{
				survey.Failed = "too little water deep enough for boats";
				return(survey);
			}
			if (!FindLand(spot, landReach, heights, side, world, out survey.Land, out survey.LandRise))
			{
				survey.Failed = "no ground on a Mistlands shore even enough to build on";
				return(survey);
			}
			if (!IsMainland(survey.Land, world))
			{
				survey.Failed = "their shore on a small island";
				return(survey);
			}
			if (!RunsToSea(new Vector3(spot.x, world.Water, spot.y), world))
			{
				survey.Failed = "their water never reaching the sea";
				return(survey);
			}
			if (!FindGate(spot, reach, heights, side, world, ref survey))
			{
				survey.Failed = ((world.Harbor != null) ? "no shore with room for the whole harbor and its boats, and flat ground past the Gate's stairs" : "no shore with flat ground past the Gate's stairs");
			}
			return(survey);
		}

		/// <summary>
		/// Checks whether a boat can sail from a point out to the sea
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="world">The world's plan</param>
		/// <returns>True when the water there is deep enough for one and runs on to the sea as deep</returns>
		internal static bool RunsToSea(Vector3 point, World world)
		{
			if (world.Height(point.x, point.z) > world.Water - BoatDepth || world.Landlocked.Contains(VillageBoatSite.FloodKey(point)))
			{
				return(false);
			}
			return(VillageBoatSite.ReachesSea(point, world.Water, world.Height, (float x, float z) => world.Biome(x, z) == Heightmap.Biome.Ocean, world.Landlocked, BoatDepth));
		}

		/// <summary>
		/// Finds a place for the Gate - its stairs coming down on a Mistlands shore that isn't a small island, the ground
		/// past them flat enough to walk (see HarborLanding), and its deck out over the water. The shore's flattest places
		/// by the harbor's own grid come first, and the search stops at one that rises and falls GateRiseWanted or less
		/// </summary>
		/// <param name="spot">The harbor's middle, seen from above</param>
		/// <param name="reach">How far from it the harbor reaches over the water</param>
		/// <param name="heights">The ground's heights on the harbor's grid</param>
		/// <param name="side">How many points the grid goes out from its middle</param>
		/// <param name="world">The world's plan</param>
		/// <param name="survey">The survey the place is noted in</param>
		/// <returns>False when there's none</returns>
		private static bool FindGate(Vector2 spot, float reach, float[,] heights, int side, World world, ref Survey survey)
		{
			List<KeyValuePair<float, Vector2>> places = new List<KeyValuePair<float, Vector2>>();
			for (int i = 1; i < side * 2; i++)
			{
				for (int j = 1; j < side * 2; j++)
				{
					Vector2 offset = new Vector2(i - side, j - side) * SampleStep;
					float height = heights[i, j];
					if (offset.magnitude > reach + LandBeyond || height < world.Water)
					{
						continue;
					}
					float steps = 0f;
					bool shore = false;
					foreach (Vector2Int way in Sides)
					{
						float beside = heights[i + way.x, j + way.y];
						steps += ((beside >= world.Water) ? Mathf.Abs(beside - height) : 0f);
						shore |= beside < world.Water;
					}
					if (height < world.Water + HarborDeck.DeckAbove)
					{
						places.Add(new KeyValuePair<float, Vector2>(steps, spot + offset));
					}
					if (!shore)
					{
						continue;
					}
					// The grid can step over the whole shore, so where it meets the water is read closely
					foreach (Vector2Int way in Sides)
					{
						if (heights[i + way.x, j + way.y] < world.Water)
						{
							places.Add(new KeyValuePair<float, Vector2>(steps, WaterLine(spot + offset, way, world)));
						}
					}
				}
			}
			places.Sort((KeyValuePair<float, Vector2> a, KeyValuePair<float, Vector2> b) => a.Key.CompareTo(b.Key));
			if (world.Harbor != null)
			{
				return(FitHarbor(spot, reach, places, world, ref survey));
			}
			survey.GateRise = float.PositiveInfinity;
			Func<Vector3, float?> ground = (Vector3 point) => world.Height(point.x, point.z);
			foreach (KeyValuePair<float, Vector2> place in places)
			{
				Vector3 foot = new Vector3(place.Value.x, 0f, place.Value.y);
				float height = world.Height(foot.x, foot.z);
				if (height >= world.Water + HarborDeck.DeckAbove)
				{
					continue;
				}
				foot.y = height;
				bool? mainland = null;
				for (int way = 0; way < GateWays; way++)
				{
					float yaw = way * VillageLayout.BuildStep * Mathf.Deg2Rad;
					Vector3 inland = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
					if (!OverWater(foot, inland, height, world))
					{
						continue;
					}
					float rise = HarborLanding.Rise(ground, foot, inland, world.Water);
					if (rise >= survey.GateRise)
					{
						continue;
					}
					mainland = mainland ?? (world.Biome(foot.x, foot.z) == Heightmap.Biome.Mistlands && IsMainland(place.Value, world));
					if (mainland == false)
					{
						break;
					}
					survey.Gate = place.Value;
					survey.GateInland = new Vector2(inland.x, inland.z);
					survey.GateRise = rise;
				}
				if (survey.GateRise <= GateRiseWanted)
				{
					break;
				}
			}
			return(!float.IsInfinity(survey.GateRise));
		}

		/// <summary>
		/// Finds a place where a whole harbor fits (see World.Harbor) - its decks and its boats over water deep enough for
		/// them, each boat with a way out, its stairs coming down on a Mistlands shore with ground flat enough to walk past
		/// them, and its middle within half the reach of the spot, so what's measured around the spot is about the harbor
		/// </summary>
		/// <param name="spot">The spot, seen from above</param>
		/// <param name="reach">How far from it the harbor is taken to reach</param>
		/// <param name="places">Places on the shore for the stairs, the flattest first</param>
		/// <param name="world">The world's plan</param>
		/// <param name="survey">The survey the place is noted in</param>
		/// <returns>False when there's none</returns>
		private static bool FitHarbor(Vector2 spot, float reach, List<KeyValuePair<float, Vector2>> places, World world, ref Survey survey)
		{
			survey.GateRise = float.PositiveInfinity;
			HarborTryLayout harbor = world.Harbor;
			Vector3? stairs = HarborSite.StairsFoot(harbor);
			if (stairs == null)
			{
				return(false);
			}
			float deck = world.Water + HarborDeck.DeckAbove;
			float around = harbor.Room().magnitude / 2f;
			Func<Vector3, float?> ground = (Vector3 point) => world.Ground(point.x, point.z);
			Vector3 center = harbor.Middle();
			List<KeyValuePair<Vector3, float>> probes = harbor.Probes(stairs.Value);
			HashSet<Vector2> tried = new HashSet<Vector2>();
			foreach (KeyValuePair<float, Vector2> place in places)
			{
				// The command that builds it is given whole meters
				Vector2 gate = new Vector2(Mathf.Round(place.Value.x), Mathf.Round(place.Value.y));
				Vector3 foot = new Vector3(gate.x, 0f, gate.y);
				float height = world.Ground(gate.x, gate.y);
				if (!tried.Add(gate) || height < world.Water || height >= deck)
				{
					continue;
				}
				bool? mainland = null;
				for (int way = 0; way < GateWays && mainland != false; way++)
				{
					float yaw = way * VillageLayout.BuildStep * Mathf.Deg2Rad;
					Vector3 inland = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
					Vector3 origin = HarborSite.OriginAt(stairs.Value, foot, inland, deck, out Quaternion turn);
					Vector3 at = origin + turn * center;
					Vector2 middle = new Vector2(at.x, at.z);
					if (Vector2.Distance(middle, spot) > reach / 2f || probes.Exists((KeyValuePair<Vector3, float> probe) => ground(origin + turn * probe.Key) >= world.Water - probe.Value) || !world.Sails(origin, turn))
					{
						continue;
					}
					float rise = HarborSite.RiseAt(harbor, stairs.Value, ground, origin, turn, world.Water, out Vector3 stand);
					if (rise >= survey.GateRise)
					{
						continue;
					}
					mainland = mainland ?? (world.Biome(gate.x, gate.y) == Heightmap.Biome.Mistlands && IsMainland(gate, world));
					if (mainland == false || !LooksRight(middle, around, around, world, out _))
					{
						continue;
					}
					survey.Gate = gate;
					survey.GateInland = new Vector2(inland.x, inland.z);
					survey.GateRise = rise;
					survey.Harbor = middle;
					survey.Stand = new Vector2(stand.x, stand.z);
				}
				if (survey.GateRise <= GateRiseWanted)
				{
					break;
				}
			}
			return(!float.IsInfinity(survey.GateRise));
		}

		/// <summary>
		/// Finds the last dry ground on the way from a point on land to the next point of the harbor's grid, in the water
		/// </summary>
		/// <param name="land">The point on land, seen from above</param>
		/// <param name="way">The way to the next point</param>
		/// <param name="world">The world's plan</param>
		/// <returns>The spot</returns>
		private static Vector2 WaterLine(Vector2 land, Vector2Int way, World world)
		{
			Vector2 dry = land;
			for (float along = ShoreStep; along < SampleStep; along += ShoreStep)
			{
				Vector2 point = land + (Vector2)way * along;
				if (world.Height(point.x, point.y) < world.Water)
				{
					break;
				}
				dry = point;
			}
			return(dry);
		}

		/// <summary>
		/// Checks whether the Gate's deck stands over the water, with the shore under its stairs lower than the deck
		/// </summary>
		/// <param name="foot">Where its stairs come down</param>
		/// <param name="inland">The way inland from there, level and 1 long</param>
		/// <param name="height">The ground's height at the foot</param>
		/// <param name="world">The world's plan</param>
		/// <returns>True when it does</returns>
		private static bool OverWater(Vector3 foot, Vector3 inland, float height, World world)
		{
			Vector3 side = new Vector3(inland.z, 0f, -inland.x);
			float deck = world.Water + HarborDeck.DeckAbove;
			// Lower ground takes more stairs to reach, which puts the deck farther out
			float edge = GateOut + Mathf.Max(0f, deck - GateFoot - height) * HarborStairs.Run / HarborStairs.Drop;
			for (float away = edge + GateDeck; away > 0f; away -= GateStep)
			{
				float highest = ((away >= edge) ? world.Water : deck);
				for (float across = -GateHalfWidth; across <= GateHalfWidth; across += GateStep)
				{
					Vector3 point = foot - inland * away + side * across;
					if (world.Height(point.x, point.z) >= highest)
					{
						return(false);
					}
				}
			}
			return(true);
		}

		/// <summary>
		/// Takes a first look at the biomes around a spot, on a coarse grid - there has to be Mistlands within reach of its
		/// buildings on land, and no Ashlands, Deep North or boiling water under the harbor
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="reach">How far from its middle the harbor reaches over the water</param>
		/// <param name="landReach">How far from its middle its buildings on land can be</param>
		/// <param name="world">The world's plan</param>
		/// <param name="failed">Set to why the spot won't do, or null when it might</param>
		/// <returns>True when it might do</returns>
		private static bool LooksRight(Vector2 spot, float reach, float landReach, World world, out string failed)
		{
			bool mistlands = false;
			int side = Mathf.CeilToInt(landReach / LookStep);
			for (int i = -side; i <= side; i++)
			{
				for (int j = -side; j <= side; j++)
				{
					Vector2 offset = Vector2.ClampMagnitude(new Vector2(i, j) * LookStep, landReach);
					Vector2 point = spot + offset;
					Heightmap.Biome biome = world.Biome(point.x, point.y);
					mistlands |= (biome == Heightmap.Biome.Mistlands);
					if (offset.magnitude <= reach && (biome == Heightmap.Biome.AshLands || biome == Heightmap.Biome.DeepNorth || world.Boils(point.x, point.y)))
					{
						failed = "the Ashlands, the Deep North or boiling water under the harbor";
						return(false);
					}
				}
			}
			failed = (mistlands ? null : "no Mistlands near enough");
			return(mistlands);
		}

		/// <summary>
		/// Finds the most even ground for a harbor's buildings on land - within reach of its middle, in the Mistlands, all
		/// of it above the water. The flattest places by the harbor's own grid are read closely, and the best of them kept
		/// </summary>
		/// <param name="spot">The harbor's middle, seen from above</param>
		/// <param name="landReach">How far from it the ground's middle can be</param>
		/// <param name="heights">The ground's heights on the harbor's grid</param>
		/// <param name="side">How many points the grid goes out from its middle</param>
		/// <param name="world">The world's plan</param>
		/// <param name="land">Set to the ground's middle, seen from above</param>
		/// <param name="rise">Set to how much it rises and falls, in meters</param>
		/// <returns>False when none rises and falls LandRiseMost or less</returns>
		private static bool FindLand(Vector2 spot, float landReach, float[,] heights, int side, World world, out Vector2 land, out float rise)
		{
			land = Vector2.zero;
			rise = float.PositiveInfinity;
			List<KeyValuePair<float, Vector2>> places = new List<KeyValuePair<float, Vector2>>();
			for (int i = 1; i < side * 2; i++)
			{
				for (int j = 1; j < side * 2; j++)
				{
					Vector2 offset = new Vector2(i - side, j - side) * SampleStep;
					if (offset.magnitude > landReach)
					{
						continue;
					}
					float low = float.PositiveInfinity;
					float high = float.NegativeInfinity;
					for (int di = -1; di <= 1; di++)
					{
						for (int dj = -1; dj <= 1; dj++)
						{
							low = Mathf.Min(low, heights[i + di, j + dj]);
							high = Mathf.Max(high, heights[i + di, j + dj]);
						}
					}
					if (low >= world.Water + LandAbove && high - low <= LandRiseMost)
					{
						places.Add(new KeyValuePair<float, Vector2>(high - low, spot + offset));
					}
				}
			}
			places.Sort((KeyValuePair<float, Vector2> a, KeyValuePair<float, Vector2> b) => a.Key.CompareTo(b.Key));
			int tried = 0;
			foreach (KeyValuePair<float, Vector2> place in places)
			{
				if (tried >= LandTries)
				{
					break;
				}
				if (world.Biome(place.Value.x, place.Value.y) != Heightmap.Biome.Mistlands)
				{
					continue;
				}
				tried++;
				float found = RiseAt(place.Value, world);
				if (found < rise)
				{
					rise = found;
					land = place.Value;
				}
			}
			return(rise <= LandRiseMost);
		}

		/// <summary>
		/// Works out how much the ground within LandRadius of a place rises and falls
		/// </summary>
		/// <param name="place">The place, seen from above</param>
		/// <param name="world">The world's plan</param>
		/// <returns>How much, in meters, infinite when any of it isn't LandAbove over the water</returns>
		private static float RiseAt(Vector2 place, World world)
		{
			float low = float.PositiveInfinity;
			float high = float.NegativeInfinity;
			for (float x = -LandRadius; x <= LandRadius; x += LandStep)
			{
				for (float z = -LandRadius; z <= LandRadius; z += LandStep)
				{
					if (x * x + z * z > LandRadius * LandRadius)
					{
						continue;
					}
					float height = world.Height(place.x + x, place.y + z);
					low = Mathf.Min(low, height);
					high = Mathf.Max(high, height);
				}
			}
			return((low >= world.Water + LandAbove) ? high - low : float.PositiveInfinity);
		}

		/// <summary>
		/// Checks whether a place on the shore is part of a stretch of land at least MainlandArea large, following the land
		/// out from it
		/// </summary>
		/// <param name="place">The place, seen from above</param>
		/// <param name="world">The world's plan</param>
		/// <returns>True when it is</returns>
		private static bool IsMainland(Vector2 place, World world)
		{
			int needed = Mathf.CeilToInt(MainlandArea / (MainlandStep * MainlandStep));
			HashSet<Vector2Int> seen = new HashSet<Vector2Int> { Vector2Int.zero };
			Queue<Vector2Int> open = new Queue<Vector2Int>();
			open.Enqueue(Vector2Int.zero);
			while (open.Count > 0 && seen.Count < needed)
			{
				Vector2Int cell = open.Dequeue();
				foreach (Vector2Int way in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
				{
					Vector2Int next = cell + way;
					if (!seen.Contains(next) && world.Height(place.x + next.x * MainlandStep, place.y + next.y * MainlandStep) >= world.Water)
					{
						seen.Add(next);
						open.Enqueue(next);
					}
				}
			}
			return(seen.Count >= needed);
		}

		/// <summary>
		/// Orders two spots the easiest to build on first - by how deep their water is and how much their ground on land
		/// rises and falls, together
		/// </summary>
		/// <param name="a">What was found at one</param>
		/// <param name="b">What was found at the other</param>
		/// <returns>Less than 0 when the first comes first</returns>
		internal static int Easier(Survey a, Survey b)
		{
			return((a.Depth + a.LandRise).CompareTo(b.Depth + b.LandRise));
		}

		/// <summary>
		/// Lists the steps of spots a world's harbors are picked from, the best first, each taken only once the ones before
		/// it have no more room - those with as much water and as even a shore as wanted, CitySites.CityGap apart; then any
		/// that will do, as far apart; then those CitySites.NearCityGap apart; and last CitySites.LeastCityGap apart
		/// </summary>
		/// <param name="found">What was found at each spot that will do</param>
		/// <returns>The steps</returns>
		internal static List<CitySites.Tier> TiersOf(List<Survey> found)
		{
			List<Survey> sorted = new List<Survey>(found);
			sorted.Sort(Easier);
			List<Vector2> any = sorted.ConvertAll((Survey survey) => survey.Spot);
			List<Vector2> best = sorted.FindAll((Survey survey) => survey.WaterShare >= WaterWanted && survey.LandRise <= LandRiseWanted && survey.GateRise <= GateRiseWanted).ConvertAll((Survey survey) => survey.Spot);
			return(new List<CitySites.Tier>
			{
				new CitySites.Tier { Name = "a good spot", Spots = best, Gap = CitySites.CityGap },
				new CitySites.Tier { Name = "less water or a rougher shore than wanted", Spots = any, Gap = CitySites.CityGap },
				new CitySites.Tier { Name = "nearer another city than wanted", Spots = any, Gap = CitySites.NearCityGap },
				new CitySites.Tier { Name = "close by another city", Spots = any, Gap = CitySites.LeastCityGap }
			});
		}
	}
}
