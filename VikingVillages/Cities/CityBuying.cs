namespace VikingVillages
{
	/// <summary>
	/// What a city's Merchant buys from a Wandering Trader in town, round by round as far as the coins go - bread and
	/// cooked lox meat while the city is low on food, then whatever its chests keep that's running very low, then
	/// whatever's running low, each up to half its chests (see CITIES.md's Merchant)
	/// </summary>
	internal static class CityBuying
	{
		/// <summary>
		/// The rounds the Merchant buys in, in order (see TraderVillage.Want.Round)
		/// </summary>
		internal const int FoodRound = 1;
		internal const int ShortRound = 2;
		internal const int LowRound = 3;

		/// <summary>
		/// The food the Merchant buys while the city is low on food, as much as the trader has
		/// </summary>
		internal static readonly string[] Foods = { "Bread", "CookedLoxMeat" };

		/// <summary>
		/// Under how many stacks of an item the city is running very low, under what share of its chests it's running
		/// low, and up to what share of its chests the Merchant buys
		/// </summary>
		internal const int ShortStacks = 2;
		internal const float LowShare = 0.25f;
		internal const float FillShare = 0.5f;

		/// <summary>
		/// Works out the round the Merchant buys an item its chests keep in - ShortRound under ShortStacks, LowRound under
		/// LowShare of what its chests keep, and none once it holds FillShare of that
		/// </summary>
		/// <param name="held">How many its chests hold</param>
		/// <param name="capacity">How many its chests keep at most</param>
		/// <param name="maxStack">How many make a stack</param>
		/// <returns>The round, or 0 when it isn't low</returns>
		internal static int RoundOf(int held, int capacity, int maxStack)
		{
			if (capacity <= 0 || held >= Wanted(0, capacity))
			{
				return(0);
			}
			if (held < ShortStacks * System.Math.Max(1, maxStack))
			{
				return(ShortRound);
			}
			return((held < capacity * LowShare) ? LowRound : 0);
		}

		/// <summary>
		/// Works out how many of an item the Merchant buys at most - up to FillShare of what its chests keep
		/// </summary>
		/// <param name="held">How many its chests hold</param>
		/// <param name="capacity">How many its chests keep at most</param>
		/// <returns>How many</returns>
		internal static int Wanted(int held, int capacity)
		{
			return(System.Math.Max(0, (int)(capacity * FillShare) - held));
		}
	}
}
