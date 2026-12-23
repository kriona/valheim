using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// A city's treasury, the Shop's two treasure chests and two coin chests (see CITIES.md's Merchant) - its quests go
	/// for coins only until one coin chest is full, about 32,000 coins, and to sell its excess and treasure only until
	/// both are - its treasure once the treasure chests are full, keeping 10 each of rubies, amber, amber pearls and
	/// silver necklaces
	/// </summary>
	internal static class CityTreasury
	{
		/// <summary>
		/// The Shop's design name, as CityChests.Roles has it
		/// </summary>
		internal const string Building = "Shop";

		/// <summary>
		/// The Shop's treasure chests and coin chests, by their place among its chests (see CityChests.RoleName) - a
		/// treasure chest and a coin chest on each level, bottom up
		/// </summary>
		internal static readonly int[] TreasureChests = { 0, 2 };
		internal static readonly int[] CoinChests = { 1, 3 };

		/// <summary>
		/// How many coins a coin chest holds - a black metal chest's 32 slots of a stack of 999
		/// </summary>
		internal const int CoinChestHolds = 32 * 999;

		/// <summary>
		/// How many of each of the treasures the Shop keeps the city holds back when it sells
		/// </summary>
		internal const int KeptEach = 10;
		private static readonly HashSet<string> Kept = new HashSet<string> { "Ruby", "Amber", "AmberPearl", "SilverNecklace" };

		/// <summary>
		/// Checks whether a city's quests still go for coins - until one coin chest is full
		/// </summary>
		/// <param name="coins">The coins in the city's chests</param>
		/// <returns>True when they do</returns>
		internal static bool GoesForCoins(int coins)
		{
			return(coins < CoinChestHolds);
		}

		/// <summary>
		/// Checks whether a city still sends out Sell quests, for its excess or its treasure - until both coin chests are
		/// full
		/// </summary>
		/// <param name="coins">The coins in the city's chests</param>
		/// <returns>True when it does</returns>
		internal static bool GoesToSell(int coins)
		{
			return(coins < CoinChestHolds * CoinChests.Length);
		}

		/// <summary>
		/// Checks whether the Merchant goes to sell a city's treasure - once the treasure chests are full, until both
		/// coin chests are (see GoesToSell)
		/// </summary>
		/// <param name="treasureFull">Whether the treasure chests are full</param>
		/// <param name="coins">The coins in the city's chests</param>
		/// <returns>True when they do</returns>
		internal static bool Sells(bool treasureFull, int coins)
		{
			return(treasureFull && GoesToSell(coins));
		}

		/// <summary>
		/// Works out how many of a treasure a city sells of what its chests hold - all but KeptEach of the treasures the
		/// Shop keeps, and all of any other
		/// </summary>
		/// <param name="prefab">The treasure's prefab name</param>
		/// <param name="held">How many the chests hold</param>
		/// <returns>How many it sells</returns>
		internal static int ToSell(string prefab, int held)
		{
			return(Kept.Contains(prefab) ? System.Math.Max(0, held - KeptEach) : held);
		}
	}
}
