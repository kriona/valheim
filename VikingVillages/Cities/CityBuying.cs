using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What a city's Merchant buys from a Wandering Trader in town and from players in their shop, round by round as far as
	/// the coins go - from players, the city's meals while it's low on food (see FoodsOf), the cheapest a meal first, as
	/// many as it lacks (see FoodBuys), then from either whatever its chests keep that's running very low,
	/// then whatever's running low but wood, each up to half its chests, keeping CoinReserve back for food (see CITIES.md's
	/// Merchant). A trader gives a city low on food theirs (see Gifts)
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
		/// The food each kind of city's Merchant buys from players while the city is low on food (see FoodBuys) - the city's
		/// own meals that have a price among the traders' wares (see CityFood)
		/// </summary>
		internal static readonly string[] Foods = { "Bread", "CookedLoxMeat", "OnionSoup" };
		internal static readonly string[] MistlandsFoods = { CityFood.CookedSeekerMeat, CityFood.CookedHareMeat, CityFood.CookedFish };
		internal static readonly string[] AshlandsFoods = { CityFood.CookedAsksvin, CityFood.CookedVolture, CityFood.OnionSoup };
		internal static readonly string[] DeepNorthFoods = { CityFood.CookedMoose, CityFood.MeatInBread, CityFood.CookedBlubber };

		/// <summary>
		/// Gets the food a city's Merchant buys from players while the city is low on food
		/// </summary>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>The foods' prefab names, only read</returns>
		internal static string[] FoodsOf(CityKind city)
		{
			if (city == CityKind.Ashlands)
			{
				return(AshlandsFoods);
			}
			if (city == CityKind.DeepNorth)
			{
				return(DeepNorthFoods);
			}
			return((city == CityKind.Mistlands) ? MistlandsFoods : Foods);
		}

		/// <summary>
		/// The coins a city keeps back for food when it runs low - for its trips to buy barley and meals (see
		/// CityFoodTrips), and for the food it buys from players, enough for a set of bread, the dearest of it (see
		/// TraderVillage.Want.Essential)
		/// </summary>
		internal const int CoinReserve = 500;

		/// <summary>
		/// Works out the coins a city may spend on something but spice - on food all those past what it keeps for spice (see
		/// CitySpice.CoinReserve), and on anything else only those past CoinReserve too
		/// </summary>
		/// <param name="coins">The coins it has</param>
		/// <param name="food">Whether it's food</param>
		/// <returns>The coins it may spend</returns>
		internal static int Spendable(int coins, bool food)
		{
			int spendable = CitySpice.PastReserve(coins);
			return(food ? spendable : System.Math.Max(0, spendable - CoinReserve));
		}

		/// <summary>
		/// What a Plains city's cooks make its meals from, besides the cloudberries its vikings eat as they are (see
		/// CityFood.DietFood) - onions for the soup, lox and deer meat to cook, and the barley and its flour for the bread.
		/// A harbor's cook seeker meat, hare meat and fish, and its feasts take barley and carrots. An Ashlands city's cook
		/// asksvin tails and volture meat and make soup of onions, which its feasts take too with vineberries. A Deep North
		/// city's cook moose meat and seal blubber, and make the rest with lingonberries, poteitr, kale and oats
		/// </summary>
		internal static readonly string[] CookedFrom = { "Onion", "LoxMeat", CityFood.DeerMeat, "Barley", "BarleyFlour" };
		internal static readonly string[] MistlandsCookedFrom = { CityFood.SeekerMeat, CityFood.HareMeat, CityFood.RawFish, "Barley", MistlandsSupplies.Carrot };
		internal static readonly string[] AshlandsCookedFrom = { "Onion", CityFood.AsksvinTail, CityFood.VoltureMeat, CityFood.Vineberry };
		internal static readonly string[] DeepNorthCookedFrom = { CityFood.MooseMeat, CityFood.SealBlubber, CityFood.Lingonberry, CityFood.Poteitr, CityFood.Kale, CityFood.Oat, CityFood.OatFlour };

		/// <summary>
		/// Checks whether a city's cooks make its meals from an item
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>True when they do</returns>
		private static bool Cooks(string prefab, CityKind city)
		{
			string[] from = ((city == CityKind.Mistlands) ? MistlandsCookedFrom : CookedFrom);
			if (city == CityKind.Ashlands)
			{
				from = AshlandsCookedFrom;
			}
			else if (city == CityKind.DeepNorth)
			{
				from = DeepNorthCookedFrom;
			}
			return(System.Array.IndexOf(from, prefab) >= 0);
		}

		/// <summary>
		/// Checks whether an item feeds the city - a food its vikings eat (see CityFood.DietFood) or what its cooks make
		/// one from (see CookedFrom)
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>True when it does</returns>
		internal static bool FeedsCity(string prefab, CityKind city = null)
		{
			return(CityFood.DietFood(prefab) || Cooks(prefab, city));
		}

		/// <summary>
		/// Checks whether the Merchant buys an item while the city is low on food - from a player anything that feeds the
		/// city (see FeedsCity), and from a trader, who gives the rest (see Gifts), only what its cooks make its meals from
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="trader">Whether it's bought from a trader rather than a player</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>True when they do</returns>
		internal static bool BuysWhileLow(string prefab, bool trader, CityKind city = null)
		{
			return(trader ? Cooks(prefab, city) : FeedsCity(prefab, city));
		}

		/// <summary>
		/// Checks whether the Merchant leaves an item to the city's own cooks, Brewer and Weaver rather than buy it to keep
		/// its chests stocked - the food and mead they deliver in any kind of city (see CityChests.DeliveredFood and
		/// CityFood.InPlaceOf), the rest of what the Chef and Baker of any kind of city make (see CityFood.MakesAnywhere),
		/// like the lox meat pies for the feasts, and the linen thread the Weaver spins. The pies' chest keeps so few that
		/// it's running very low as soon as it's under half, right where selling the spare ones leaves it (see
		/// CityTraderDeal.FoodSale), and the thread is sold while its chests are still running low (see
		/// CityExcess.ThreadKept)
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>True when they do</returns>
		internal static bool LeftToItsMakers(string prefab)
		{
			if (prefab == CityExcess.ThreadPrefab || System.Array.Exists(CityChests.DeliveredFood, (string item) => System.Array.Exists(CityKind.All, (CityKind city) => CityFood.InPlaceOf(item, city) == prefab)))
			{
				return(true);
			}
			return(System.Array.IndexOf(CityFood.MakesAnywhere(CityProfessions.Profession.Chef), prefab) >= 0 || System.Array.IndexOf(CityFood.MakesAnywhere(CityProfessions.Profession.Baker), prefab) >= 0);
		}

		/// <summary>
		/// Lists what a trader gives a city low on food - all the food they have, but what the city's cooks make its meals
		/// from (see CookedFrom), which the Merchant buys
		/// </summary>
		/// <param name="stock">How many of each item the trader has, by prefab</param>
		/// <param name="isFood">Checks whether an item is food, by its prefab</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>The foods' prefab names</returns>
		internal static List<string> Gifts(Dictionary<string, int> stock, System.Predicate<string> isFood, CityKind city = null)
		{
			List<string> gifts = new List<string>();
			foreach (KeyValuePair<string, int> held in stock)
			{
				if (held.Value > 0 && !Cooks(held.Key, city) && isFood(held.Key))
				{
					gifts.Add(held.Key);
				}
			}
			return(gifts);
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
		/// LowShare of what its chests keep, and none once it holds FillShare of that. Wood is bought only in ShortRound,
		/// since the city's Woodcutters keep it stocked (see CityNeeds.WantsWood)
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="held">How many its chests hold</param>
		/// <param name="capacity">How many its chests keep at most</param>
		/// <param name="maxStack">How many make a stack</param>
		/// <returns>The round, or 0 when the Merchant buys none</returns>
		internal static int RoundOf(string prefab, int held, int capacity, int maxStack)
		{
			if (capacity <= 0 || held >= Wanted(0, capacity))
			{
				return(0);
			}
			if (held < ShortStacks * System.Math.Max(1, maxStack))
			{
				return(ShortRound);
			}
			return((prefab != CityNeeds.Wood && held < capacity * LowShare) ? LowRound : 0);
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
