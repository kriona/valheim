using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The farm tools a city keeps (see CITIES.md's Farmer) - each Farmhouse, one to each farm, keeps 4 scythes, 5
	/// cultivators and a butcher knife, which a new city's Farmhouses start with. When the city has fewer of one than its
	/// Farmhouses keep between them - one lost, or never made - its goal is making another (see
	/// VillageLife.CityToolStep), which the Smith crafts and takes to the Farmhouse short of it
	/// </summary>
	internal static class CityTools
	{
		/// <summary>
		/// How many of each farm tool a Farmhouse keeps - a scythe for each of its 2 Farmers, one for the Weaver and one
		/// anyone may use, and a cultivator for each of its 2 Farmers, one for its Farm Guard, one for the Weaver and one
		/// for the vikings helping in the fields, like those farming for the day - in its 5x2 chest, a slot each
		/// </summary>
		internal const int ScythesPerFarm = 4;
		internal const int CultivatorsPerFarm = 5;
		internal const int KnivesPerFarm = 1;

		/// <summary>
		/// The farm tools in the order the city's goal makes them when it's short of more than one - the scythe first,
		/// which the harvest goes slowest without
		/// </summary>
		internal static readonly string[] Tools = { VillageLife.ScythePrefab, VillageLife.CultivatorPrefab, VillageLife.ButcherKnifePrefab };

		/// <summary>
		/// Gets how many of a farm tool a Farmhouse keeps
		/// </summary>
		/// <param name="prefab">The tool's prefab name</param>
		/// <returns>How many, or 0 for anything that isn't a farm tool</returns>
		internal static int PerFarm(string prefab)
		{
			switch (prefab)
			{
				case VillageLife.ScythePrefab:
					return(ScythesPerFarm);
				case VillageLife.CultivatorPrefab:
					return(CultivatorsPerFarm);
				case VillageLife.ButcherKnifePrefab:
					return(KnivesPerFarm);
			}
			return(0);
		}

		/// <summary>
		/// Checks whether a profession keeps a farm tool in its pack through its workday rather than putting it back
		/// after each job in the fields - the Farmer its cultivator and scythe, and the Farm Guard a cultivator. The Weaver
		/// tends only the flax, now and then, so it takes what it needs from the Farmhouse for each round in the fields
		/// and puts it back after
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="prefab">The tool's prefab name</param>
		/// <returns>True when it keeps it</returns>
		internal static bool Keeps(CityProfessions.Profession profession, string prefab)
		{
			switch (profession)
			{
				case CityProfessions.Profession.Farmer:
					return(prefab == VillageLife.CultivatorPrefab || prefab == VillageLife.ScythePrefab);
				case CityProfessions.Profession.FarmGuard:
					return(prefab == VillageLife.CultivatorPrefab);
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a profession leaves the chests' scythes or cultivators that are set aside to those they're kept
		/// for (see Reserved and LeftToKeepers) - every profession that doesn't keep the tool through its workday, like a
		/// viking farming for the day, but the Weaver, whose flax is its own work. It takes only the extra one each
		/// Farmhouse keeps for anyone helping in the fields
		/// </summary>
		/// <param name="profession">The viking's own profession</param>
		/// <param name="prefab">The tool's prefab name</param>
		/// <returns>True when it does</returns>
		internal static bool HeldBackFor(CityProfessions.Profession profession, string prefab)
		{
			if (prefab != VillageLife.CultivatorPrefab && prefab != VillageLife.ScythePrefab)
			{
				return(false);
			}
			return(!Keeps(profession, prefab) && profession != CityProfessions.Profession.Weaver);
		}

		/// <summary>
		/// Works out how many of the chests' scythes or cultivators are set aside for those they're kept for - one for
		/// each Farmer, and for cultivators each Farm Guard, holding none (see Keeps), and one for the Weaver in each
		/// Farmhouse, less any it holds
		/// </summary>
		/// <param name="prefab">The tool's prefab name</param>
		/// <param name="keepersWithout">How many of the vikings keeping it through their workday hold none</param>
		/// <param name="weaver">Whether the city has a Weaver</param>
		/// <param name="weaverHolds">How many of it the Weaver holds</param>
		/// <param name="farms">How many farms the city has, each with its Farmhouse</param>
		/// <returns>How many, or 0 for a tool that isn't set aside</returns>
		internal static int Reserved(string prefab, int keepersWithout, bool weaver, int weaverHolds, int farms)
		{
			if (prefab != VillageLife.CultivatorPrefab && prefab != VillageLife.ScythePrefab)
			{
				return(0);
			}
			int forWeaver = (weaver ? System.Math.Max(0, farms - weaverHolds) : 0);
			return(keepersWithout + forWeaver);
		}

		/// <summary>
		/// Checks whether the tools of a kind in the chests are all set aside for those they're kept for (see Reserved) -
		/// when the chests hold no more of them than are set aside
		/// </summary>
		/// <param name="inChests">How many of the tool the chests hold</param>
		/// <param name="reserved">How many of them are set aside</param>
		/// <returns>True when they're all set aside</returns>
		internal static bool LeftToKeepers(int inChests, int reserved)
		{
			return(reserved > 0 && inChests <= reserved);
		}

		/// <summary>
		/// Lists the farm tools a city has fewer of than its Farmhouses keep between them, in the order of Tools
		/// </summary>
		/// <param name="held">How many of each tool the city has, by its prefab name - in its chests and carried by its
		/// vikings - a tool left out counting as none</param>
		/// <param name="farms">How many farms the city has, each with its Farmhouse</param>
		/// <returns>The tools' prefab names, none when it has enough of each</returns>
		internal static List<string> Short(Dictionary<string, int> held, int farms)
		{
			List<string> shortOf = new List<string>();
			foreach (string tool in Tools)
			{
				int has = (held.TryGetValue(tool, out int count) ? count : 0);
				if (has < PerFarm(tool) * farms)
				{
					shortOf.Add(tool);
				}
			}
			return(shortOf);
		}
	}
}
