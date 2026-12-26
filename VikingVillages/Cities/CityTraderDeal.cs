namespace VikingVillages
{
	/// <summary>
	/// What a city's Merchant sells a wandering trader in their deal (see VillageLife.SettleCityDeal) - its treasure but
	/// what its treasury keeps (see CityTreasury.ToSell), the idols, surtling cores and fuling totems kept with it (see
	/// LootSale), its excess (see CityExcess.Excess), its fine wood and core wood past half their chests (see WoodSale),
	/// the trophies it has no use for (see TrophySale) and the food past half its chests, its meals only while it has
	/// food enough (see FoodSale), in whole sets
	/// </summary>
	internal static class CityTraderDeal
	{
		/// <summary>
		/// The start of every protection and battle idol's prefab name, and the fuling totem's prefab name
		/// </summary>
		private const string IdolPrefix = "Upgrader";
		private const string TotemPrefab = "GoblinTotem";

		/// <summary>
		/// How many surtling cores the city keeps - one for its fireworks' finale (see CityFireworks.PickFinale), and
		/// enough to build back a smelter, kiln or blast furnace, which each take 5
		/// </summary>
		internal const int CoresKept = 5;

		/// <summary>
		/// Checks whether an item is loot the Shop's treasure chests keep to sell a wandering trader, besides treasure - a
		/// protection or battle idol, a surtling core or a fuling totem. The city never buys any of it
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool LootStock(string prefab)
		{
			return(prefab == CityFireworks.SurtlingCore || prefab == TotemPrefab || prefab.StartsWith(IdolPrefix, System.StringComparison.Ordinal));
		}

		/// <summary>
		/// Works out how many of its idols, surtling cores or fuling totems the city sells (see LootStock) - all of them but
		/// CoresKept of the cores, in whole sets
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="held">How many the city's chests hold</param>
		/// <param name="set">How many make a set</param>
		/// <returns>How many</returns>
		internal static int LootSale(string prefab, int held, int set)
		{
			return(WholeSets(held - ((prefab == CityFireworks.SurtlingCore) ? CoresKept : 0), set));
		}

		/// <summary>
		/// Works out how many of a treasure the city sells - what its treasury doesn't keep, in whole sets
		/// </summary>
		/// <param name="prefab">The treasure's prefab name</param>
		/// <param name="held">How many the city's chests hold</param>
		/// <param name="set">How many make a set</param>
		/// <returns>How many</returns>
		internal static int TreasureSale(string prefab, int held, int set)
		{
			return(WholeSets(CityTreasury.ToSell(prefab, held), set));
		}

		/// <summary>
		/// Works out how many of anything but treasure the city sells - its excess, in whole sets
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="held">How many the city's chests hold</param>
		/// <param name="maxStack">How many make a stack</param>
		/// <param name="set">How many make a set</param>
		/// <param name="woodKept">The most wood the chests keeping it keep (see CityExcess.Kept)</param>
		/// <returns>How many</returns>
		internal static int ExcessSale(string prefab, int held, int maxStack, int set, int woodKept)
		{
			return(WholeSets(CityExcess.Excess(prefab, held, maxStack, woodKept), set));
		}

		/// <summary>
		/// The crops the city sells even while it's low on food (see FoodSale)
		/// </summary>
		private static readonly string[] Crops = { "Barley", "Onion" };

		/// <summary>
		/// Checks whether an item is food the city sells - its meals, and the barley and onions they're made from (see
		/// TraderStock.CityFoodBought)
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool FoodStock(string prefab)
		{
			return(System.Array.IndexOf(TraderStock.CityFoodBought, prefab) >= 0);
		}

		/// <summary>
		/// Works out how many of its meals, barley or onions the city sells (see FoodStock) - what its chests hold past
		/// half of what the chests that keep it by name keep, or past what its fields hold back to plant with when that's
		/// more, in whole sets. It sells none of what no chest keeps by name, and no meals while it's low on food. What's
		/// left of its crops is never under what the Merchant buys them up to (see CityBuying.Wanted), nor under what a
		/// quest buys barley up to (see FoodTrade.BarleyToBuy)
		/// </summary>
		/// <param name="prefab">The food's prefab name</param>
		/// <param name="held">How many the city's chests hold</param>
		/// <param name="capacity">How many the chests that keep it by name keep at most</param>
		/// <param name="reserve">How many its fields hold back to plant with (see VillageLife.FieldHeld)</param>
		/// <param name="foodLow">Whether the city is low on food (see CityFood.Of)</param>
		/// <param name="set">How many make a set</param>
		/// <returns>How many</returns>
		internal static int FoodSale(string prefab, int held, int capacity, int reserve, bool foodLow, int set)
		{
			if (capacity <= 0 || (foodLow && System.Array.IndexOf(Crops, prefab) < 0))
			{
				return(0);
			}
			return(WholeSets(held - System.Math.Max(reserve, (int)(capacity * CityBuying.FillShare)), set));
		}

		/// <summary>
		/// Checks whether an item is the fine wood or core wood the city sells (see TraderStock.CityWoodBought)
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool WoodStock(string prefab)
		{
			return(System.Array.IndexOf(TraderStock.CityWoodBought, prefab) >= 0);
		}

		/// <summary>
		/// Works out how much of its fine wood or core wood the city sells (see WoodStock) - what it has in excess for the
		/// Dvergr envoy (see CityEnvoyTrade.Excess), past half of what the chests that keep it by name keep, in whole sets
		/// </summary>
		/// <param name="prefab">The wood's prefab name</param>
		/// <param name="held">How many the city's chests hold</param>
		/// <param name="capacity">How many the chests that keep it by name keep at most</param>
		/// <param name="maxStack">How many make a stack</param>
		/// <param name="set">How many make a set</param>
		/// <returns>How many</returns>
		internal static int WoodSale(string prefab, int held, int capacity, int maxStack, int set)
		{
			return(WholeSets(CityEnvoyTrade.Excess(prefab, held, capacity, maxStack, false, 0), set));
		}

		/// <summary>
		/// Works out how many of a trophy the city sells - all past the most any one thing it makes takes, or past what it
		/// summons Eikthyr with when that's more (see TraderVillage.KeptTrophies), in whole sets, and never a boss's (see
		/// QuestLoot.BossTrophies)
		/// </summary>
		/// <param name="prefab">The trophy's prefab name</param>
		/// <param name="held">How many the city's chests hold</param>
		/// <param name="needed">The most of it any one thing the city makes takes (see VillageLife.TrophyNeeds)</param>
		/// <param name="set">How many make a set</param>
		/// <returns>How many</returns>
		internal static int TrophySale(string prefab, int held, int needed, int set)
		{
			if (System.Array.IndexOf(QuestLoot.BossTrophies, prefab) >= 0)
			{
				return(0);
			}
			return(WholeSets(held - System.Math.Max(needed, TraderVillage.Kept(prefab, true, 1)), set));
		}

		/// <summary>
		/// The most stacks of each item a wandering trader buys from a city in one visit, however many deals they strike
		/// </summary>
		internal const int VisitStacks = 2;

		/// <summary>
		/// Holds a sale to what the trader still buys of an item this visit (see VisitStacks), in whole sets
		/// </summary>
		/// <param name="count">How many the city would sell</param>
		/// <param name="bought">How many the trader has bought from the city this visit</param>
		/// <param name="maxStack">How many make a stack</param>
		/// <param name="set">How many make a set</param>
		/// <returns>How many</returns>
		internal static int VisitSale(int count, int bought, int maxStack, int set)
		{
			return(WholeSets(System.Math.Min(count, VisitStacks * System.Math.Max(1, maxStack) - bought), set));
		}

		/// <summary>
		/// Rounds a count down to whole sets
		/// </summary>
		/// <param name="count">The count</param>
		/// <param name="set">How many make a set</param>
		/// <returns>The count in whole sets, never below 0</returns>
		internal static int WholeSets(int count, int set)
		{
			int each = System.Math.Max(1, set);
			return(System.Math.Max(0, count) / each * each);
		}
	}
}
