namespace VikingVillages
{
	/// <summary>
	/// What a city's Merchant sells a wandering trader in their deal (see VillageLife.SettleCityDeal) - its treasure but
	/// what its treasury keeps (see CityTreasury.ToSell) and its excess (see CityExcess.Excess), in whole sets
	/// </summary>
	internal static class CityTraderDeal
	{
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
		/// <returns>How many</returns>
		internal static int ExcessSale(string prefab, int held, int maxStack, int set)
		{
			return(WholeSets(CityExcess.Excess(prefab, held, maxStack), set));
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
