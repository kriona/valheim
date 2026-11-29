using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Which crops a village grows - every crop of its own biome, and a crop of an easier biome only when it goes into
	/// food that does the village's vikings good, so a Plains village leaves out the carrots none of its meals need
	/// </summary>
	/// <remarks>
	/// A crop, or what an animal drops, does the vikings good when it - or what the village makes of it on its cooking
	/// stations or at its cauldron, and from the Plains on at its food preparation table, windmill and oven - is one of the
	/// best foods the village can make (see IsBestFood), or a stamina food of its biome (see OwnStamina), made at the
	/// cauldron level the village has. Each answer is remembered for the world, since the game's recipes don't change
	/// in it
	/// </remarks>
	internal static class CropUse
	{
		/// <summary>
		/// The village's windmill, which grinds barley into flour, and oven, which bakes dough, from the Plains on
		/// </summary>
		internal const string WindmillPrefab = "windmill";
		internal const string OvenPrefab = "piece_oven";

		/// <summary>
		/// How many of the strongest foods a village can make count as its best - as many as a viking eats at once
		/// </summary>
		internal const int BestFoods = 3;

		/// <summary>
		/// Whether each item is of use to a village of each biome, by the item's prefab name and the biome
		/// </summary>
		private static readonly Dictionary<KeyValuePair<string, int>, bool> useful = new Dictionary<KeyValuePair<string, int>, bool>();

		/// <summary>
		/// The health a food of a village of each biome has to give to be one of its best (see BestFoodsLine), by the
		/// biome
		/// </summary>
		private static readonly Dictionary<int, float> bestLines = new Dictionary<int, float>();

		/// <summary>
		/// Forgets what was worked out when leaving a world
		/// </summary>
		public static void Forget()
		{
			useful.Clear();
			bestLines.Clear();
		}

		/// <summary>
		/// Checks whether a food is one of the best a village of a biome can make - giving at least as much health as the
		/// weakest of the BestFoods strongest foods its cooking stations, cauldron, windmill and oven make (see
		/// BestFoodsLine), so the village goes for the foods that bring its vikings to their biome's strength
		/// </summary>
		/// <param name="health">The food's health</param>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>True when it is</returns>
		public static bool IsBestFood(float health, int biome)
		{
			return(health > 0f && health >= BestFoodsLine(biome));
		}

		/// <summary>
		/// Works out the health a food of a village of a biome has to give to be one of its best (see IsBestFood),
		/// remembering it for the world
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>The health, or 0 when the game's objects aren't loaded</returns>
		private static float BestFoodsLine(int biome)
		{
			if (bestLines.TryGetValue(biome, out float known))
			{
				return(known);
			}
			if (ObjectDB.instance == null || ZNetScene.instance == null)
			{
				return(0f);
			}
			float line = Line(MadeFoods(biome).Values);
			bestLines[biome] = line;
			return(line);
		}

		/// <summary>
		/// Works out the health a food has to give to be among the strongest BestFoods of a set - the health of the
		/// weakest of them, or of the weakest of all when there are fewer
		/// </summary>
		/// <param name="healths">The foods' health</param>
		/// <returns>The health, or 0 for no foods</returns>
		internal static float Line(IEnumerable<float> healths)
		{
			List<float> sorted = healths.Where((float health) => health > 0f).OrderByDescending((float health) => health).ToList();
			if (sorted.Count == 0)
			{
				return(0f);
			}
			return(sorted[Mathf.Min(BestFoods, sorted.Count) - 1]);
		}

		/// <summary>
		/// Lists every food a village of a biome can make, with its health - what its cooking stations cook, what its
		/// cauldron makes up to the level its biome gives it, and from the Plains on what its oven bakes
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>The foods' health, by prefab name</returns>
		private static Dictionary<string, float> MadeFoods(int biome)
		{
			Dictionary<string, float> foods = new Dictionary<string, float>();
			int level = VillageCooking.CauldronLevel(biome);
			string station = ((biome >= ResourceBook.Swamp) ? VillageCooking.IronStationPrefab : VillageCooking.StationPrefab);
			List<string> stations = new List<string> { station };
			if (biome >= ResourceBook.Plains)
			{
				stations.Add(OvenPrefab);
			}
			foreach (string name in stations)
			{
				GameObject prefab = ZNetScene.instance.GetPrefab(name);
				CookingStation cooks = ((prefab != null) ? prefab.GetComponent<CookingStation>() : null);
				if (cooks == null)
				{
					continue;
				}
				foreach (CookingStation.ItemConversion conversion in cooks.m_conversion)
				{
					if (conversion.m_to != null && conversion.m_to.m_itemData.m_shared.m_food > 0f)
					{
						foods[conversion.m_to.gameObject.name] = conversion.m_to.m_itemData.m_shared.m_food;
					}
				}
			}
			if (level > 0)
			{
				foreach (Recipe recipe in ObjectDB.instance.m_recipes)
				{
					if (recipe != null && recipe.m_item != null && recipe.m_craftingStation != null && recipe.m_craftingStation.gameObject.name == VillageCooking.CauldronPrefab && recipe.m_minStationLevel <= level && recipe.m_item.m_itemData.m_shared.m_food > 0f)
					{
						foods[recipe.m_item.gameObject.name] = recipe.m_item.m_itemData.m_shared.m_food;
					}
				}
			}
			return(foods);
		}

		/// <summary>
		/// Lists the crops a village of a biome grows, its own biome's first, then the easier biomes' that do it good,
		/// hardest first
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>The crops</returns>
		public static List<Crops.Crop> Wanted(int biome)
		{
			return(Wanted(biome, Crops.All, (Crops.Crop crop) =>
			{
				Crops.Growth growth = Crops.GrowthOf(crop);
				return(growth != null && Useful(growth.Yield, biome));
			}));
		}

		/// <summary>
		/// Lists the crops a village of a biome grows, with whether an easier biome's crop does it good given
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <param name="crops">Every crop</param>
		/// <param name="doesGood">Whether a crop does the village's vikings good</param>
		/// <returns>The crops, its own biome's first, then the rest hardest first</returns>
		internal static List<Crops.Crop> Wanted(int biome, IEnumerable<Crops.Crop> crops, System.Func<Crops.Crop, bool> doesGood)
		{
			List<Crops.Crop> own = crops.Where((Crops.Crop crop) => crop.Biome == biome).ToList();
			List<Crops.Crop> easier = crops.Where((Crops.Crop crop) => crop.Biome < biome && doesGood(crop)).OrderByDescending((Crops.Crop crop) => crop.Biome).ToList();
			own.AddRange(easier);
			return(own);
		}

		/// <summary>
		/// Lists the crops that stand in for a village's own biome's crops when they have no ground to grow on - the
		/// crops of its biome and every easier one it doesn't grow already, hardest first
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <param name="growing">The keys of the crops it grows already</param>
		/// <returns>The crops</returns>
		internal static List<Crops.Crop> StandIns(int biome, List<string> growing)
		{
			return(Crops.All.Where((Crops.Crop crop) => crop.Biome <= biome && !growing.Contains(crop.Key)).OrderByDescending((Crops.Crop crop) => crop.Biome).ToList());
		}

		/// <summary>
		/// Checks whether an item is of use to a village of a biome - itself, or what the village makes of it, one of the
		/// best foods the village can make or a stamina food of its biome (see Feeds)
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>True when it is, false when the game's objects aren't loaded</returns>
		public static bool Useful(string item, int biome)
		{
			if (item == null || ObjectDB.instance == null)
			{
				return(false);
			}
			KeyValuePair<string, int> key = new KeyValuePair<string, int>(item, biome);
			if (useful.TryGetValue(key, out bool known))
			{
				return(known);
			}
			bool found = Feeds(item, biome);
			useful[key] = found;
			return(found);
		}

		/// <summary>
		/// Follows what a village makes of an item, from it on, looking for one of the best foods the village can make
		/// (see IsBestFood) or a stamina food of its biome
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>True when it finds one</returns>
		private static bool Feeds(string item, int biome)
		{
			int level = VillageCooking.CauldronLevel(biome);
			bool bakes = (biome >= ResourceBook.Plains);
			string station = ((biome >= ResourceBook.Swamp) ? VillageCooking.IronStationPrefab : VillageCooking.StationPrefab);
			HashSet<string> seen = new HashSet<string> { item };
			Queue<string> next = new Queue<string>();
			next.Enqueue(item);
			while (next.Count > 0)
			{
				string name = next.Dequeue();
				GameObject prefab = ObjectDB.instance.GetItemPrefab(name);
				ItemDrop drop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
				ItemDrop.ItemData.SharedData food = ((drop != null) ? drop.m_itemData.m_shared : null);
				if (food != null && food.m_itemType == ItemDrop.ItemData.ItemType.Consumable && food.m_food > 0f && (IsBestFood(food.m_food, biome) || OwnStamina(name, food, level)))
				{
					return(true);
				}
				foreach (string made in MadeFrom(name, level, bakes, station))
				{
					if (seen.Add(made))
					{
						next.Enqueue(made);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a food is stamina food of a village's biome - a stamina food its cauldron makes at the village's
		/// own cauldron level or the one before it, so the stamina food of easier biomes doesn't count
		/// </summary>
		/// <param name="item">The food's prefab name</param>
		/// <param name="food">The food</param>
		/// <param name="level">The village's cauldron level, or 0 with none</param>
		/// <returns>True when it is</returns>
		private static bool OwnStamina(string item, ItemDrop.ItemData.SharedData food, int level)
		{
			if (level <= 0 || !VikingFood.IsStamina(food.m_food, food.m_foodStamina))
			{
				return(false);
			}
			return(ObjectDB.instance.m_recipes.Any((Recipe recipe) => recipe != null && recipe.m_item != null && recipe.m_item.gameObject.name == item && recipe.m_craftingStation != null && recipe.m_craftingStation.gameObject.name == VillageCooking.CauldronPrefab && recipe.m_minStationLevel <= level && recipe.m_minStationLevel >= level - 1));
		}

		/// <summary>
		/// Lists what a village makes of an item - what its cooking stations cook it into, the cauldron's recipes taking
		/// it, up to the cauldron's level, and with a food preparation table, windmill and oven what they make of it
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="level">The village's cauldron level, or 0 with none</param>
		/// <param name="bakes">Whether the village has a food preparation table, a windmill and an oven</param>
		/// <param name="station">The prefab name of the cooking stations over its fire</param>
		/// <returns>The prefab names of what it makes</returns>
		private static List<string> MadeFrom(string item, int level, bool bakes, string station)
		{
			List<string> made = new List<string>();
			GameObject stationPrefab = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(station) : null);
			CookingStation cooks = ((stationPrefab != null) ? stationPrefab.GetComponent<CookingStation>() : null);
			if (cooks != null)
			{
				made.AddRange(Cooked(cooks, item));
			}
			foreach (Recipe recipe in ObjectDB.instance.m_recipes)
			{
				if (recipe == null || recipe.m_item == null || recipe.m_craftingStation == null || !MakesAt(recipe, level, bakes))
				{
					continue;
				}
				if (recipe.m_resources.Any((Piece.Requirement requirement) => requirement.m_resItem != null && requirement.m_resItem.gameObject.name == item))
				{
					made.Add(recipe.m_item.gameObject.name);
				}
			}
			if (bakes && ZNetScene.instance != null)
			{
				GameObject windmill = ZNetScene.instance.GetPrefab(WindmillPrefab);
				Smelter mill = ((windmill != null) ? windmill.GetComponent<Smelter>() : null);
				if (mill != null)
				{
					made.AddRange(mill.m_conversion.Where((Smelter.ItemConversion conversion) => conversion.m_from != null && conversion.m_to != null && conversion.m_from.gameObject.name == item).Select((Smelter.ItemConversion conversion) => conversion.m_to.gameObject.name));
				}
				GameObject ovenPrefab = ZNetScene.instance.GetPrefab(OvenPrefab);
				CookingStation oven = ((ovenPrefab != null) ? ovenPrefab.GetComponent<CookingStation>() : null);
				if (oven != null)
				{
					made.AddRange(Cooked(oven, item));
				}
			}
			return(made);
		}

		/// <summary>
		/// Checks whether a village makes a recipe at one of its meal stations - its cauldron, at the level it has, or
		/// from the Plains on its food preparation table
		/// </summary>
		/// <param name="recipe">The recipe, at a crafting station</param>
		/// <param name="level">The village's cauldron level, or 0 with none</param>
		/// <param name="bakes">Whether the village has a food preparation table, a windmill and an oven</param>
		/// <returns>True when it does</returns>
		private static bool MakesAt(Recipe recipe, int level, bool bakes)
		{
			string station = recipe.m_craftingStation.gameObject.name;
			if (station == VillageCooking.CauldronPrefab)
			{
				return(level > 0 && recipe.m_minStationLevel <= level);
			}
			return(bakes && station == VillageCooking.PrepTablePrefab);
		}

		/// <summary>
		/// Lists what a cooking station or oven cooks an item into
		/// </summary>
		/// <param name="station">The station</param>
		/// <param name="item">The item's prefab name</param>
		/// <returns>The prefab names</returns>
		private static IEnumerable<string> Cooked(CookingStation station, string item)
		{
			return(station.m_conversion.Where((CookingStation.ItemConversion conversion) => conversion.m_from != null && conversion.m_to != null && conversion.m_from.gameObject.name == item).Select((CookingStation.ItemConversion conversion) => conversion.m_to.gameObject.name));
		}
	}
}
