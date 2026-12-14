namespace VikingVillages
{
	/// <summary>
	/// What a city's Merchant buys from a Wandering Trader in town, round by round as far as the coins go - bread, cooked
	/// lox meat and onion soup while the city is low on food, then whatever its chests keep that's running very low, then
	/// whatever's running low, each up to half its chests, keeping CoinReserve back for food (see CITIES.md's Merchant)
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
		/// The food the Merchant buys while the city is low on food, as much as the trader has - the city's own meals
		/// that a trader sells (see CityFood), bread and cooked lox meat from one coming by the road and onion soup from
		/// one coming through the portal from the Mountains
		/// </summary>
		internal static readonly string[] Foods = { "Bread", "CookedLoxMeat", "OnionSoup" };

		/// <summary>
		/// The coins a city keeps back for buying food when it runs low - enough for a set of bread, the dearest of its
		/// foods a trader sells. Only food may be bought with them (see TraderVillage.Want.Essential)
		/// </summary>
		internal const int CoinReserve = 500;

		/// <summary>
		/// Works out the coins a city may spend on something - all of them on food, and on anything else only those past
		/// CoinReserve
		/// </summary>
		/// <param name="coins">The coins it has</param>
		/// <param name="food">Whether it's food</param>
		/// <returns>The coins it may spend</returns>
		internal static int Spendable(int coins, bool food)
		{
			return(food ? System.Math.Max(0, coins) : System.Math.Max(0, coins - CoinReserve));
		}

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
