using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The rules of a city's trips to the Bog Witch for the spice its Plains feasts take (see QUESTS.md's Buying Spice) -
	/// when it goes, how much it buys, and the coins only spice may spend
	/// </summary>
	/// <remarks>
	/// She sells players the spice only once Yagluth is dead, which the vikings' trips don't wait for
	/// </remarks>
	internal static class CitySpice
	{
		/// <summary>
		/// The spice below which a city goes for more ahead of its other quests, 3 days of it, and how much such a trip
		/// brings it up to, a week of it
		/// </summary>
		internal const int LowAt = 16;
		internal const int Week = 40;

		/// <summary>
		/// The spice a city with more than StockpileCoins coins buys up to, a full stack, and the fewest sets a trip for
		/// that is worth
		/// </summary>
		internal const int Stockpile = 100;
		internal const int StockpileCoins = 2000;
		internal const int StockpileSetsLeast = 4;

		/// <summary>
		/// The coins a city keeps back for spice alone, beside those it keeps for food (see CityBuying.CoinReserve) - the
		/// next 3 sets at the Bog Witch's 160 each
		/// </summary>
		internal const int CoinReserve = 480;

		/// <summary>
		/// Works out how many sets of spice a city short of it buys - as many as bring it up to Week that its whole purse
		/// pays for, the coins it keeps back for food among them
		/// </summary>
		/// <param name="held">The spice the city has</param>
		/// <param name="stack">How much spice makes a set</param>
		/// <param name="price">What a set costs, in coins</param>
		/// <param name="purse">What the city's coins and spare treasure are worth</param>
		/// <returns>How many sets, 0 while it has LowAt or more or can't pay for one</returns>
		internal static int SetsNeeded(int held, int stack, int price, int purse)
		{
			if (held >= LowAt || stack <= 0 || price <= 0)
			{
				return(0);
			}
			int wanted = (Week - held + stack - 1) / stack;
			return(System.Math.Min(wanted, System.Math.Max(0, purse) / price));
		}

		/// <summary>
		/// Works out how many sets of spice a city with plenty of coins stockpiles - as many whole sets as fit under
		/// Stockpile that its purse pays for past what it keeps back for spice and food
		/// </summary>
		/// <param name="held">The spice the city has</param>
		/// <param name="stack">How much spice makes a set</param>
		/// <param name="price">What a set costs, in coins</param>
		/// <param name="coins">The coins the city has</param>
		/// <param name="purse">What its coins and spare treasure are worth</param>
		/// <returns>How many sets, 0 with StockpileCoins or fewer or when it comes to fewer than StockpileSetsLeast</returns>
		internal static int SetsToStockpile(int held, int stack, int price, int coins, int purse)
		{
			if (coins <= StockpileCoins || stack <= 0 || price <= 0)
			{
				return(0);
			}
			int sets = System.Math.Min((Stockpile - held) / stack, (purse - CoinReserve - CityBuying.CoinReserve) / price);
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
