using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What a city's Merchant buys from a Wandering Trader in town, round by round as far as the coins go - bread, cooked
	/// lox meat and onion soup while the city is low on food, the cheapest a meal first, as many as it lacks (see
	/// FoodBuys), then whatever its chests keep that's running very low, then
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
		/// The food the Merchant buys while the city is low on food (see FoodBuys) - the city's own meals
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
		/// What the city's cooks make its meals from, besides the cloudberries its vikings eat as they are (see
		/// CityFood.DietFood) - onions for the soup, lox meat to cook and bake into pies, and the barley and its flour for
		/// the bread and pies
		/// </summary>
		internal static readonly string[] CookedFrom = { "Onion", "LoxMeat", "Barley", "BarleyFlour" };

		/// <summary>
		/// Checks whether an item feeds the city - a food its vikings eat (see CityFood.DietFood) or what its cooks make
		/// one from (see CookedFrom). While the city is low on food, it's all the Merchant buys
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>True when it does</returns>
		internal static bool FeedsCity(string prefab)
		{
			return(CityFood.DietFood(prefab) || System.Array.IndexOf(CookedFrom, prefab) >= 0);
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
		/// One of the city's meals a trader offers - its prefab name, how many make a set, what a set costs and how many
		/// the trader has
		/// </summary>
		internal struct Offer
		{
			public string Prefab;
			public int Set;
			public int Price;
			public int Has;
		}

		/// <summary>
		/// Works out how many of each meal the Merchant buys while the city is low on food - the cheapest a meal first, in
		/// whole sets, as many as the trader has, until they come to the meals the city lacks (see
		/// CityWorkOrders.MealsToBuy)
		/// </summary>
		/// <param name="lacking">How many meals the city lacks</param>
		/// <param name="offers">The meals the trader offers, in the order of Foods</param>
		/// <returns>Each meal's prefab name and how many, in the order they're bought</returns>
		internal static List<KeyValuePair<string, int>> FoodBuys(int lacking, List<Offer> offers)
		{
			List<int> order = new List<int>();
			for (int i = 0; i < offers.Count; i++)
			{
				order.Add(i);
			}
			// Each meal's price is compared by cross-multiplying, with ties kept in the order of Foods
			order.Sort((int a, int b) =>
			{
				long left = (long)offers[a].Price * System.Math.Max(1, offers[b].Set);
				long right = (long)offers[b].Price * System.Math.Max(1, offers[a].Set);
				return((left != right) ? left.CompareTo(right) : a.CompareTo(b));
			});
			List<KeyValuePair<string, int>> buys = new List<KeyValuePair<string, int>>();
			foreach (int i in order)
			{
				if (lacking <= 0)
				{
					break;
				}
				int set = System.Math.Max(1, offers[i].Set);
				int sets = System.Math.Min((lacking + set - 1) / set, offers[i].Has / set);
				if (sets <= 0)
				{
					continue;
				}
				buys.Add(new KeyValuePair<string, int>(offers[i].Prefab, sets * set));
				lacking -= sets * set;
			}
			return(buys);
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
