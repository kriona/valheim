using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The deal a city's Merchant strikes with a Dvergr envoy's mages keeping with them in their shop, once a visit (see
	/// PLAINS_CITIES.md's Dvergr Envoy and TRADER.md's Dvergr Envoys in a City) - the Dvergr buying what the city has in
	/// excess, as far as the coins they brought go, then the city buying what the Dvergr brought with its coins, up to 2 stacks
	/// of each, keeping the coins it keeps back for food for their foods (see CityBuying.CoinReserve). While the city is
	/// low on food, the Dvergr give it their foods and it buys nothing
	/// </summary>
	internal static class CityEnvoyTrade
	{
		/// <summary>
		/// One item the Dvergr trade, at its price for one - and for what they sell, how many they bring
		/// </summary>
		internal struct Ware
		{
			public string Prefab;
			public int Price;
			public int Brought;

			/// <summary>
			/// Makes a ware
			/// </summary>
			/// <param name="prefab">The item's prefab name</param>
			/// <param name="price">What one costs, in coins</param>
			/// <param name="brought">How many the Dvergr bring to sell, or 0 for what they only buy</param>
			public Ware(string prefab, int price, int brought)
			{
				Prefab = prefab;
				Price = price;
				Brought = brought;
			}
		}

		/// <summary>
		/// The black marble and Yggdrasil wood the city stocks from the Dvergr without using them, and how many of each
		/// it keeps - 2 stacks
		/// </summary>
		internal const string MarblePrefab = "BlackMarble";
		internal const string YggdrasilPrefab = "YggdrasilWood";
		internal const int StockKept = 100;

		/// <summary>
		/// How many stacks of what the Dvergr sell the city buys up to
		/// </summary>
		internal const int KeptStacks = 2;

		/// <summary>
		/// The fewest and most coins the Dvergr bring to buy with, a round number of tens
		/// </summary>
		internal const int BudgetMin = 500;
		internal const int BudgetMax = 1000;

		/// <summary>
		/// The goods the Dvergr buy of the city's excess ahead of its food, at TRADER.md's prices
		/// </summary>
		private static readonly Ware[] GoodsBought =
		{
			new Ware("Wood", 1, 0),
			new Ware("FineWood", 2, 0),
			new Ware("RoundLog", 2, 0),
			new Ware("Feathers", 2, 0),
			new Ware("Resin", 2, 0),
			new Ware("Stone", 1, 0)
		};

		/// <summary>
		/// What the Dvergr buy of the city's excess after its food, at TRADER.md's prices
		/// </summary>
		private static readonly Ware[] OthersBought =
		{
			new Ware("Flax", 6, 0),
			new Ware(CityBrewing.HealingMead, 25, 0),
			new Ware(CityBrewing.HarborHealingMead, 45, 0),
			new Ware(CityBrewing.StaminaMead, 25, 0),
			new Ware(CityExcess.TarPrefab, 3, 0),
			new Ware("LoxPelt", 8, 0)
		};

		/// <summary>
		/// What the Dvergr buy of the city's excess, in the order they buy it - GoodsBought, then the city's food at a
		/// wandering trader's prices (see TraderStock.CityFoodBought), then OthersBought
		/// </summary>
		internal static readonly Ware[] Bought = BoughtWares();

		/// <summary>
		/// Lists what the Dvergr buy, in order (see Bought)
		/// </summary>
		/// <returns>The wares</returns>
		private static Ware[] BoughtWares()
		{
			List<Ware> wares = new List<Ware>(GoodsBought);
			foreach (string food in TraderStock.CityFoodBought)
			{
				wares.Add(new Ware(food, Mathf.RoundToInt(TraderStock.CityFoodLine(food).Price), 0));
			}
			wares.AddRange(OthersBought);
			return(wares.ToArray());
		}

		/// <summary>
		/// What the Dvergr sell, how many they bring, in the order the city buys it - the arrows first, which its archers
		/// shoot ahead of worse ones
		/// </summary>
		internal static readonly Ware[] Sold =
		{
			new Ware("ArrowCarapace", 8, 100),
			new Ware("MisthareSupreme", 40, 10),
			new Ware("HoneyGlazedChicken", 45, 10),
			new Ware("MeatPlatter", 45, 10),
			new Ware(MarblePrefab, 8, 50),
			new Ware(YggdrasilPrefab, 4, 100)
		};

		/// <summary>
		/// Works out the coins the Dvergr bring, from a roll
		/// </summary>
		/// <param name="roll">A number from 0 to 1</param>
		/// <returns>The coins, BudgetMin to BudgetMax in tens</returns>
		internal static int Budget(float roll)
		{
			return(Mathf.RoundToInt(Mathf.Lerp(BudgetMin, BudgetMax, Mathf.Clamp01(roll)) / 10f) * 10);
		}

		/// <summary>
		/// Works out how many of an item the city has in excess to sell the Dvergr - its food as it sells it to a wandering
		/// trader (see CityTraderDeal.FoodSale), the wood, stone, feathers, resin and tar past what the city keeps (see
		/// CityExcess), and of anything else what its chests hold past half of what they keep of it, or past what its
		/// fields hold back to plant with when that's more. Its mead is counted from the Brewery alone instead (see
		/// VillageLife.SpareMead)
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="held">How many the city's chests hold</param>
		/// <param name="capacity">How many the chests that keep it by name keep at most</param>
		/// <param name="maxStack">How many make a stack</param>
		/// <param name="foodLow">Whether the city is low on food (see CityFood.Of)</param>
		/// <param name="reserve">How many its fields hold back to plant with (see VillageLife.FieldHeld)</param>
		/// <returns>How many</returns>
		internal static int Excess(string prefab, int held, int capacity, int maxStack, bool foodLow, int reserve)
		{
			if (CityTraderDeal.FoodStock(prefab))
			{
				return(CityTraderDeal.FoodSale(prefab, held, capacity, reserve, foodLow));
			}
			if (CityExcess.IsGood(prefab) || prefab == CityExcess.TarPrefab)
			{
				return(CityExcess.Excess(prefab, held, maxStack, capacity));
			}
			return(Mathf.Max(0, held - Mathf.Max(reserve, (int)(capacity * CityBuying.FillShare))));
		}

		/// <summary>
		/// Works out what the Dvergr buy - of each of Bought in turn, as much of the city's excess as their coins pay for
		/// </summary>
		/// <param name="excess">How many of each item the city has in excess, by prefab</param>
		/// <param name="budget">The coins the Dvergr brought</param>
		/// <returns>Each item they buy and how many, in order</returns>
		internal static List<KeyValuePair<string, int>> Sales(Dictionary<string, int> excess, int budget)
		{
			List<KeyValuePair<string, int>> sales = new List<KeyValuePair<string, int>>();
			int left = budget;
			foreach (Ware ware in Bought)
			{
				int spare = (excess.TryGetValue(ware.Prefab, out int count) ? count : 0);
				int sold = Mathf.Min(spare, left / ware.Price);
				if (sold <= 0)
				{
					continue;
				}
				sales.Add(new KeyValuePair<string, int>(ware.Prefab, sold));
				left -= sold * ware.Price;
			}
			return(sales);
		}

		/// <summary>
		/// Works out what the city buys from the Dvergr - of each of Sold in turn, what they brought, up to KeptStacks
		/// stacks held, as far as its coins go - the Dvergr foods its PC vikings eat (see CityFood.DvergrFoods) with any of
		/// them, and the rest only with those past the coins it keeps back for food. While the city is low on food it buys
		/// nothing, since the Dvergr give it their foods (see Donations) and it needs none of the rest
		/// </summary>
		/// <param name="held">How many of each item the city's chests hold, by prefab</param>
		/// <param name="stacks">How many of each item make a stack, by prefab</param>
		/// <param name="coins">The coins the city has</param>
		/// <param name="reserve">The coins it keeps back for food (see CityBuying.CoinReserve), 0 for none</param>
		/// <param name="foodLow">Whether the city is low on food (see CityFood.Of)</param>
		/// <returns>Each item it buys and how many, in order</returns>
		internal static List<KeyValuePair<string, int>> Purchases(Dictionary<string, int> held, Dictionary<string, int> stacks, int coins, int reserve, bool foodLow)
		{
			List<KeyValuePair<string, int>> purchases = new List<KeyValuePair<string, int>>();
			if (foodLow)
			{
				return(purchases);
			}
			int left = coins;
			foreach (Ware ware in Sold)
			{
				int stack = (stacks.TryGetValue(ware.Prefab, out int size) ? Mathf.Max(1, size) : 1);
				int has = (held.TryGetValue(ware.Prefab, out int count) ? count : 0);
				int spendable = ((System.Array.IndexOf(CityFood.DvergrFoods, ware.Prefab) >= 0) ? left : Mathf.Max(0, left - reserve));
				int bought = Mathf.Min(ware.Brought, Mathf.Min(KeptStacks * stack - has, spendable / ware.Price));
				if (bought <= 0)
				{
					continue;
				}
				purchases.Add(new KeyValuePair<string, int>(ware.Prefab, bought));
				left -= bought * ware.Price;
			}
			return(purchases);
		}

		/// <summary>
		/// Works out what the Dvergr give the city - while it's low on food, all the Dvergr foods they brought (see
		/// CityFood.DvergrFoods), and otherwise nothing
		/// </summary>
		/// <param name="foodLow">Whether the city is low on food (see CityFood.Of)</param>
		/// <returns>Each food they give and how many, in order</returns>
		internal static List<KeyValuePair<string, int>> Donations(bool foodLow)
		{
			List<KeyValuePair<string, int>> donations = new List<KeyValuePair<string, int>>();
			if (!foodLow)
			{
				return(donations);
			}
			foreach (Ware ware in Sold)
			{
				if (System.Array.IndexOf(CityFood.DvergrFoods, ware.Prefab) >= 0)
				{
					donations.Add(new KeyValuePair<string, int>(ware.Prefab, ware.Brought));
				}
			}
			return(donations);
		}

		/// <summary>
		/// Works out what a list of items comes to at the Dvergr's prices
		/// </summary>
		/// <param name="items">Each item and how many</param>
		/// <param name="wares">The wares they're priced by</param>
		/// <returns>The coins</returns>
		internal static int Worth(List<KeyValuePair<string, int>> items, Ware[] wares)
		{
			int coins = 0;
			foreach (KeyValuePair<string, int> item in items)
			{
				foreach (Ware ware in wares)
				{
					if (ware.Prefab == item.Key)
					{
						coins += ware.Price * item.Value;
					}
				}
			}
			return(coins);
		}
	}
}
