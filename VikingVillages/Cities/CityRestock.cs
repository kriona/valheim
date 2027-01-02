namespace VikingVillages
{
	/// <summary>
	/// What a city's Vikings take from their home's food chests on waking (see CITIES.md's Jobs) - the day's food of
	/// their own diet, to eat through the day without going back to a chest for it, and healing and stamina meads
	/// to drink when it needs them (see MeadRules)
	/// </summary>
	internal static class CityRestock
	{
		/// <summary>
		/// How many healing meads a viking keeps
		/// </summary>
		internal const int MeadKept = 2;

		/// <summary>
		/// How many stamina meads a viking keeps
		/// </summary>
		internal const int StaminaMeadKept = 1;

		/// <summary>
		/// Checks whether a viking restocks from a chest in its home - one food and mead are delivered to (see
		/// CityDeliveries.Destinations), or one they're delivered from, which keeps the Chef's, Baker's and Brewer's own
		/// </summary>
		/// <param name="role">The chest's role's name (see CityChests.RoleName)</param>
		/// <returns>True when it does</returns>
		internal static bool RestocksFrom(string role)
		{
			return(role != null && (System.Array.IndexOf(CityDeliveries.Destinations, role) >= 0 || CityDeliveries.Sources.ContainsValue(role)));
		}

		/// <summary>
		/// Works out how many of an item a viking keeps - a day's worth of each food of its diet, eating each again once
		/// it's 60% worn off (see CityFood.MealsPerDay), MeadKept healing meads, medium ones in a Plains city and major ones in any other, and
		/// StaminaMeadKept medium stamina meads
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="npc">Whether it's an NPC viking</param>
		/// <param name="dayLength">How long a day lasts, in seconds</param>
		/// <param name="burnTime">How long the item lasts as a food, in seconds, or 0 for one that isn't a food</param>
		/// <param name="diet">The city's diet</param>
		/// <param name="mage">Whether it's a mage, who past the Plains keeps a mage's foods instead (see CityMageFood.Takes)</param>
		/// <returns>How many, 0 for anything it doesn't keep</returns>
		internal static int Kept(string prefab, bool npc, float dayLength, float burnTime, CityFood.Diet diet, bool mage = false)
		{
			bool plains = CityFood.OnPlainsDiet(diet);
			if (prefab == (plains ? CityBrewing.HealingMead : CityBrewing.HarborHealingMead))
			{
				return(MeadKept);
			}
			if (prefab == CityBrewing.StaminaMead)
			{
				return(StaminaMeadKept);
			}
			bool eats = ((mage && !plains) ? CityMageFood.Takes(prefab, diet) : CityFood.InDiet(prefab, npc, diet));
			return(eats ? UnityEngine.Mathf.CeilToInt(CityFood.MealsPerDay(dayLength, new[] { burnTime })) : 0);
		}

		/// <summary>
		/// Works out how many of an item a viking takes, short of what it keeps
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="npc">Whether it's an NPC viking</param>
		/// <param name="dayLength">How long a day lasts, in seconds</param>
		/// <param name="burnTime">How long the item lasts as a food, in seconds, or 0 for one that isn't a food</param>
		/// <param name="carried">How many of it the viking has of its own</param>
		/// <param name="inChest">How many the chest holds</param>
		/// <param name="diet">The city's diet</param>
		/// <param name="mage">Whether it's a mage (see Kept)</param>
		/// <returns>How many it takes</returns>
		internal static int Wanted(string prefab, bool npc, float dayLength, float burnTime, int carried, int inChest, CityFood.Diet diet, bool mage = false)
		{
			return(UnityEngine.Mathf.Clamp(Kept(prefab, npc, dayLength, burnTime, diet, mage) - carried, 0, inChest));
		}
	}
}
