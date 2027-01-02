using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The rules of a city's trips to the Bog Witch for the spice its feasts take (see QUESTS.md's Buying Spice) - which
	/// spice, when it goes, how much it buys, and the coins only spice may spend
	/// </summary>
	/// <remarks>
	/// She sells players the Plains spice only once Yagluth is dead, the Mistlands' once the Queen is, the Ashlands' once
	/// Fader is and the Deep North's once its boss is, which the vikings' trips don't wait for
	/// </remarks>
	internal static class CitySpice
	{
		/// <summary>
		/// The spice a kind of city's feasts take - the quest that buys it, its prefab name, the spice below which a city
		/// goes for more ahead of its other quests, 3 days of it, how much such a trip brings it up to, a week of it, and
		/// how much a city with more than StockpileCoins coins buys up to, 20 days of it
		/// </summary>
		internal struct Feasts
		{
			public QuestKind Trip;
			public string Item;
			public int LowAt;
			public int Week;
			public int Stockpile;
		}

		/// <summary>
		/// The spice a Plains city stockpiles, a full stack, which its Bakery's chest keeps
		/// </summary>
		internal const int Stockpile = 100;

		/// <summary>
		/// A Plains city's spice, 5 or so a day, and a harbor's, an Ashlands city's and a Deep North city's, 2 a day
		/// </summary>
		internal static readonly Feasts Plains = new Feasts { Trip = QuestKind.BuySpice, Item = ResourceBook.Spice, LowAt = 16, Week = 40, Stockpile = Stockpile };
		internal static readonly Feasts Mistlands = new Feasts { Trip = QuestKind.BuyMistlandsSpice, Item = ResourceBook.MistlandsSpice, LowAt = 6, Week = 14, Stockpile = 40 };
		internal static readonly Feasts Ashlands = new Feasts { Trip = QuestKind.BuyAshlandsSpice, Item = ResourceBook.AshlandsSpice, LowAt = 6, Week = 14, Stockpile = 40 };
		internal static readonly Feasts DeepNorth = new Feasts { Trip = QuestKind.BuyDeepNorthSpice, Item = ResourceBook.DeepNorthSpice, LowAt = 6, Week = 14, Stockpile = 40 };

		/// <summary>
		/// The coins past which a city stockpiles spice, and the fewest sets a trip for that is worth
		/// </summary>
		internal const int StockpileCoins = 2000;
		internal const int StockpileSetsLeast = 4;

		/// <summary>
		/// The coins a city keeps back for spice alone, beside those it keeps for food (see CityBuying.CoinReserve) - the
		/// next 3 sets of a Plains city's at the Bog Witch's 160 each, 2 of a harbor's at 180, 2 of an Ashlands city's at 200
		/// or 2 of a Deep North city's at 220
		/// </summary>
		internal const int CoinReserve = 480;

		/// <summary>
		/// Gets the spice a kind of city's feasts take
		/// </summary>
		/// <param name="city">The kind of city, one of CityKind.All</param>
		/// <returns>The spice</returns>
		internal static Feasts For(CityKind city)
		{
			if (city == CityKind.Ashlands)
			{
				return(Ashlands);
			}
			if (city == CityKind.DeepNorth)
			{
				return(DeepNorth);
			}
			return((city == CityKind.Mistlands) ? Mistlands : Plains);
		}

		/// <summary>
		/// Gets the spice a quest buys
		/// </summary>
		/// <param name="trip">The quest, one that buys spice (see IsTrip)</param>
		/// <returns>The spice</returns>
		internal static Feasts BoughtBy(QuestKind trip)
		{
			return(For(System.Array.Find(CityKind.All, (CityKind city) => For(city).Trip == trip)));
		}

		/// <summary>
		/// Checks whether a quest buys spice for a city's feasts
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>True when it does</returns>
		internal static bool IsTrip(QuestKind kind)
		{
			return(System.Array.Exists(CityKind.All, (CityKind city) => For(city).Trip == kind));
		}

		/// <summary>
		/// Works out how many sets of spice a city short of it buys - as many as bring it up to a week's that its whole
		/// purse pays for, the coins it keeps back for food among them
		/// </summary>
		/// <param name="spice">The spice its feasts take</param>
		/// <param name="held">The spice the city has</param>
		/// <param name="stack">How much spice makes a set</param>
		/// <param name="price">What a set costs, in coins</param>
		/// <param name="purse">What the city's coins and spare treasure are worth</param>
		/// <returns>How many sets, 0 while it isn't low or can't pay for one</returns>
		internal static int SetsNeeded(Feasts spice, int held, int stack, int price, int purse)
		{
			if (held >= spice.LowAt || stack <= 0 || price <= 0)
			{
				return(0);
			}
			int wanted = (spice.Week - held + stack - 1) / stack;
			return(System.Math.Min(wanted, System.Math.Max(0, purse) / price));
		}

		/// <summary>
		/// Works out how many sets of spice a city with plenty of coins stockpiles - as many whole sets as fit under its
		/// stockpile that its purse pays for past what it keeps back for spice and food
		/// </summary>
		/// <param name="spice">The spice its feasts take</param>
		/// <param name="held">The spice the city has</param>
		/// <param name="stack">How much spice makes a set</param>
		/// <param name="price">What a set costs, in coins</param>
		/// <param name="coins">The coins the city has</param>
		/// <param name="purse">What its coins and spare treasure are worth</param>
		/// <returns>How many sets, 0 with StockpileCoins or fewer or when it comes to fewer than StockpileSetsLeast</returns>
		internal static int SetsToStockpile(Feasts spice, int held, int stack, int price, int coins, int purse)
		{
			if (coins <= StockpileCoins || stack <= 0 || price <= 0)
			{
				return(0);
			}
			int sets = System.Math.Min((spice.Stockpile - held) / stack, (purse - CoinReserve - CityBuying.CoinReserve) / price);
			return((sets >= StockpileSetsLeast) ? sets : 0);
		}

		/// <summary>
		/// Checks whether a city goes for coins for its next spice ahead of its other quests - while its whole purse is
		/// worth less than CoinReserve
		/// </summary>
		/// <param name="purse">What the city's coins and spare treasure are worth</param>
		/// <returns>True when it does</returns>
		internal static bool NeedsCoins(int purse)
		{
			return(purse < CoinReserve);
		}

		/// <summary>
		/// Works out the coins a city may spend on anything but spice
		/// </summary>
		/// <param name="coins">The coins it has, or what its coins and treasure are worth</param>
		/// <returns>The coins past CoinReserve</returns>
		internal static int PastReserve(int coins)
		{
			return(System.Math.Max(0, coins - CoinReserve));
		}

		/// <summary>
		/// Works out what a city may take along to pay for anything but spice - its purse less CoinReserve, kept in coins
		/// first and then in treasure
		/// </summary>
		/// <param name="purse">The coins and treasure the city can spend, by prefab name</param>
		/// <param name="valueOf">What a piece of each treasure sells for</param>
		/// <returns>What it may take, by prefab name</returns>
		internal static Dictionary<string, int> PastReserve(Dictionary<string, int> purse, System.Func<string, int> valueOf)
		{
			Dictionary<string, int> left = new Dictionary<string, int>(purse);
			foreach (KeyValuePair<string, int> kept in HaldorTrade.Payment(CoinReserve, purse, valueOf))
			{
				left[kept.Key] -= kept.Value;
				if (left[kept.Key] <= 0)
				{
					left.Remove(kept.Key);
				}
			}
			return(left);
		}
	}
}
