using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What a harbor's Merchants sell a wandering trader besides what every city does (see CityTraderDeal) - the spare
	/// finds of its mine raids and hunts, its spare sap, and its spare raw meat and fish (see MISTLANDS_CITIES.md's
	/// Sell). Only a trader from the Mistlands buys most of it
	/// </summary>
	internal static class HarborSales
	{
		/// <summary>
		/// The trophy a harbor keeps some of for a trinket, and how many
		/// </summary>
		internal const string SeekerTrophy = "TrophySeeker";
		internal const int SeekerTrophiesKept = 2;

		/// <summary>
		/// The prefab name of the carapace, which the Smithy has a chest for (see CityChests.CarapaceChest)
		/// </summary>
		internal const string Carapace = "Carapace";

		/// <summary>
		/// How many of each find a harbor keeps, on top of what its goal has set aside
		/// </summary>
		private static readonly Dictionary<string, int> Finds = new Dictionary<string, int>
		{
			{ Carapace, 150 },
			{ SapExtractors.Sap, SapExtractors.Kept },
			{ HarborMines.RoyalJelly, HarborMines.KeptOf(HarborMines.RoyalJelly) },
			{ "Mandible", 20 },
			{ "BlackCore", 15 },
			{ HarborMines.BloodClot, HarborMines.KeptOf(HarborMines.BloodClot) },
			{ SpireHooks.Hook, 2 }
		};

		/// <summary>
		/// The raw meat and fish a harbor keeps half a chest of each of
		/// </summary>
		private static readonly string[] RawFood = { "BugMeat", "HareMeat", "FishRaw" };

		/// <summary>
		/// Checks whether an item is one of the finds, meats or fish a harbor sells
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool Stock(string prefab)
		{
			return(Finds.ContainsKey(prefab) || IsRawFood(prefab));
		}

		/// <summary>
		/// Checks whether an item is the raw meat or fish a harbor sells
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool IsRawFood(string prefab)
		{
			return(System.Array.IndexOf(RawFood, prefab) >= 0);
		}

		/// <summary>
		/// Works out how many of an item a harbor sells (see Stock) - what its chests hold past what it keeps and what its
		/// goal has set aside, and no meat or fish while it's low on food
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="held">How many the harbor's chests hold</param>
		/// <param name="aside">How many its goal has set aside (see VillageLife.GoalSetAside)</param>
		/// <param name="maxStack">How many make a stack</param>
		/// <param name="foodLow">Whether the harbor is low on food (see CityFood.Of)</param>
		/// <returns>How many, 0 for what isn't one of Stock</returns>
		internal static int Sale(string prefab, int held, int aside, int maxStack, bool foodLow)
		{
			if (Finds.TryGetValue(prefab, out int kept))
			{
				return(TraderVillage.Surplus(held, kept + aside));
			}
			if (!IsRawFood(prefab) || foodLow)
			{
				return(0);
			}
			return(TraderVillage.Surplus(held, CityExcess.HalfChestStacks * System.Math.Max(1, maxStack) + aside));
		}

		/// <summary>
		/// Works out how many of a trophy a harbor keeps - SeekerTrophiesKept of the seeker's and what its goal has set
		/// aside, or the most any one thing takes when that's more
		/// </summary>
		/// <param name="prefab">The trophy's prefab name</param>
		/// <param name="needed">The most of it any one thing the harbor makes takes (see VillageLife.TrophyNeeds)</param>
		/// <param name="aside">How many its goal has set aside (see VillageLife.GoalSetAside)</param>
		/// <returns>How many</returns>
		internal static int TrophiesKept(string prefab, int needed, int aside)
		{
			return((prefab == SeekerTrophy) ? System.Math.Max(needed, SeekerTrophiesKept + aside) : needed);
		}
	}
}
