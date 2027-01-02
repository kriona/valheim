using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The charred bones an Ashlands city keeps to fuel its shield generators with (see ASHLANDS_CITIES.md), and when it
	/// storms a charred fortress for more
	/// </summary>
	internal static class CityShields
	{
		internal const string Fuel = "CharredBone";

		/// <summary>
		/// How many bones the city keeps, 2 stacks, how few of them put a raid ahead of its goal, enough to fill 3 empty
		/// generators, and about how many a raid by 4 vikings brings home - 2 from each of 12 Charred (see
		/// QuestLoot.Sources)
		/// </summary>
		internal const int Kept = 100;
		internal const int LowAt = 30;
		internal const int Haul = 24;

		/// <summary>
		/// Works out how many bones a generator has room for. The game takes one while it's short of a whole one, so none
		/// is wasted
		/// </summary>
		/// <param name="fuel">The fuel it has</param>
		/// <param name="max">The most it holds</param>
		/// <returns>How many</returns>
		internal static int ToAdd(float fuel, int max)
		{
			return(Mathf.Max(0, Mathf.FloorToInt(max - fuel)));
		}

		/// <summary>
		/// Works out how many bones the city raids a fortress for - all it's short of, once it has room for a whole raid's
		/// </summary>
		/// <param name="held">The bones it has or is on its way home</param>
		/// <param name="low">Set to whether it's low on them, so the raid goes ahead of its goal</param>
		/// <returns>How many, 0 while it has enough</returns>
		internal static int ToRaidFor(int held, out bool low)
		{
			low = (held < LowAt);
			return((held + Haul <= Kept) ? Kept - held : 0);
		}
	}
}
