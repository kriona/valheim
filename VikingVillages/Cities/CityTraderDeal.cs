namespace VikingVillages
{
	/// <summary>
	/// What a city's Merchant sells a wandering trader in their deal (see VillageLife.SettleCityDeal) - its treasure but
	/// what its treasury keeps (see CityTreasury.ToSell), the idols and surtling cores kept with it (see LootSale), its
	/// boss items (see BossItems.Sells), its excess (see CityExcess.Excess), its fine wood and core wood past half
	/// their chests (see WoodSale), the trophies it has no use for (see TrophySale) and the food past half its chests, its
	/// meals only while it has food enough (see FoodSale)
	/// </summary>
	internal static class CityTraderDeal
	{
		/// <summary>
		/// The start of every protection and battle idol's prefab name
		/// </summary>
		private const string IdolPrefix = "Upgrader";

		/// <summary>
		/// Checks whether an item is a protection or battle idol, which a village or city keeps none of, since its vikings
		/// have no use for them
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool IsIdol(string prefab)
		{
			return(prefab.StartsWith(IdolPrefix, System.StringComparison.Ordinal));
		}

		/// <summary>
		/// Checks whether an item is loot the Shop's treasure chests keep to sell a wandering trader, besides treasure - a
		/// protection or battle idol or a surtling core. The city never buys any of it
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool LootStock(string prefab)
		{
			return(prefab == CityFireworks.SurtlingCore || IsIdol(prefab));
		}

		/// <summary>
		/// Works out how many of its idols or surtling cores the city sells (see LootStock) - all past what a village keeps
		/// too (see TraderVillage.Kept)
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="held">How many the city's chests hold</param>
		/// <param name="maxStack">How many make a stack</param>
		/// <returns>How many</returns>
		internal static int LootSale(string prefab, int held, int maxStack)
		{
			return(TraderVillage.Surplus(held, TraderVillage.Kept(prefab, false, maxStack)));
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
		/// more. It sells none of what no chest keeps by name, and no meals while it's low on food. What's
		/// left of its crops is never under what the Merchant buys them up to (see CityBuying.Wanted), nor under what a
		/// quest buys barley up to (see FoodTrade.BarleyToBuy)
		/// </summary>
		/// <param name="prefab">The food's prefab name</param>
		/// <param name="held">How many the city's chests hold</param>
		/// <param name="capacity">How many the chests that keep it by name keep at most</param>
		/// <param name="reserve">How many its fields hold back to plant with (see VillageLife.FieldHeld)</param>
		/// <param name="foodLow">Whether the city is low on food (see CityFood.Of)</param>
		/// <returns>How many</returns>
		internal static int FoodSale(string prefab, int held, int capacity, int reserve, bool foodLow)
		{
			if (capacity <= 0 || (foodLow && System.Array.IndexOf(Crops, prefab) < 0))
			{
				return(0);
			}
			return(TraderVillage.Surplus(held, System.Math.Max(reserve, (int)(capacity * CityBuying.FillShare))));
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
		/// Dvergr envoy (see CityEnvoyTrade.Excess), past half of what the chests that keep it by name keep
		/// </summary>
		/// <param name="prefab">The wood's prefab name</param>
		/// <param name="held">How many the city's chests hold</param>
		/// <param name="capacity">How many the chests that keep it by name keep at most</param>
		/// <param name="maxStack">How many make a stack</param>
		/// <returns>How many</returns>
		internal static int WoodSale(string prefab, int held, int capacity, int maxStack)
		{
			return(CityEnvoyTrade.Excess(prefab, held, capacity, maxStack, false, 0));
		}

		/// <summary>
		/// Works out how many of a trophy the city sells - all past the most any one thing it makes takes, or past what it
		/// summons Eikthyr with when that's more (see TraderVillage.KeptTrophies), and never a boss's (see
		/// QuestLoot.BossTrophies)
		/// </summary>
		/// <param name="prefab">The trophy's prefab name</param>
		/// <param name="held">How many the city's chests hold</param>
		/// <param name="needed">The most of it any one thing the city makes takes (see VillageLife.TrophyNeeds)</param>
		/// <returns>How many</returns>
		internal static int TrophySale(string prefab, int held, int needed)
		{
			if (System.Array.IndexOf(QuestLoot.BossTrophies, prefab) >= 0)
			{
				return(0);
			}
			return(TraderVillage.Surplus(held, System.Math.Max(needed, TraderVillage.Kept(prefab, true, 1))));
		}

		/// <summary>
		/// The most stacks of each item a wandering trader buys from a village or city in one visit, however many deals
		/// they strike - what players sell doesn't count toward it
		/// </summary>
		internal const int VisitStacks = 4;

		/// <summary>
		/// Holds a sale to what the trader still buys of an item this visit (see VisitStacks) - any number of it that pays
		/// at least a coin (see TraderAmounts.LeastSale)
		/// </summary>
		/// <param name="count">How many the village or city would sell</param>
		/// <param name="bought">How many the trader has bought from it this visit</param>
		/// <param name="maxStack">How many make a stack</param>
		/// <param name="set">How many the trader's price is for</param>
		/// <param name="price">What the trader pays for a set</param>
		/// <returns>How many</returns>
		internal static int VisitSale(int count, int bought, int maxStack, int set, int price)
		{
			int sold = System.Math.Min(count, VisitStacks * System.Math.Max(1, maxStack) - bought);
			return((sold >= TraderAmounts.LeastSale(set, price)) ? sold : 0);
		}
	}
}
