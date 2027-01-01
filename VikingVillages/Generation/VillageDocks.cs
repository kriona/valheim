using System;
using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The dock a generated village builds out to its moored boat - a walkway two floors wide, DeckAbove over the sea,
	/// running straight from the shore out beside the boat, on poles stacked down to the ground under it, built of its
	/// biome's floors and poles (see MaterialsOf). It's planned with the village's paths, which lay a path to where it
	/// meets the land, and built with the boat once the water's zones have loaded (see VillageShoreBoat)
	/// </summary>
	/// <remarks>
	/// The dock runs along the boat's side, Gap from its hull, from level with its bow back to the first ground high
	/// enough to step onto from the deck - tried in Headings ways toward the shore and on either side of the boat, the
	/// shortest dock that's nearest the village winning. A stair goes down from it to the ground. At its end over the
	/// water a foot of floors sticks out from the side away from its boat, making an L, with stairs going down from the
	/// foot into the water back toward the shore, for anyone swimming to climb out by, and a torch stands at its end.
	/// That side is the one farther from the shore, unless the dock would be over StairSideWorth longer. Its pieces
	/// are the village's own, noted among its pieces so its vikings build them back, which also takes the dock into the
	/// ground the village reaches over (see Village.Zones)
	/// </remarks>
	internal static class VillageDocks
	{
		/// <summary>
		/// On a farm's generator, its dock as planned with its paths (see Write)
		/// </summary>
		private static readonly int LandingKey = "kriona.VikingVillages.villageDockLanding".GetStableHashCode();
		private static readonly int OutKey = "kriona.VikingVillages.villageDockOut".GetStableHashCode();
		private static readonly int SideKey = "kriona.VikingVillages.villageDockSide".GetStableHashCode();
		private static readonly int LengthKey = "kriona.VikingVillages.villageDockLength".GetStableHashCode();
		private static readonly int BerthAlongKey = "kriona.VikingVillages.villageDockBerthAlong".GetStableHashCode();
		private static readonly int OtherSideKey = "kriona.VikingVillages.villageDockOtherSide".GetStableHashCode();
		private static readonly int BoatKey = "kriona.VikingVillages.villageDockBoat".GetStableHashCode();

		/// <summary>
		/// How wide each floor is, how wide the dock is - two floors - and how high its deck stands over the sea, in
		/// meters
		/// </summary>
		internal const float FloorSize = 2f;
		internal const float Width = 4f;
		internal const float DeckAbove = 1f;

		/// <summary>
		/// How far below the deck the ground where the dock meets the land can be, and how far above it, so it's a step
		/// rather than a drop or a climb, in meters
		/// </summary>
		internal const float StepDown = 0.5f;
		internal const float StepUp = 1f;

		/// <summary>
		/// How far the boat's hull lies from the dock's side, and how long the dock can be, in meters
		/// </summary>
		internal const float Gap = 1f;
		internal const float LengthMax = 40f;

		/// <summary>
		/// How far below the deck the ground under a pole can be, and how far the lowest pole of each stack reaches into
		/// the ground so it stands on it, in meters
		/// </summary>
		internal const float PoleDepthMax = 16f;
		internal const float Sink = 0.3f;

		/// <summary>
		/// How many ways toward the shore are tried, how far apart the ground is read along each, and how far past the
		/// village's edge the dock can meet the land, in meters
		/// </summary>
		internal const int Headings = 32;
		internal const float SampleStep = 0.5f;
		internal const float LandingReach = 40f;

		/// <summary>
		/// How far a boat's hull can lie from the dock's side for it to be at the dock, and how far in from the side a
		/// viking jumps on board from, in meters
		/// </summary>
		internal const float BerthReach = 6f;
		internal const float JumpInset = 0.6f;

		/// <summary>
		/// How far a stair runs and how far it drops, in meters
		/// </summary>
		internal const float StairRun = 2f;
		internal const float StairDrop = 1f;

		/// <summary>
		/// How far the foot of the dock's L sticks out from its side at its end - one floor - and how many stairs go
		/// down from it one after the other, to 2 meters under the sea, deeper than a viking's feet hang as it swims
		/// </summary>
		internal const float FootWidth = 2f;
		internal const int WaterStairs = 3;

		/// <summary>
		/// How much longer a dock can be, in meters, to have its water stairs on the side farther from the shore, and how
		/// far off that side the shore is looked for, and how often, in meters
		/// </summary>
		internal const float StairSideWorth = 10f;
		internal const float ShoreLook = 60f;
		internal const float ShoreStep = 2f;

		/// <summary>
		/// How far in from the dock's end its torch stands, and how far to its boat's side of the dock's middle, so it
		/// stands on one floor rather than where two meet, in meters
		/// </summary>
		internal const float TorchInset = 0.3f;
		internal const float TorchAcross = 0.3f;

		/// <summary>
		/// The pieces a dock of a biome is built from - its floor, its long and short poles, stacked long first, and its
		/// stair, with how wide that is, in meters
		/// </summary>
		internal struct Materials
		{
			public string Floor;
			public string LongPole;
			public string ShortPole;
			public string Stair;
			public float StairWidth;
		}

		/// <summary>
		/// A dock - where it meets the land, which way it runs out and which side its boat lies on, how long it is, how
		/// far along it the boat lies and the boat it was planned for
		/// </summary>
		internal class Plan
		{
			/// <summary>
			/// The middle of its end on the land, at the deck's height
			/// </summary>
			public Vector3 Landing;

			/// <summary>
			/// Which way it runs from the land out over the water, flat
			/// </summary>
			public Vector3 Out;

			/// <summary>
			/// Which side of it its boat lies on, flat and square to Out
			/// </summary>
			public Vector3 Side;

			/// <summary>
			/// How long it is, a whole number of floors, in meters
			/// </summary>
			public float Length;

			/// <summary>
			/// How far out along it the boat's middle lies, in meters
			/// </summary>
			public float BerthAlong;

			/// <summary>
			/// Whether a boat like its own has room on its other side too, past the foot at its end
			/// </summary>
			public bool OtherSide;

			/// <summary>
			/// The prefab of the boat it was planned for
			/// </summary>
			public string Boat;

			/// <summary>
			/// Gets a point on the dock, at the deck's height
			/// </summary>
			/// <param name="along">How far out from the land, in meters</param>
			/// <param name="across">How far from its middle toward its boat's side, in meters</param>
			/// <returns>The point</returns>
			public Vector3 Point(float along, float across)
			{
				return(Landing + Out * along + Side * across);
			}

			/// <summary>
			/// Gets where a boat lies at the dock - beside it, its middle BerthAlong out, Gap from the dock's side, or on
			/// its other side, its middle level with the foot at the dock's end, Gap from the foot
			/// </summary>
			/// <param name="halfBeam">How far the boat reaches from its middle to either side, in meters</param>
			/// <param name="other">True for the dock's other side</param>
			/// <returns>The boat's middle, at the deck's height</returns>
			public Vector3 Berth(float halfBeam, bool other)
			{
				if (other)
				{
					return(Point(Length - FloorSize / 2f, -(FootWidth + BerthOffset(halfBeam))));
				}
				return(Point(BerthAlong, BerthOffset(halfBeam)));
			}

			/// <summary>
			/// Gets the deck's height
			/// </summary>
			/// <returns>The height</returns>
			public float Deck()
			{
				return(Landing.y);
			}
		}

		/// <summary>
		/// A dock's plan the paths of a farm found, while its paths wait for the ground around it to load, by the farm -
		/// null for a farm with no dock - so it's only looked for once
		/// </summary>
		private static readonly Dictionary<Vector3, Plan> prepared = new Dictionary<Vector3, Plan>();

		/// <summary>
		/// Gets what a village's dock is built from, by its biome - none in the Mountains, which has no boat (see
		/// VillageShoreBoat.GetsBoat)
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <param name="materials">Set to its floor, poles and stair</param>
		/// <returns>False when a village of the biome has no dock</returns>
		internal static bool MaterialsOf(int biome, out Materials materials)
		{
			materials = new Materials { Floor = "wood_floor", Stair = "wood_stair", StairWidth = 2f };
			switch (biome)
			{
				case ResourceBook.Meadows:
					materials.LongPole = "wood_pole2";
					materials.ShortPole = "wood_pole";
					return(true);
				case ResourceBook.BlackForest:
				case ResourceBook.Swamp:
					materials.LongPole = "wood_pole_log_4";
					materials.ShortPole = "wood_pole_log";
					return(true);
				case ResourceBook.Plains:
				case ResourceBook.Mistlands:
					materials.LongPole = "darkwood_pole4";
					materials.ShortPole = "darkwood_pole";
					return(true);
				case ResourceBook.AshLands:
					materials.Floor = "ashwood_floor_2x2";
					materials.Stair = "ashwood_stair";
					materials.StairWidth = 1f;
					materials.LongPole = "ashwood_pole_2m";
					materials.ShortPole = "ashwood_pole_1m";
					return(true);
				case ResourceBook.DeepNorth:
					materials.LongPole = "stave_pole_4m";
					materials.ShortPole = "stave_pole_2m";
					return(true);
				default:
					return(false);
			}
		}

		/// <summary>
		/// Works out how far from a dock's middle its boat's middle lies - half the dock, Gap and half the boat
		/// </summary>
		/// <param name="halfBeam">How far the boat reaches from its middle to either side, in meters</param>
		/// <returns>How far, in meters</returns>
		internal static float BerthOffset(float halfBeam)
		{
			return(Width / 2f + Gap + halfBeam);
		}

		/// <summary>
		/// The dock found out to a boat at the last spot looked at (see FindSteps), or null
		/// </summary>
		internal class Fitting
		{
			public Plan Plan;
		}

		/// <summary>
		/// Finds a dock out to a boat moored at a spot (see the class's remarks), a way toward the shore each step
		/// </summary>
		/// <param name="spot">Where the boat's middle lies, on the water</param>
		/// <param name="halfBeam">How far the boat reaches from its middle to either side, in meters</param>
		/// <param name="halfLength">How far it reaches from its middle to its bow, in meters</param>
		/// <param name="water">The sea's level</param>
		/// <param name="height">The ground's height at a point, by its x and z</param>
		/// <param name="outside">How far past the village's edge a point is, 0 inside it</param>
		/// <param name="berthHasRoom">Whether a boat like this one has deep water enough all around a spot</param>
		/// <param name="fitting">Set to the dock, or null</param>
		/// <returns>The steps (see VillageBoatSite.Run), finding nothing when no dock reaches the boat</returns>
		internal static IEnumerator<bool> FindSteps(Vector3 spot, float halfBeam, float halfLength, float water, Func<float, float, float> height, Func<Vector3, float> outside, Func<Vector3, bool> berthHasRoom, Fitting fitting)
		{
			fitting.Plan = null;
			Plan plan = null;
			float best = float.MaxValue;
			for (int h = 0; h < Headings; h++)
			{
				float angle = h * Mathf.PI * 2f / Headings;
				Vector3 shoreward = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
				Vector3 across = new Vector3(shoreward.z, 0f, -shoreward.x);
				for (int sign = -1; sign <= 1; sign += 2)
				{
					if (!Fit(spot, shoreward, across * sign, halfBeam, halfLength, water, height, out Plan candidate))
					{
						continue;
					}
					float past = outside(candidate.Landing);
					if (past > LandingReach)
					{
						continue;
					}
					float score = candidate.Length + past;
					if (score < best && ShoreOff(candidate, -1f, water, height) < ShoreOff(candidate, 1f, water, height))
					{
						score += StairSideWorth;
					}
					if (score < best)
					{
						best = score;
						plan = candidate;
					}
				}
				yield return(false);
			}
			if (plan == null)
			{
				yield break;
			}
			plan.OtherSide = berthHasRoom(plan.Berth(halfBeam, true));
			fitting.Plan = plan;
			yield return(true);
		}

		/// <summary>
		/// Measures how far the shore is off one side of a dock's end, going square to the dock
		/// </summary>
		/// <param name="plan">The dock</param>
		/// <param name="sign">1 for its boat's side, -1 for the side its water stairs are on</param>
		/// <param name="water">The sea's level</param>
		/// <param name="height">The ground's height at a point, by its x and z</param>
		/// <returns>How far from the dock's middle, in meters, ShoreLook at the most</returns>
		internal static float ShoreOff(Plan plan, float sign, float water, Func<float, float, float> height)
		{
			for (float across = ShoreStep; across < ShoreLook; across += ShoreStep)
			{
				Vector3 at = plan.Point(plan.Length, across * sign);
				if (height(at.x, at.z) >= water)
				{
					return(across);
				}
			}
			return(ShoreLook);
		}

		/// <summary>
		/// Fits a dock out to a boat one way toward the shore, on one side of the boat - from where it meets the land
		/// (see LandAlong) out level with the boat's bow, a floor short of it at most, a whole number of floors long,
		/// no longer than LengthMax, with every pole reaching the ground and the ground under its foot below the deck
		/// </summary>
		/// <param name="spot">Where the boat's middle lies, on the water</param>
		/// <param name="shoreward">Which way the shore lies, flat</param>
		/// <param name="side">Which side of the dock the boat lies on, flat and square to shoreward</param>
		/// <param name="halfBeam">How far the boat reaches from its middle to either side, in meters</param>
		/// <param name="halfLength">How far it reaches from its middle to its bow, in meters</param>
		/// <param name="water">The sea's level</param>
		/// <param name="height">The ground's height at a point, by its x and z</param>
		/// <param name="plan">Set to the dock, or null</param>
		/// <returns>False when no dock fits that way</returns>
		internal static bool Fit(Vector3 spot, Vector3 shoreward, Vector3 side, float halfBeam, float halfLength, float water, Func<float, float, float> height, out Plan plan)
		{
			plan = null;
			float deck = water + DeckAbove;
			float seaEnd = -Mathf.Max(0f, halfLength - FloorSize);
			Vector3 middle = new Vector3(spot.x, deck, spot.z) - side * BerthOffset(halfBeam);
			if (!LandAlong(middle, shoreward, side, seaEnd, deck, height, out float land))
			{
				return(false);
			}
			int floors = Mathf.Max(1, Mathf.CeilToInt((land - seaEnd) / FloorSize - 0.001f));
			float length = floors * FloorSize;
			if (length > LengthMax)
			{
				return(false);
			}
			Plan candidate = new Plan { Landing = middle + shoreward * land, Out = -shoreward, Side = side, Length = length, BerthAlong = land };
			if (!PolesReach(candidate, height) || FootSpots(candidate).Exists((Vector3 floor) => height(floor.x, floor.z) >= deck))
			{
				return(false);
			}
			plan = candidate;
			return(true);
		}

		/// <summary>
		/// Follows a dock's line from beside the boat toward the shore to ground a stair down from the deck meets - high
		/// enough to be dry somewhere across the dock's width and for the stair's end to touch all across it, with
		/// nothing too high to step up onto just past it. The dock ends a stair's run short of there
		/// </summary>
		/// <param name="middle">The dock's middle level with the boat's middle, at the deck's height</param>
		/// <param name="shoreward">Which way the shore lies, flat</param>
		/// <param name="side">Which side the boat lies on, flat</param>
		/// <param name="seaEnd">How far toward the shore from the boat's middle the dock's end out over the water is, in
		/// meters - below 0 for past it</param>
		/// <param name="deck">The deck's height</param>
		/// <param name="height">The ground's height at a point, by its x and z</param>
		/// <param name="land">Set to how far toward the shore from the boat's middle the dock ends, at the top of its
		/// stair, in meters</param>
		/// <returns>False when it meets no land within LengthMax, the ground at its end over the water is already that
		/// high, or the land it meets is too high to step onto</returns>
		internal static bool LandAlong(Vector3 middle, Vector3 shoreward, Vector3 side, float seaEnd, float deck, Func<float, float, float> height, out float land)
		{
			land = 0f;
			for (float t = seaEnd; t <= seaEnd + LengthMax + FloorSize + StairRun; t += SampleStep)
			{
				Vector3 point = middle + shoreward * t;
				HeightsAcross(point, side, height, out float low, out float top);
				if (top < deck - StepDown || (low < deck - StairDrop && top <= deck + StepUp))
				{
					continue;
				}
				if (t - StairRun <= seaEnd)
				{
					return(false);
				}
				HeightsAcross(point + shoreward * FloorSize, side, height, out float _, out float beyond);
				if (top > deck + StepUp || beyond > deck + StepUp + FloorSize / 2f)
				{
					return(false);
				}
				land = t - StairRun;
				return(true);
			}
			return(false);
		}

		/// <summary>
		/// Gets the lowest and highest ground across the dock's width at a point on its line
		/// </summary>
		/// <param name="point">The point, on the dock's middle</param>
		/// <param name="side">Which way is across the dock, flat</param>
		/// <param name="height">The ground's height at a point, by its x and z</param>
		/// <param name="low">Set to the lowest height</param>
		/// <param name="top">Set to the highest height</param>
		private static void HeightsAcross(Vector3 point, Vector3 side, Func<float, float, float> height, out float low, out float top)
		{
			low = float.MaxValue;
			top = float.MinValue;
			for (int i = -1; i <= 1; i++)
			{
				Vector3 at = point + side * (i * Width / 2f);
				float ground = height(at.x, at.z);
				low = Mathf.Min(low, ground);
				top = Mathf.Max(top, ground);
			}
		}

		/// <summary>
		/// Checks whether every pole of a dock reaches the ground under it within PoleDepthMax of the deck
		/// </summary>
		/// <param name="plan">The dock</param>
		/// <param name="height">The ground's height at a point, by its x and z</param>
		/// <returns>True when they do</returns>
		private static bool PolesReach(Plan plan, Func<float, float, float> height)
		{
			foreach (Vector3 pole in PoleSpots(plan, 0f))
			{
				if (height(pole.x, pole.z) < plan.Deck() - PoleDepthMax)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Lists where a dock's floors go - two side by side for each FloorSize along it, from the land out, then its
		/// foot's (see FootSpots)
		/// </summary>
		/// <param name="plan">The dock</param>
		/// <returns>The middle of each floor's top, at the deck's height</returns>
		internal static List<Vector3> FloorSpots(Plan plan)
		{
			List<Vector3> spots = new List<Vector3>();
			int floors = Mathf.RoundToInt(plan.Length / FloorSize);
			for (int i = 0; i < floors; i++)
			{
				float along = (i + 0.5f) * FloorSize;
				spots.Add(plan.Point(along, -Width / 4f));
				spots.Add(plan.Point(along, Width / 4f));
			}
			spots.AddRange(FootSpots(plan));
			return(spots);
		}

		/// <summary>
		/// Lists where the floors of a dock's foot go - in a row sticking out from its last floors, on the side away from
		/// its boat
		/// </summary>
		/// <param name="plan">The dock</param>
		/// <returns>The middle of each floor's top, at the deck's height, from the dock out</returns>
		internal static List<Vector3> FootSpots(Plan plan)
		{
			List<Vector3> spots = new List<Vector3>();
			for (float out1 = FloorSize / 2f; out1 < FootWidth; out1 += FloorSize)
			{
				spots.Add(plan.Point(plan.Length - FloorSize / 2f, -(Width / 2f + out1)));
			}
			return(spots);
		}

		/// <summary>
		/// Lists where a dock's stairs go, each going down toward the shore - side by side from its end on the land down
		/// to the ground, and WaterStairs in a row from its foot down into the water, alongside the dock
		/// </summary>
		/// <param name="plan">The dock</param>
		/// <param name="width">How wide a stair is, in meters</param>
		/// <returns>Each stair's middle, at the height of its top edge</returns>
		internal static List<Vector3> StairSpots(Plan plan, float width)
		{
			List<Vector3> spots = new List<Vector3>();
			for (float across = width / 2f; across < Width; across += width)
			{
				spots.Add(plan.Point(-StairRun / 2f, across - Width / 2f));
			}
			spots.AddRange(WaterStairSpots(plan, width));
			return(spots);
		}

		/// <summary>
		/// Lists where a dock's stairs from its foot down into the water go (see StairSpots)
		/// </summary>
		/// <param name="plan">The dock</param>
		/// <param name="width">How wide a stair is, in meters</param>
		/// <returns>Each stair's middle, at the height of its top edge, from the foot down</returns>
		internal static List<Vector3> WaterStairSpots(Plan plan, float width)
		{
			List<Vector3> spots = new List<Vector3>();
			for (int step = 0; step < WaterStairs; step++)
			{
				float along = plan.Length - FloorSize - (step + 0.5f) * StairRun;
				for (float across = width / 2f; across < FootWidth; across += width)
				{
					spots.Add(plan.Point(along, -(Width / 2f + across)) + Vector3.down * (step * StairDrop));
				}
			}
			return(spots);
		}

		/// <summary>
		/// Gets where a dock's torch stands, at its end out over the water
		/// </summary>
		/// <param name="plan">The dock</param>
		/// <returns>The spot, on the deck</returns>
		internal static Vector3 TorchSpot(Plan plan)
		{
			return(plan.Point(plan.Length - TorchInset, TorchAcross));
		}

		/// <summary>
		/// Gets where someone climbing a dock's water stairs comes out on the deck - the middle of its foot
		/// </summary>
		/// <param name="plan">The dock</param>
		/// <returns>The spot, on the deck</returns>
		internal static Vector3 ClimbOut(Plan plan)
		{
			return(plan.Point(plan.Length - FloorSize / 2f, -(Width + FootWidth) / 2f));
		}

		/// <summary>
		/// Finds the nearest place to climb out of the water by the stairs of a loaded village's dock (see ClimbOut)
		/// </summary>
		/// <param name="from">Where the swimmer is</param>
		/// <param name="reach">How far off it can be, in meters</param>
		/// <param name="deck">Set to where they come out on the deck</param>
		/// <returns>False when there's none within reach</returns>
		internal static bool FindClimbOut(Vector3 from, float reach, out Vector3 deck)
		{
			deck = Vector3.zero;
			float nearest = reach;
			bool found = false;
			foreach (Village village in Village.Loaded())
			{
				if (!Read(village.Zdo, out Plan plan))
				{
					continue;
				}
				Vector3 spot = ClimbOut(plan);
				float distance = Utils.DistanceXZ(from, spot);
				if (distance <= nearest)
				{
					nearest = distance;
					deck = spot;
					found = true;
				}
			}
			return(found);
		}

		/// <summary>
		/// Counts the stairs into the water of the dock with a place to climb out at, for the log
		/// </summary>
		/// <param name="deck">Where they come out on the deck (see FindClimbOut)</param>
		/// <param name="standing">Set to how many stand</param>
		/// <param name="built">Set to how many were built, leaving out those wholly under the ground</param>
		internal static void CountWaterStairs(Vector3 deck, out int standing, out int built)
		{
			standing = 0;
			built = 0;
			foreach (Village village in Village.Loaded())
			{
				if (!Read(village.Zdo, out Plan plan) || Utils.DistanceXZ(ClimbOut(plan), deck) > SampleStep || !MaterialsOf(VillageCooking.VillageBiome(village), out Materials materials))
				{
					continue;
				}
				List<Vector3> spots = WaterStairSpots(plan, materials.StairWidth);
				int stair = materials.Stair.GetStableHashCode();
				foreach (PieceRecord record in VillageRecords.Find(village, (PieceRecord noted) => noted.Prefab == stair && spots.Exists((Vector3 spot) => Utils.DistanceXZ(spot, noted.Position) < SampleStep)))
				{
					built++;
					if (VillageRecords.StandsAt(record))
					{
						standing++;
					}
				}
				return;
			}
		}

		/// <summary>
		/// Lists where a dock's poles go - under both its sides where every other floor meets the next, from where it
		/// meets the land, and at its end out over the water, then under its foot's outer corners and both sides of the
		/// lower end of each of its water stairs
		/// </summary>
		/// <param name="plan">The dock</param>
		/// <param name="inset">How far in from the dock's sides the poles stand, in meters</param>
		/// <returns>Each pole stack's top middle, at the height of the deck or the stair's end over it</returns>
		internal static List<Vector3> PoleSpots(Plan plan, float inset)
		{
			List<Vector3> spots = new List<Vector3>();
			int floors = Mathf.RoundToInt(plan.Length / FloorSize);
			for (int k = 0; k <= floors; k++)
			{
				if (k % 2 != 0 && k != floors)
				{
					continue;
				}
				float along = k * FloorSize;
				spots.Add(plan.Point(along, -(Width / 2f - inset)));
				spots.Add(plan.Point(along, Width / 2f - inset));
			}
			float outer = -(Width / 2f + FootWidth - inset);
			spots.Add(plan.Point(plan.Length, outer));
			spots.Add(plan.Point(plan.Length - FloorSize, outer));
			for (int step = 1; step <= WaterStairs; step++)
			{
				float along = plan.Length - FloorSize - step * StairRun;
				Vector3 down = Vector3.down * (step * StairDrop);
				spots.Add(plan.Point(along, outer) + down);
				spots.Add(plan.Point(along, -(Width / 2f + inset)) + down);
			}
			return(spots);
		}

		/// <summary>
		/// Works out the poles stacked under a dock to reach the ground - long poles while more than a short one is left
		/// to go, then a short one for the rest, reaching Sink into the ground - or none where the floor rests on the
		/// ground
		/// </summary>
		/// <param name="depth">How far below the floor's bottom the ground is, in meters</param>
		/// <param name="longLength">How long a long pole is, in meters</param>
		/// <param name="shortLength">How long a short pole is, in meters</param>
		/// <returns>Each pole, top first, true for a long one</returns>
		internal static List<bool> PoleStack(float depth, float longLength, float shortLength)
		{
			List<bool> poles = new List<bool>();
			if (depth <= 0f)
			{
				return(poles);
			}
			float left = depth + Sink;
			while (left > shortLength && longLength > 0f)
			{
				poles.Add(true);
				left -= longLength;
			}
			if (left > 0f)
			{
				poles.Add(false);
			}
			return(poles);
		}

		/// <summary>
		/// Gets a farm's dock, once it's been looked for as the farm's paths are laid (see StartSearch)
		/// </summary>
		/// <param name="farm">Where the farm's generator stands</param>
		/// <param name="plan">Set to the dock, or null when the village has no boat, or no dock reaches its boat</param>
		/// <returns>False when it hasn't been looked for yet</returns>
		internal static bool Prepared(Vector3 farm, out Plan plan)
		{
			return(prepared.TryGetValue(PreparedKey(farm), out plan));
		}

		/// <summary>
		/// Keeps the dock a farm's search found (see Prepared)
		/// </summary>
		/// <param name="farm">Where the farm's generator stands</param>
		/// <param name="plan">The dock, or null when it found none</param>
		internal static void Prepare(Vector3 farm, Plan plan)
		{
			prepared[PreparedKey(farm)] = plan;
		}

		/// <summary>
		/// Forgets every dock kept (see Prepared), as a world loads, since another world can have a farm in the same place
		/// </summary>
		internal static void ForgetPrepared()
		{
			prepared.Clear();
		}

		/// <summary>
		/// Gets what a farm's dock is kept by
		/// </summary>
		/// <param name="farm">Where the farm's generator stands</param>
		/// <returns>The farm's place, to the meter</returns>
		private static Vector3 PreparedKey(Vector3 farm)
		{
			return(new Vector3(Mathf.Round(farm.x), 0f, Mathf.Round(farm.z)));
		}

		/// <summary>
		/// Starts the search for where a generated village's boat goes and the dock out to it, as its paths are laid
		/// </summary>
		/// <param name="zdo">The farm's generator</param>
		/// <param name="farm">Where the generator stands</param>
		/// <param name="houses">The village's houses</param>
		/// <returns>The search</returns>
		internal static DockSearch StartSearch(ZDO zdo, Vector3 farm, List<VillagePaths.House> houses)
		{
			Village.Reach(houses, farm, out Vector3 middle, out float radius);
			List<Village.Zone> zones = Village.MakeZones(farm, zdo.GetFloat(VillageFarmhouses.FenceKey, 0f), null, houses, new List<PieceRecord>(), new List<Village.Zone>(), out List<Village.Zone> _);
			return(new DockSearch(farm, middle, radius, (Vector3 point) => Outside(zones, point), VillageCooking.BiomeAt(farm)));
		}

		/// <summary>
		/// Finds the path from where a village's dock meets the land to the nearest of the village's paths, or its fire
		/// when it has none, steering around what the village's paths steer around
		/// </summary>
		/// <param name="grid">The village's ground, with its paths marked</param>
		/// <param name="plan">The dock</param>
		/// <param name="path">The points of every path the village is laid with</param>
		/// <param name="fire">Where the village's fire stands or goes</param>
		/// <param name="farm">Where the farm's generator stands</param>
		/// <returns>The path's points on the ground, or null when there's no way through</returns>
		internal static List<Vector3> FindLeg(VillagePaths.Grid grid, Plan plan, List<Vector3> path, Vector3 fire, Vector3 farm)
		{
			Vector3 ashore = plan.Point(-StairRun - FloorSize / 2f, 0f);
			Vector3 toward = fire;
			float nearest = float.MaxValue;
			foreach (Vector3 point in path)
			{
				float distance = Utils.DistanceXZ(point, ashore);
				if (distance < nearest)
				{
					nearest = distance;
					toward = point;
				}
			}
			// Leaving the dock as though by a door at the bottom of its stair, so the path heads ashore from there
			VillagePaths.House end = new VillagePaths.House { Center = plan.Point(FloorSize / 2f - StairRun, 0f), HalfSize = FloorSize / 2f, Doors = new List<Vector3> { ashore } };
			List<Vector3> leg = grid.FindPath(end, new VillagePaths.House { Center = toward });
			if (leg == null)
			{
				Plugin.Log.LogWarning("Couldn't find a path from the dock at " + Coords.Of(plan.Landing) + " to the rest of the village at " + Coords.Of(farm));
			}
			return(leg);
		}

		/// <summary>
		/// Finds the dock out to a boat at a spot, by the boat's size (see FindSteps)
		/// </summary>
		/// <param name="prefab">The boat's prefab</param>
		/// <param name="spot">Where its middle lies, on the water</param>
		/// <param name="water">The sea's level</param>
		/// <param name="height">The ground's height at a point, by its x and z</param>
		/// <param name="outside">How far past the village's edge a point is, 0 inside it</param>
		/// <param name="fitting">Set to the dock, or null</param>
		/// <returns>The steps (see VillageBoatSite.Run), finding nothing when no dock reaches it</returns>
		internal static IEnumerator<bool> FindStepsFor(string prefab, Vector3 spot, float water, Func<float, float, float> height, Func<Vector3, float> outside, Fitting fitting)
		{
			HalfSize(prefab, out float halfBeam, out float halfLength);
			float room = VillageShoreBoat.Room(prefab);
			float floor = water - VillageShoreBoat.Draft(prefab);
			return(FindSteps(spot, halfBeam, halfLength, water, height, outside, (Vector3 berth) => HasRoom(berth, room, floor, height), fitting));
		}

		/// <summary>
		/// Fits a dock planned before the village's ground was reshaped - raised out of the water, say - to the ground as
		/// it'll be, running the same way out to the boat where it was (see Fit)
		/// </summary>
		/// <param name="plan">The dock</param>
		/// <param name="height">The ground's height at a point, by its x and z, as it'll be</param>
		/// <returns>The dock as it'll be, or null when it no longer fits</returns>
		internal static Plan Refit(Plan plan, Func<float, float, float> height)
		{
			HalfSize(plan.Boat, out float halfBeam, out float halfLength);
			return(Refit(plan, halfBeam, halfLength, ZoneSystem.instance.m_waterLevel, height));
		}

		/// <summary>
		/// Fits a dock to the ground as it'll be, running the same way out to the boat where it was (see Fit), keeping
		/// its boat and whether its other side has room
		/// </summary>
		/// <param name="plan">The dock</param>
		/// <param name="halfBeam">How far its boat reaches from its middle to either side, in meters</param>
		/// <param name="halfLength">How far its boat reaches from its middle to its bow, in meters</param>
		/// <param name="water">The sea's level</param>
		/// <param name="height">The ground's height at a point, by its x and z, as it'll be</param>
		/// <returns>The dock as it'll be, or null when it no longer fits</returns>
		internal static Plan Refit(Plan plan, float halfBeam, float halfLength, float water, Func<float, float, float> height)
		{
			if (!Fit(plan.Berth(halfBeam, false), -plan.Out, plan.Side, halfBeam, halfLength, water, height, out Plan fitted))
			{
				return(null);
			}
			fitted.Boat = plan.Boat;
			fitted.OtherSide = plan.OtherSide;
			return(fitted);
		}

		/// <summary>
		/// Works out how far a boat reaches from its middle to either side and to its bow, from its colliders, or
		/// guessed from VillageShoreBoat.Room when they can't be read
		/// </summary>
		/// <param name="prefab">The boat's prefab</param>
		/// <param name="halfBeam">Set to how far to either side, in meters</param>
		/// <param name="halfLength">Set to how far to its bow, in meters</param>
		internal static void HalfSize(string prefab, out float halfBeam, out float halfLength)
		{
			if (VillageFurnishing.Footprint(prefab, out Bounds size))
			{
				halfBeam = Mathf.Abs(size.center.x) + size.extents.x;
				halfLength = Mathf.Abs(size.center.z) + size.extents.z;
				return;
			}
			halfBeam = 2f;
			halfLength = VillageShoreBoat.Room(prefab) / 2f;
		}

		/// <summary>
		/// Checks whether the water all around a spot is deep enough for a boat, read every VillageBoatSite.GridStep
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="room">How far around it has to be deep, in meters</param>
		/// <param name="floor">How high the ground can be for the boat to float over it</param>
		/// <param name="height">The ground's height at a point, by its x and z</param>
		/// <returns>True when it is</returns>
		internal static bool HasRoom(Vector3 spot, float room, float floor, Func<float, float, float> height)
		{
			float step = VillageBoatSite.GridStep;
			for (float dx = -room; dx <= room; dx += step)
			{
				for (float dz = -room; dz <= room; dz += step)
				{
					if (dx * dx + dz * dz <= room * room && height(spot.x + dx, spot.z + dz) >= floor)
					{
						return(false);
					}
				}
			}
			return(true);
		}

		/// <summary>
		/// Works out how far past the edge of the nearest of some zones a point is
		/// </summary>
		/// <param name="zones">The zones</param>
		/// <param name="point">The point</param>
		/// <returns>The distance, 0 inside one</returns>
		private static float Outside(List<Village.Zone> zones, Vector3 point)
		{
			float nearest = float.MaxValue;
			foreach (Village.Zone zone in zones)
			{
				nearest = Mathf.Min(nearest, Utils.DistanceXZ(point, zone.Center) - zone.Radius);
			}
			return(Mathf.Max(0f, nearest));
		}

		/// <summary>
		/// Notes a village's dock on its farm's generator
		/// </summary>
		/// <param name="zdo">The generator</param>
		/// <param name="plan">The dock</param>
		internal static void Write(ZDO zdo, Plan plan)
		{
			zdo.Set(LandingKey, plan.Landing);
			zdo.Set(OutKey, plan.Out);
			zdo.Set(SideKey, plan.Side);
			zdo.Set(LengthKey, plan.Length);
			zdo.Set(BerthAlongKey, plan.BerthAlong);
			zdo.Set(OtherSideKey, plan.OtherSide);
			zdo.Set(BoatKey, plan.Boat);
		}

		/// <summary>
		/// Reads a village's dock from its farm's generator
		/// </summary>
		/// <param name="zdo">The generator</param>
		/// <param name="plan">Set to the dock, or null</param>
		/// <returns>False when the village has none</returns>
		internal static bool Read(ZDO zdo, out Plan plan)
		{
			plan = null;
			if (zdo == null)
			{
				return(false);
			}
			float length = zdo.GetFloat(LengthKey, 0f);
			if (length <= 0f)
			{
				return(false);
			}
			plan = new Plan
			{
				Landing = zdo.GetVec3(LandingKey, Vector3.zero),
				Out = zdo.GetVec3(OutKey, Vector3.forward),
				Side = zdo.GetVec3(SideKey, Vector3.right),
				Length = length,
				BerthAlong = zdo.GetFloat(BerthAlongKey, 0f),
				OtherSide = zdo.GetBool(OtherSideKey),
				Boat = zdo.GetString(BoatKey, "")
			};
			return(true);
		}

		/// <summary>
		/// Checks whether the ground under all of a dock and its boat has finished loading
		/// </summary>
		/// <param name="plan">The dock</param>
		/// <returns>True when it has</returns>
		internal static bool Loaded(Plan plan)
		{
			HalfSize(plan.Boat, out float halfBeam, out float _);
			foreach (Vector3 point in new[] { plan.Landing, plan.Point(plan.Length, 0f), plan.Berth(halfBeam, false), plan.Berth(halfBeam, true) })
			{
				if (!VillageRespawn.ZoneSettled(point))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Builds a village's dock - its floors at the deck's height, its stairs but for those wholly under the ground, its
		/// poles stacked under them down into the ground, and its torch - noting its pieces among the village's own
		/// </summary>
		/// <param name="village">The village, whose generator this client owns, its pieces noted</param>
		/// <param name="plan">The dock</param>
		internal static void Build(Village village, Plan plan)
		{
			if (!MaterialsOf(VillageCooking.VillageBiome(village), out Materials materials) || !Footprint(materials.Floor, out Bounds floor) || !Footprint(materials.LongPole, out Bounds longPole) || !Footprint(materials.ShortPole, out Bounds shortPole))
			{
				Plugin.Log.LogWarning("Couldn't find the pieces for the dock of the village at " + Coords.Of(village.Farm));
				return;
			}
			Quaternion rotation = Quaternion.LookRotation(plan.Out);
			List<PieceRecord> placed = new List<PieceRecord>();
			foreach (Vector3 spot in FloorSpots(plan))
			{
				Place(materials.Floor, new Vector3(spot.x, plan.Deck() - floor.max.y, spot.z), rotation, placed);
			}
			// A stair stands at the height of its lower end, its top edge snapping to the height a floor stands at
			Quaternion shoreward = Quaternion.LookRotation(-plan.Out);
			foreach (Vector3 spot in StairSpots(plan, materials.StairWidth))
			{
				if (VillageShoreBoat.GroundHeight(spot.x, spot.z) < spot.y)
				{
					Place(materials.Stair, new Vector3(spot.x, spot.y - floor.max.y - StairDrop, spot.z), shoreward, placed);
				}
			}
			float inset = Mathf.Max(longPole.extents.x, longPole.extents.z);
			int poles = 0;
			foreach (Vector3 spot in PoleSpots(plan, inset))
			{
				float ground = VillageShoreBoat.GroundHeight(spot.x, spot.z);
				float top = spot.y - floor.size.y;
				foreach (bool isLong in PoleStack(top - ground, longPole.size.y, shortPole.size.y))
				{
					Bounds size = (isLong ? longPole : shortPole);
					Place((isLong ? materials.LongPole : materials.ShortPole), new Vector3(spot.x, top - size.max.y, spot.z), rotation, placed);
					top -= size.size.y;
					poles++;
				}
			}
			Place(VillageLighting.WoodTorchPrefab, VillageLighting.OnGround(VillageLighting.WoodTorchPrefab, TorchSpot(plan)), rotation, placed);
			VillageRecords.Add(village, placed);
			Plugin.Log.LogInfo("Built a " + plan.Length.ToString("F0") + "m dock of " + materials.Floor + " on " + poles + " poles from " + Coords.Of(plan.Landing) + " out to the boat of the village at " + Coords.Of(village.Farm));
		}

		/// <summary>
		/// Gets a piece's size from its colliders (see VillageFurnishing.Footprint)
		/// </summary>
		/// <param name="prefab">The piece's prefab</param>
		/// <param name="size">Set to its size</param>
		/// <returns>False when the game has no such piece</returns>
		private static bool Footprint(string prefab, out Bounds size)
		{
			return(VillageFurnishing.Footprint(prefab, out size));
		}

		/// <summary>
		/// Puts up a piece of a dock as the village's own
		/// </summary>
		/// <param name="prefabName">The piece's prefab</param>
		/// <param name="position">Where it goes</param>
		/// <param name="rotation">Which way it's turned</param>
		/// <param name="placed">The pieces put up, added to</param>
		internal static void Place(string prefabName, Vector3 position, Quaternion rotation, List<PieceRecord> placed)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(prefabName);
			if (prefab == null)
			{
				return;
			}
			GameObject instance = UnityEngine.Object.Instantiate(prefab, position, rotation);
			VillageRecords.MarkBuilt(instance);
			WearNTear wear = instance.GetComponent<WearNTear>();
			if (wear != null)
			{
				wear.OnPlaced();
			}
			int hash = prefabName.GetStableHashCode();
			placed.Add(new PieceRecord { Prefab = hash, Position = instance.transform.position, Rotation = rotation, Wood = VillageRecords.WoodCost(hash) });
		}

		/// <summary>
		/// Finds a loaded village's dock a boat lies at, and where on it a viking jumps on board from - its side the
		/// boat lies on, level with the boat as far as the dock reaches
		/// </summary>
		/// <param name="boat">Where the boat's middle is</param>
		/// <param name="spot">Set to where they jump from, on the deck</param>
		/// <returns>False when the boat lies at no dock</returns>
		internal static bool JumpSpot(Vector3 boat, out Vector3 spot)
		{
			spot = boat;
			foreach (Village village in Village.Loaded())
			{
				if (Read(village.Zdo, out Plan plan) && JumpSpot(plan, boat, out spot))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Works out where on a dock a viking jumps on board a boat from, when the boat lies at it
		/// </summary>
		/// <param name="plan">The dock</param>
		/// <param name="boat">Where the boat's middle is</param>
		/// <param name="spot">Set to where they jump from, on the deck</param>
		/// <returns>False when the boat doesn't lie beside the dock</returns>
		internal static bool JumpSpot(Plan plan, Vector3 boat, out Vector3 spot)
		{
			HalfSize(plan.Boat, out float halfBeam, out float halfLength);
			return(JumpSpot(plan, boat, halfBeam, halfLength, out spot));
		}

		/// <summary>
		/// Works out where on a dock a viking jumps on board a boat from, when the boat lies at it, by the size of the
		/// dock's own boat - from the outer side of the dock's foot for a boat on that side
		/// </summary>
		/// <param name="plan">The dock</param>
		/// <param name="boat">Where the boat's middle is</param>
		/// <param name="halfBeam">How far the dock's boat reaches from its middle to either side, in meters</param>
		/// <param name="halfLength">How far it reaches from its middle to its bow, in meters</param>
		/// <param name="spot">Set to where they jump from, on the deck</param>
		/// <returns>False when the boat doesn't lie beside the dock</returns>
		internal static bool JumpSpot(Plan plan, Vector3 boat, float halfBeam, float halfLength, out Vector3 spot)
		{
			spot = boat;
			Vector3 offset = boat - plan.Landing;
			offset.y = 0f;
			float along = Vector3.Dot(offset, plan.Out);
			float across = Vector3.Dot(offset, plan.Side);
			bool other = (across < 0f);
			float side = Width / 2f + (other ? FootWidth : 0f);
			float reach = side + Gap + halfBeam + BerthReach;
			float landEnd = (other ? plan.Length - FloorSize : 0f);
			if (along < landEnd - halfLength || along > plan.Length + halfLength || Mathf.Abs(across) < side || Mathf.Abs(across) > reach)
			{
				return(false);
			}
			float edge = (side - JumpInset) * Mathf.Sign(across);
			spot = plan.Point(Mathf.Clamp(along, landEnd + FloorSize / 2f, plan.Length - FloorSize / 2f), edge);
			return(true);
		}

		/// <summary>
		/// Checks whether a boat's middle at a spot lies at a village's dock
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="boat">The spot</param>
		/// <returns>False when it doesn't, or the village has no dock</returns>
		internal static bool AtDock(Village village, Vector3 boat)
		{
			return(Read(village.Zdo, out Plan plan) && JumpSpot(plan, boat, out Vector3 _));
		}

		/// <summary>
		/// How near facing out along a dock a boat lying at it has to be to sail out from it, as the least cosine of how far
		/// off it is
		/// </summary>
		private const float FacesOut = 0.7f;

		/// <summary>
		/// Checks whether a boat lies at a village's dock facing out along it, ready to sail from there
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="boat">Where the boat's middle is</param>
		/// <param name="forward">Which way it faces</param>
		/// <returns>False when it doesn't, or the village has no dock</returns>
		internal static bool LiesOut(Village village, Vector3 boat, Vector3 forward)
		{
			forward.y = 0f;
			return(Read(village.Zdo, out Plan plan) && JumpSpot(plan, boat, out Vector3 _) && Vector3.Dot(forward.normalized, plan.Out) >= FacesOut);
		}

		/// <summary>
		/// Gets the height of the ground around a village for a boat to float over, with its dock as high as its deck, so a
		/// boat keeps off it
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The height at a point, by its x and z</returns>
		internal static Func<float, float, float> GroundAndDock(Village village)
		{
			if (!Read(village.Zdo, out Plan plan))
			{
				return(VillageShoreBoat.GroundHeight);
			}
			return((float x, float z) => (OnDock(plan, x, z) ? plan.Deck() : VillageShoreBoat.GroundHeight(x, z)));
		}

		/// <summary>
		/// Finds an empty berth at a village's dock for a boat coming home - its own side first, then its other side
		/// when a boat like its own has room there - that no other boat is sailing in to (see Taken)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="prefab">The boat's prefab</param>
		/// <param name="spot">Set to where the boat's middle goes, on the water</param>
		/// <param name="facing">Set to which way it faces - out along the dock</param>
		/// <returns>False when the village has no dock, or no empty berth at it</returns>
		internal static bool FreeBerth(Village village, string prefab, out Vector3 spot, out Vector3 facing)
		{
			spot = Vector3.zero;
			facing = Vector3.forward;
			if (!Read(village.Zdo, out Plan plan))
			{
				return(false);
			}
			HalfSize(prefab, out float halfBeam, out float _);
			float water = ZoneSystem.instance.m_waterLevel;
			for (int i = 0; i < 2; i++)
			{
				bool other = (i == 1);
				if (other && !plan.OtherSide)
				{
					break;
				}
				Vector3 berth = plan.Berth(halfBeam, other);
				berth.y = water;
				if (Taken(berth))
				{
					continue;
				}
				spot = berth;
				facing = plan.Out;
				return(true);
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a berth is taken - a ship lies in it, or one of the vikings' boats is sailing in to it (see
		/// VikingBoat.Berth)
		/// </summary>
		/// <param name="berth">Where a boat's middle goes in it</param>
		/// <returns>True when it is</returns>
		internal static bool Taken(Vector3 berth)
		{
			return(ShipNear(berth, null) || VikingBoat.All.Exists((VikingBoat boat) => boat != null && boat.Berth(out Vector3 theirs) && Utils.DistanceXZ(theirs, berth) <= BerthReach));
		}

		/// <summary>
		/// Checks whether a ship lies within BerthReach of a spot
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="except">A ship that doesn't count, or null</param>
		/// <returns>True when one does</returns>
		internal static bool ShipNear(Vector3 spot, Ship except)
		{
			foreach (Ship ship in VikingBoat.Ships())
			{
				if (ship != null && ship != except && Utils.DistanceXZ(ship.transform.position, spot) <= BerthReach)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds the way a boat sails in to a berth at a village's dock (see the other WayIn), by the boat's size
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="prefab">The boat's prefab</param>
		/// <param name="home">The boat's road home to the shore</param>
		/// <param name="berth">Where the boat's middle goes in the berth (see FreeBerth)</param>
		/// <param name="road">Set to its road to where it turns to back in, or null</param>
		/// <param name="ashore">Set to the spot ashore beside the dock</param>
		/// <returns>False when the boat has no way there</returns>
		internal static bool WayIn(Village village, string prefab, TravelRoad home, Vector3 berth, out TravelRoad road, out Vector3 ashore)
		{
			road = null;
			ashore = berth;
			if (!Read(village.Zdo, out Plan plan))
			{
				return(false);
			}
			HalfSize(prefab, out float halfBeam, out float halfLength);
			float floor = ZoneSystem.instance.m_waterLevel - VillageShoreBoat.Draft(prefab);
			return(WayIn(plan, home, berth, halfBeam, halfLength, VillageShoreBoat.Room(prefab), floor, VillageShoreBoat.GroundHeight, out road, out ashore));
		}

		/// <summary>
		/// Finds the way a boat sails in to a berth at a dock - off its road home to a spot out past the dock's end, in
		/// line with the berth, with room to turn around there and back in, all of it on water deep enough and clear of
		/// the dock (see BoatRules.DockRoad)
		/// </summary>
		/// <param name="plan">The dock</param>
		/// <param name="home">The boat's road home to the shore</param>
		/// <param name="berth">Where the boat's middle goes in the berth</param>
		/// <param name="halfBeam">How far the boat reaches from its middle to either side, in meters</param>
		/// <param name="halfLength">How far it reaches from its middle to its bow, in meters</param>
		/// <param name="room">How far around it has to be deep where it turns, in meters</param>
		/// <param name="floor">How high the ground can be for the boat to float over it</param>
		/// <param name="height">The ground's height at a point, by its x and z</param>
		/// <param name="road">Set to its road, ending where it turns, or null</param>
		/// <param name="ashore">Set to the spot ashore beside the dock, on the berth's side, where it lands when it can't
		/// reach the berth and anyone in the water swims to</param>
		/// <returns>False when the boat has no way there</returns>
		internal static bool WayIn(Plan plan, TravelRoad home, Vector3 berth, float halfBeam, float halfLength, float room, float floor, Func<float, float, float> height, out TravelRoad road, out Vector3 ashore)
		{
			road = null;
			float side = Mathf.Sign(Vector3.Dot(berth - plan.Landing, plan.Side));
			ashore = plan.Point(-StairRun - FloorSize, side * (Width / 2f + Gap));
			Func<float, float, float> clearHeight = (float x, float z) => (OnDock(plan, x, z) ? plan.Deck() : height(x, z));
			Func<Vector3, Vector3, bool> clear = (Vector3 from, Vector3 to) => ClearWater(from, to, halfBeam, floor, clearHeight);
			float berthAlong = Vector3.Dot(berth - plan.Landing, plan.Out);
			Vector3 turnAt = berth + plan.Out * (Mathf.Max(plan.Length - berthAlong, halfLength) + room);
			if (!HasRoom(turnAt, room, floor, clearHeight) || !clear(turnAt, berth - plan.Out * halfLength))
			{
				return(false);
			}
			road = BoatRules.DockRoad(home, turnAt, plan.Out, clear);
			return(road != null);
		}

		/// <summary>
		/// Checks whether a point is on or under a dock's deck, its foot or its water stairs, seen from above
		/// </summary>
		/// <param name="plan">The dock</param>
		/// <param name="x">The point's x</param>
		/// <param name="z">The point's z</param>
		/// <returns>True when it is</returns>
		internal static bool OnDock(Plan plan, float x, float z)
		{
			Vector3 offset = new Vector3(x - plan.Landing.x, 0f, z - plan.Landing.z);
			float along = Vector3.Dot(offset, plan.Out);
			float across = Vector3.Dot(offset, plan.Side);
			if (along < 0f || along > plan.Length || across > Width / 2f)
			{
				return(false);
			}
			return(across >= -Width / 2f || (across >= -(Width / 2f + FootWidth) && along >= plan.Length - FloorSize - WaterStairs * StairRun));
		}

		/// <summary>
		/// Checks whether the water between two points is deep enough for a boat sailing from one to the other, across its
		/// width - read every VillageBoatSite.GridStep at most
		/// </summary>
		/// <param name="from">One point</param>
		/// <param name="to">The other</param>
		/// <param name="halfBeam">How far the boat reaches from its middle to either side, in meters</param>
		/// <param name="floor">How high the ground can be for the boat to float over it</param>
		/// <param name="height">The ground's height at a point, by its x and z</param>
		/// <returns>True when it is</returns>
		internal static bool ClearWater(Vector3 from, Vector3 to, float halfBeam, float floor, Func<float, float, float> height)
		{
			Vector3 way = new Vector3(to.x - from.x, 0f, to.z - from.z);
			Vector3 across = new Vector3(way.z, 0f, -way.x).normalized * halfBeam;
			int steps = Mathf.Max(1, Mathf.CeilToInt(way.magnitude / VillageBoatSite.GridStep));
			for (int i = 0; i <= steps; i++)
			{
				for (int sign = -1; sign <= 1; sign++)
				{
					Vector3 point = from + way * ((float)i / steps) + across * sign;
					if (height(point.x, point.z) >= floor)
					{
						return(false);
					}
				}
			}
			return(true);
		}
	}
}
