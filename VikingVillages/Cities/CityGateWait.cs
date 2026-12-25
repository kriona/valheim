using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Farmers, and its Weaver on a day the flax is ready, waiting at a gate for it to open in the morning (see
	/// CITIES.md's Schedules) - setting out once their wake-up is done to reach it at ReachHour, so they're out as the
	/// gates open at dawn, and standing inside it until then, chatting with its guards
	/// </summary>
	internal static class CityGateWait
	{
		/// <summary>
		/// The hour a Farmer aims to reach the gate, 5:55, and the hour the gates open, at dawn
		/// </summary>
		internal const float ReachHour = 5f + 55f / 60f;
		internal const float OpenHour = 6f;

		/// <summary>
		/// How much farther than a straight line a walk through the city's roads is taken to be
		/// </summary>
		internal const float RoadDetour = 1.4f;

		/// <summary>
		/// How far in from the gate the Farmers wait, past its guards on the ground, and how far apart they stand across
		/// the road, in meters
		/// </summary>
		internal const float WaitIn = 9f;
		internal const float WaitApart = 1.6f;

		/// <summary>
		/// How many places across the road the Farmers wait at
		/// </summary>
		internal const int Places = 4;

		/// <summary>
		/// Checks whether a viking waits at a gate for it to open, its work starting outside the walls as the gates open -
		/// a Farmer, and the Weaver on a day the flax is ready to harvest
		/// </summary>
		/// <param name="profession">Its profession</param>
		/// <param name="flaxReady">Whether there's flax in the fields to harvest today</param>
		/// <returns>True when it does</returns>
		internal static bool Waits(CityProfessions.Profession profession, bool flaxReady)
		{
			return(profession == CityProfessions.Profession.Farmer || (profession == CityProfessions.Profession.Weaver && flaxReady));
		}

		/// <summary>
		/// Checks whether a viking waiting at the gate may talk about the city's food stores, as well as starting the day
		/// - a Farmer
		/// </summary>
		/// <param name="profession">Its profession</param>
		/// <returns>True when it may</returns>
		internal static bool TalksFood(CityProfessions.Profession profession)
		{
			return(profession == CityProfessions.Profession.Farmer);
		}

		/// <summary>
		/// Works out the hour a viking sets out for the gate, to reach it at ReachHour walking a distance through the
		/// roads (see RoadDetour), by the clock's shorter hours before dawn (see DayClock.Unscaled)
		/// </summary>
		/// <param name="distance">How far the gate is, in a straight line, in meters</param>
		/// <param name="speed">How fast the viking walks, in meters a second</param>
		/// <param name="dayLength">How long the game's day is, in seconds</param>
		/// <returns>The hour</returns>
		internal static float LeaveHour(float distance, float speed, float dayLength)
		{
			if (speed <= 0f || dayLength <= 0f)
			{
				return(ReachHour);
			}
			float seconds = distance * RoadDetour / speed;
			return(DayClock.Scaled(Mathf.Max(0f, DayClock.Unscaled(ReachHour / 24f) - seconds / dayLength)) * 24f);
		}

		/// <summary>
		/// Checks whether it's time for a viking to wait at the gate - from when it sets out until the gates open
		/// </summary>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <param name="leaveHour">The hour it sets out (see LeaveHour)</param>
		/// <returns>True when it is</returns>
		internal static bool Due(float hour, float leaveHour)
		{
			return(hour >= leaveHour && hour < OpenHour);
		}

		/// <summary>
		/// Works out where a viking waits at a gate, in the city's coordinates - WaitIn in from it, at one of Places
		/// spread across the road
		/// </summary>
		/// <param name="gate">Where the gate stands</param>
		/// <param name="inward">Which way is in from it, of length 1</param>
		/// <param name="place">The viking's place, any number</param>
		/// <returns>The spot</returns>
		internal static Vector2 Spot(Vector2 gate, Vector2 inward, int place)
		{
			int slot = ((place % Places) + Places) % Places;
			float across = (slot - (Places - 1) / 2f) * WaitApart;
			Vector2 aside = new Vector2(-inward.y, inward.x);
			return(gate + inward * WaitIn + aside * across);
		}

		/// <summary>
		/// Picks the gate a Farmer waits at in the morning - the Farmers taking turns over the gates with a farm outside,
		/// by their place among the city's Farmers, so the first goes to the first gate, the second to the second, and
		/// those past the last gate start over from the first, two to each gate with the city's 4
		/// </summary>
		/// <param name="rank">The Farmer's place among the city's Farmers, from 0, or -1 when it isn't among them</param>
		/// <param name="farms">How many gates, from the first, have a farm outside</param>
		/// <returns>The gate's index, or -1 with no farm or no place</returns>
		internal static int FarmerGate(int rank, int farms)
		{
			if (rank < 0 || farms <= 0)
			{
				return(-1);
			}
			return(rank % farms);
		}

		/// <summary>
		/// Picks a Farmer's place across the road at its gate (see Spot) - by how many Farmers before it wait at the same
		/// gate (see FarmerGate), so no two Farmers at a gate stand at the same place
		/// </summary>
		/// <param name="rank">The Farmer's place among the city's Farmers, from 0</param>
		/// <param name="farms">How many gates, from the first, have a farm outside</param>
		/// <returns>The place, from 0, or 0 with no farm or no place</returns>
		internal static int FarmerPlace(int rank, int farms)
		{
			if (rank < 0 || farms <= 0)
			{
				return(0);
			}
			return(rank / farms);
		}

		/// <summary>
		/// Picks the gate a viking waits at - the nearest of those with a farm outside
		/// </summary>
		/// <param name="gates">Where the city's gates stand</param>
		/// <param name="farms">How many of them, from the first, have a farm outside</param>
		/// <param name="from">Where the viking is</param>
		/// <returns>The gate's index, or -1 with none</returns>
		internal static int GateFor(Vector2[] gates, int farms, Vector2 from)
		{
			int best = -1;
			float bestDistance = float.MaxValue;
			for (int i = 0; i < gates.Length && i < farms; i++)
			{
				float distance = (gates[i] - from).sqrMagnitude;
				if (distance < bestDistance)
				{
					best = i;
					bestDistance = distance;
				}
			}
			return(best);
		}

		/// <summary>
		/// Checks whether a point is within a reach of the farm outside a gate - of the gate, the path out from it or the
		/// farm's ground - seen from above
		/// </summary>
		/// <param name="farm">The farm</param>
		/// <param name="gate">Where its gate stands, in the city's coordinates</param>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <param name="reach">How far counts, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool NearFarm(CityFarms.Farm farm, Vector2 gate, Vector2 point, float reach)
		{
			return(Vector2.Distance(point, gate) <= reach || farm.Path.DistanceTo(point) <= reach || farm.DistanceFrom(point, 0f) <= reach);
		}

		/// <summary>
		/// How much nearer another gate has to be for a viking outside to go to it instead of the one it was going to, in
		/// meters, so it doesn't turn back and forth between two (see PickGate)
		/// </summary>
		internal const float GateSwitchBy = 30f;

		/// <summary>
		/// Picks the gate a viking shut out at night goes in through - the nearest with a guard near to see it wave, or with
		/// none guarded, the nearest, leaving out those it has given up on, and taking one no enemy keeps shut ahead of any
		/// that one does - keeping to the one it was going to unless another as good is GateSwitchBy nearer
		/// </summary>
		/// <param name="gates">Where the city's gates stand</param>
		/// <param name="from">Where the viking is</param>
		/// <param name="guarded">Whether each gate has a guard near</param>
		/// <param name="leftBe">Checks whether it has given up on the gate of an index</param>
		/// <param name="was">The index of the gate it was going to, or -1 for none</param>
		/// <param name="keptShut">Whether an enemy keeps each gate shut for it, or null when none does</param>
		/// <returns>The gate's index, or -1 when it has given up on them all</returns>
		internal static int PickGate(Vector2[] gates, Vector2 from, bool[] guarded, System.Predicate<int> leftBe, int was, bool[] keptShut = null)
		{
			// How good each gate is before its distance counts - no enemy keeping it shut matters most, then its guard
			int[] rank = new int[gates.Length];
			for (int i = 0; i < gates.Length; i++)
			{
				rank[i] = ((keptShut == null || !keptShut[i]) ? 2 : 0) + (guarded[i] ? 1 : 0);
			}
			int best = -1;
			for (int i = 0; i < gates.Length; i++)
			{
				if (leftBe(i))
				{
					continue;
				}
				bool better = (best < 0 || rank[i] > rank[best]);
				bool asGood = (best < 0 || rank[i] == rank[best]);
				if (better || (asGood && Vector2.Distance(gates[i], from) < Vector2.Distance(gates[best], from)))
				{
					best = i;
				}
			}
			if (best >= 0 && was >= 0 && was < gates.Length && !leftBe(was) && rank[was] == rank[best] && Vector2.Distance(gates[was], from) - Vector2.Distance(gates[best], from) < GateSwitchBy)
			{
				return(was);
			}
			return(best);
		}

		/// <summary>
		/// Picks the gate kept open through a raid for a viking outside - the nearest, guarded or not, keeping to the one it
		/// had unless another is GateSwitchBy nearer
		/// </summary>
		/// <param name="gates">Where the city's gates stand</param>
		/// <param name="from">Where the viking is</param>
		/// <param name="was">The index of the gate it had, or -1 for none</param>
		/// <returns>The gate's index, or -1 with no gates</returns>
		internal static int NearestGate(Vector2[] gates, Vector2 from, int was)
		{
			return(PickGate(gates, from, new bool[gates.Length], (int gate) => false, was));
		}
	}
}
