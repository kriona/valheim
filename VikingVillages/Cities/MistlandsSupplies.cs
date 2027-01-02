using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What a harbor buys because the Mistlands have none of it (see MISTLANDS_CITIES.md's Buy) - barley, carrots and honey
	/// from a Plains village on one trip, bait from Haldor, and sap from a trader in town when its Foragers bring too
	/// little. Its spice goes by CitySpice, and its poison resistance mead by what the Brewery keeps (see CityBuying)
	/// </summary>
	internal static class MistlandsSupplies
	{
		/// <summary>
		/// The carrots for the feasts' Misthare Supreme, the honey for the Brewer's meads and the Fishers' plain bait
		/// </summary>
		internal const string Carrot = "Carrot";
		internal const string Honey = "Honey";
		internal const string Bait = "FishingBait";

		/// <summary>
		/// One of the supplies a trip buys - its prefab name, how few of it send the harbor for more, and how many a trip
		/// brings it up to
		/// </summary>
		internal struct Supply
		{
			public string Item;
			public int LowAt;
			public int Kept;
		}

		/// <summary>
		/// What a trip to a Plains village buys. The harbor goes with under 3 days of the barley or carrots and buys up to
		/// a week's - 24 barley a day for the Yggdrasil porridge of 2 feasts and 3 mages, and 4 carrots a day for the
		/// feasts. How much honey it uses goes by how many meads it drinks, so it goes with under 2 of the Brewer's batches
		/// of 10 and buys up to a stack
		/// </summary>
		internal static readonly Supply[] FromVillage =
		{
			new Supply { Item = FoodTrade.Barley, LowAt = 72, Kept = 168 },
			new Supply { Item = Carrot, LowAt = 12, Kept = 28 },
			new Supply { Item = Honey, LowAt = 20, Kept = 50 }
		};

		/// <summary>
		/// The Fishers' bait, 17 a day - the harbor goes with under 3 days of it and buys up to 2 stacks
		/// </summary>
		internal static readonly Supply FromHaldor = new Supply { Item = Bait, LowAt = 51, Kept = 200 };

		/// <summary>
		/// The sap a harbor buys up to from a trader, 3 days of what its feasts and mages take. Its Foragers go for more
		/// long before it's down to this (see SapExtractors.Kept)
		/// </summary>
		internal const int SapBackup = 96;

		/// <summary>
		/// Works out what a trip to a Plains village buys - once the harbor is low on any of it, as much of each as it's
		/// short of what it keeps, less of whichever there's the most of when its purse doesn't pay for it all
		/// </summary>
		/// <param name="heldOf">Counts how much of an item the harbor has or is on its way home, by prefab name</param>
		/// <param name="purse">What it can pay, in coins</param>
		/// <param name="priceOf">What one of an item costs, by prefab name</param>
		/// <returns>Each item's prefab name and how many, none when it's low on nothing or can't pay for enough to be worth
		/// the trip (see FoodTrade.TripLeast)</returns>
		internal static List<KeyValuePair<string, int>> Basket(System.Func<string, int> heldOf, int purse, System.Func<string, int> priceOf)
		{
			List<KeyValuePair<string, int>> basket = new List<KeyValuePair<string, int>>();
			if (!System.Array.Exists(FromVillage, (Supply supply) => heldOf(supply.Item) < supply.LowAt))
			{
				return(basket);
			}
			foreach (Supply supply in FromVillage)
			{
				int wanted = supply.Kept - heldOf(supply.Item);
				if (wanted > 0)
				{
					basket.Add(new KeyValuePair<string, int>(supply.Item, wanted));
				}
			}
			CarrySpace anyRoom = new CarrySpace { WeightRoom = float.MaxValue, FreeSlots = int.MaxValue };
			basket = CityFoodTrips.Trim(basket, purse, anyRoom, priceOf, (string item) => 0f, (string item) => 1);
			return(FoodTrade.WorthTrip(basket) ? basket : new List<KeyValuePair<string, int>>());
		}

		/// <summary>
		/// Works out how many sets of bait a harbor low on it buys - as many whole sets as fit under what it keeps that its
		/// purse pays for
		/// </summary>
		/// <param name="held">The bait it has or is on its way home</param>
		/// <param name="stack">How much bait makes a set</param>
		/// <param name="price">What a set costs, in coins</param>
		/// <param name="purse">What it can pay, in coins</param>
		/// <returns>How many sets, 0 while it isn't low or can't pay for one</returns>
		internal static int BaitSets(int held, int stack, int price, int purse)
		{
			if (held >= FromHaldor.LowAt || stack <= 0 || price <= 0)
			{
				return(0);
			}
			return(System.Math.Min((FromHaldor.Kept - held) / stack, System.Math.Max(0, purse) / price));
		}

		/// <summary>
		/// Works out how much sap a harbor buys from a trader (see SapBackup)
		/// </summary>
		/// <param name="held">The sap it has or is on its way home</param>
		/// <returns>How much, 0 while it has enough</returns>
		internal static int SapToBuy(int held)
		{
			return(System.Math.Max(0, SapBackup - held));
		}

		/// <summary>
		/// Counts how much of an item a city has or will soon - in its chests, carried, lying about and on its quests' way
		/// home
		/// </summary>
		/// <param name="ledger">The city's ledger</param>
		/// <param name="item">The item's prefab name</param>
		/// <returns>How much</returns>
		internal static int Held(CityLedger ledger, string item)
		{
			return(ledger.Total(item) + CityLedger.Get(ledger.OnTheWay, item));
		}
	}
}
