namespace VikingVillages
{
	/// <summary>
	/// What a city's Vikings living in the barracks take from its chest of delivered food on waking (see CITIES.md's
	/// Jobs) - their own diet's foods, to eat through the day without going back for them, and healing meads to drink
	/// in a fight
	/// </summary>
	internal static class CityRestock
	{
		/// <summary>
		/// The barracks' chest of delivered food and mead they restock from (see CityChests)
		/// </summary>
		internal static readonly string ChestRole = CityDesigns.BarracksName + ":3";

		/// <summary>
		/// How many of each of its diet's foods a viking keeps, and how many healing meads
		/// </summary>
		internal const int FoodKept = 2;
		internal const int MeadKept = 2;

		/// <summary>
		/// The healing mead it keeps
		/// </summary>
		internal const string Mead = "MeadHealthMedium";

		/// <summary>
		/// Works out how many of an item a viking keeps - each food of its diet and the healing mead
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="npc">Whether it's an NPC viking</param>
		/// <returns>How many, 0 for anything it doesn't keep</returns>
		internal static int Kept(string prefab, bool npc)
		{
			if (prefab == Mead)
			{
				return(MeadKept);
			}
			return(CityFood.InDiet(prefab, npc) ? FoodKept : 0);
		}

		/// <summary>
		/// Works out how many of an item a viking takes, short of what it keeps
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="npc">Whether it's an NPC viking</param>
		/// <param name="carried">How many of it the viking has of its own</param>
		/// <param name="inChest">How many the chest holds</param>
		/// <returns>How many it takes</returns>
		internal static int Wanted(string prefab, bool npc, int carried, int inChest)
		{
			return(UnityEngine.Mathf.Clamp(Kept(prefab, npc) - carried, 0, inChest));
		}
	}
}
