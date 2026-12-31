using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// A city's treasury, the Shop's two treasure chests and three coin chests (see PLAINS_CITIES.md's Buildings) - its
	/// quests go for coins only until one coin chest is full, about 24,000 coins, and to sell its excess and treasure only until
	/// all of them are - its treasure once the treasure chests are full, keeping 10 each of rubies, amber, amber pearls and
	/// silver necklaces
	/// </summary>
	internal static class CityTreasury
	{
		/// <summary>
		/// The Shop's design name, as CityChests.Roles has it
		/// </summary>
		internal const string Building = "Shop";

		/// <summary>
		/// The Shop's treasure chests and coin chests, by their place among its roles (see CityChests.RoleName)
		/// </summary>
		internal static readonly int[] TreasureChests = { 0, 1 };
		internal static readonly int[] CoinChests = { 2, 3, 4 };

		/// <summary>
		/// How many coins a coin chest holds - a reinforced chest's 24 slots of a stack of 999
		/// </summary>
		internal const int CoinChestHolds = 24 * 999;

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
		/// Checks whether a city still sends out Sell quests, for its excess or its treasure - until every coin chest is
		/// full
		/// </summary>
		/// <param name="coins">The coins in the city's chests</param>
		/// <returns>True when it does</returns>
		internal static bool GoesToSell(int coins)
		{
			return(coins < CoinChestHolds * CoinChests.Length);
		}

		/// <summary>
		/// Checks whether the Merchant goes to sell a city's treasure - once the treasure chests are full, until every
		/// coin chest is (see GoesToSell)
		/// </summary>
		/// <param name="treasureFull">Whether the treasure chests are full</param>
		/// <param name="coins">The coins in the city's chests</param>
		/// <returns>True when they do</returns>
		internal static bool Sells(bool treasureFull, int coins)
		{
			return(treasureFull && GoesToSell(coins));
		}

		/// <summary>
		/// Works out how many of some coins a city was paid its coin chests can take, past those its vikings already carry
		/// there - or of anything else, the chests that store it (see VillageLife.KeepRoom)
		/// </summary>
		/// <param name="coins">The coins it was paid</param>
		/// <param name="room">How many the chests have room for</param>
		/// <param name="coming">How many its vikings carry there</param>
		/// <returns>How many, from none to all of them</returns>
		internal static int Stores(int coins, int room, int coming)
		{
			return(System.Math.Max(0, System.Math.Min(coins, room - coming)));
		}

		/// <summary>
		/// Works out how many of the coins a viking brings home from a quest a city has no use for - those its coin chests
		/// can't take, but never more than the quest earned, since the rest are coins it took along from the chests
		/// </summary>
		/// <param name="brought">The coins it brings home</param>
		/// <param name="stored">How many of them the coin chests can take (see Stores)</param>
		/// <param name="spent">The coins it took along and used</param>
		/// <returns>How many</returns>
		internal static int LostOfQuest(int brought, int stored, int spent)
		{
			return(System.Math.Max(0, System.Math.Min(brought - stored, brought - spent)));
		}

		/// <summary>
		/// Checks whether an item is never carried out of a village to be thrown away - a city's coins, which lie where
		/// they are until a coin chest has room for them
		/// </summary>
		/// <param name="city">Whether the village is a city</param>
		/// <param name="prefab">The item's prefab name, or null</param>
		/// <returns>True when it isn't</returns>
		internal static bool StaysInCity(bool city, string prefab)
		{
			return(city && prefab == ResourceBook.Coins);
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
