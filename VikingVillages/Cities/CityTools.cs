using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// The farm tools a city keeps (see PLAINS_CITIES.md's Farmer) - each Farmhouse, one to each farm, keeps 4 scythes, 5
	/// cultivators and a butcher knife, which a new city's Farmhouses start with. When the city has fewer of one than its
	/// Farmhouses keep between them - one lost, or never made - its goal is making another (see
	/// VillageLife.CityToolStep), which the Smith crafts and takes to the Farmhouse short of it. The Smithy keeps 2
	/// hammers, 2 hoes and 2 axes the same way (see SmithyCraft)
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
		/// How many scythes and cultivators an Ashlands city keeps each of, having no Farmhouse - one for each of its 2
		/// Farmers and one for the vikings helping in its field (see CityChests.FarmingChest)
		/// </summary>
		internal const int AshlandsTools = 3;

		/// <summary>
		/// How many scythes and cultivators a Deep North city keeps each of, having no Farmhouse either - one for its Farmer,
		/// one for its Farm Guard and one for whoever stands in for them
		/// </summary>
		internal const int DeepNorthTools = 3;

		/// <summary>
		/// The farm tools in the order the city's goal makes them when it's short of more than one - the scythe first,
		/// which the harvest goes slowest without
		/// </summary>
		internal static readonly string[] Tools = { VillageLife.ScythePrefab, VillageLife.CultivatorPrefab, VillageLife.ButcherKnifePrefab };

		/// <summary>
		/// How many hammers, hoes and axes the Smithy keeps, which a new city's starts with, and the role of its chest for
		/// them (see CityChests.Roles)
		/// </summary>
		internal const int HammersKept = 2;
		internal const int HoesKept = 2;
		internal const int AxesKept = 2;
		internal const string SmithyChest = CityHomes.SmithName + ":4";

		/// <summary>
		/// The hammer, hoe and axe in the order the Smith makes them when the Smithy is short of more than one - the hammer
		/// first, which every viking builds and repairs with
		/// </summary>
		internal static readonly string[] SmithyTools = { VikingHammers.Prefab, VillageLife.HoePrefab, AxePrefab };

		/// <summary>
		/// The axe and pickaxe the Smithy's chest keeps for quests
		/// </summary>
		internal const string AxePrefab = "AxeBlackMetal";
		internal const string PickaxePrefab = "PickaxeIron";

		/// <summary>
		/// Every tool the Smithy's chest keeps by name, in no order (see KeptAsTool)
		/// </summary>
		private static readonly HashSet<string> smithyChestTools = new HashSet<string> { VikingHammers.Prefab, VillageLife.HoePrefab, AxePrefab, PickaxePrefab, VillageLife.ScythePrefab, VillageLife.CultivatorPrefab, VillageLife.ButcherKnifePrefab };

		/// <summary>
		/// Checks whether a chest keeps an item as a tool for the city to work with, which its vikings borrow for quests and
		/// work but never take up as their own gear - only the Smithy's chest does, so the same axe in another chest is a
		/// weapon like any other, but for a grappling hook or fishing rod, which is a tool wherever it's kept
		/// </summary>
		/// <param name="role">The name of the chest's role (see CityChests.RoleNameOf), "" for none</param>
		/// <param name="prefab">The item's prefab name, or null</param>
		/// <returns>True when it does</returns>
		internal static bool KeptAsTool(string role, string prefab)
		{
			return(prefab == VikingGear.HookPrefab || prefab == HarborFishing.Rod || (role == SmithyChest && prefab != null && smithyChestTools.Contains(prefab)));
		}

		/// <summary>
		/// Checks whether an item a city's viking has is one of the city's tools, which it works with but doesn't give away
		/// - of the kinds the Smithy and the Farmhouses keep, or a grappling hook or fishing rod, an axe only when it
		/// carries it, since one it wields is its own weapon
		/// </summary>
		/// <param name="prefab">The item's prefab name, or null</param>
		/// <param name="carried">Whether the viking carries it rather than owns it (see VikingItems.IsCarried)</param>
		/// <returns>True when it is</returns>
		internal static bool IsCitys(string prefab, bool carried)
		{
			return(KeptAsTool(SmithyChest, prefab) && (carried || prefab != AxePrefab));
		}

		/// <summary>
		/// Gets how many of a tool the Smithy keeps for the city
		/// </summary>
		/// <param name="prefab">The tool's prefab name</param>
		/// <returns>How many, or 0 for anything but a hammer, hoe or axe</returns>
		internal static int SmithyKeeps(string prefab)
		{
			switch (prefab)
			{
				case VikingHammers.Prefab:
					return(HammersKept);
				case VillageLife.HoePrefab:
					return(HoesKept);
				case AxePrefab:
					return(AxesKept);
			}
			return(0);
		}

		/// <summary>
		/// Checks whether a hammer, hoe or axe a viking has goes back in a chest - one it carries for a chest, and any hoe,
		/// which is put away once its path is made. A viking keeps the hammer it works with and an axe it wields
		/// </summary>
		/// <param name="prefab">The tool's prefab name</param>
		/// <param name="carried">Whether the viking carries it for a chest rather than as its own</param>
		/// <returns>True when it does</returns>
		internal static bool ComesBack(string prefab, bool carried)
		{
			return(carried || prefab == VillageLife.HoePrefab);
		}

		/// <summary>
		/// Picks the hammer, hoe or axe the Smith makes for the Smithy - the first of SmithyTools the city has fewer of than
		/// the Smithy keeps, counting those on their way back to a chest, that the Smithy's chest has room for past those
		/// and that the city can make
		/// </summary>
		/// <param name="stored">How many of each the city's chests hold, by prefab name, one left out counting as none</param>
		/// <param name="comingBack">How many of each the city's vikings bring back to a chest (see ComesBack) or have out on
		/// a quest, the same way</param>
		/// <param name="room">Gets how many more of a tool the Smithy's chest takes</param>
		/// <param name="canMake">Checks whether the city can make a tool, only asked about one it's short of</param>
		/// <returns>The tool's prefab name, or null when there's none to make</returns>
		internal static string SmithyCraft(Dictionary<string, int> stored, Dictionary<string, int> comingBack, System.Func<string, int> room, System.Predicate<string> canMake)
		{
			foreach (string tool in SmithyTools)
			{
				int inChests = (stored.TryGetValue(tool, out int held) ? held : 0);
				int returning = (comingBack.TryGetValue(tool, out int carried) ? carried : 0);
				if (inChests + returning < SmithyKeeps(tool) && room(tool) > returning && canMake(tool))
				{
					return(tool);
				}
			}
			return(null);
		}

		/// <summary>
		/// Gets how much of a material a city keeps in its chests for tools and arrows, which work on its vikings' gear
		/// leaves alone (see VillageLife.ReserveHold), by the amounts in the game's recipes - the 20 iron of an iron
		/// pickaxe, the 20 black metal and 5 linen thread of a black metal axe, 10 bronze for a cultivator's 5 and bronze
		/// arrows' 1 a batch, and 20 needles for 5 batches of needle arrows, a full quiver
		/// </summary>
		/// <param name="prefab">The material's prefab name</param>
		/// <returns>How many, or 0 for one it doesn't keep any of</returns>
		internal static int Reserve(string prefab)
		{
			switch (prefab)
			{
				case "Iron":
				case "BlackMetal":
				case "Needle":
					return(20);
				case "Bronze":
					return(10);
				case "LinenThread":
					return(5);
			}
			return(0);
		}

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
		/// Gets how many of a farm tool a city keeps - what its Farmhouses keep between them, or an Ashlands or Deep North
		/// city's own
		/// </summary>
		/// <param name="prefab">The tool's prefab name</param>
		/// <param name="farms">How many farms the city has, each with its Farmhouse</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>How many, or 0 for anything it keeps none of</returns>
		internal static int Wanted(string prefab, int farms, CityKind city)
		{
			if (city == CityKind.Ashlands || city == CityKind.DeepNorth)
			{
				int kept = ((city == CityKind.Ashlands) ? AshlandsTools : DeepNorthTools);
				return((prefab == VillageLife.ScythePrefab || prefab == VillageLife.CultivatorPrefab) ? kept : 0);
			}
			return(PerFarm(prefab) * farms);
		}

		/// <summary>
		/// Lists the farm tools a city has fewer of than it keeps (see Wanted), in the order of Tools
		/// </summary>
		/// <param name="held">How many of each tool the city has, by its prefab name - in its chests and carried by its
		/// vikings - a tool left out counting as none</param>
		/// <param name="farms">How many farms the city has, each with its Farmhouse</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>The tools' prefab names, none when it has enough of each</returns>
		internal static List<string> Short(Dictionary<string, int> held, int farms, CityKind city = null)
		{
			List<string> shortOf = new List<string>();
			foreach (string tool in Tools)
			{
				int has = (held.TryGetValue(tool, out int count) ? count : 0);
				if (has < Wanted(tool, farms, city))
				{
					shortOf.Add(tool);
				}
			}
			return(shortOf);
		}
	}
}
