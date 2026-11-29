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
	/// stations or at its cauldron, and from the Plains on grinds at its windmill or bakes in its oven - is a food that
	/// raises a viking of the village's biome above its least max health (see VikingFood.BeatsFloor), or a stamina food
	/// of its biome (see OwnStamina), made at the cauldron level the village has. Each answer is remembered for the
	/// world, since the game's recipes don't change in it
	/// </remarks>
	internal static class CropUse
	{
		/// <summary>
		/// The village's windmill, which grinds barley into flour, and oven, which bakes dough, from the Plains on
		/// </summary>
		internal const string WindmillPrefab = "windmill";
		internal const string OvenPrefab = "piece_oven";

		/// <summary>
		/// Whether each item is of use to a village of each biome, by the item's prefab name and the biome
		/// </summary>
		private static readonly Dictionary<KeyValuePair<string, int>, bool> useful = new Dictionary<KeyValuePair<string, int>, bool>();

		/// <summary>
		/// Forgets what was worked out when leaving a world
		/// </summary>
		public static void Forget()
		{
			useful.Clear();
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
		/// Checks whether an item is of use to a village of a biome - itself, or what the village makes of it, a food that
		/// raises a viking of the biome above its least max health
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
		/// Follows what a village makes of an item, from it on, looking for a food that raises a viking of the village's
		/// biome above its least max health
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>True when it finds one</returns>
		private static bool Feeds(string item, int biome)
		{
			float floor = VikingFood.HealthFloor(biome);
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
				if (food != null && food.m_itemType == ItemDrop.ItemData.ItemType.Consumable && food.m_food > 0f && (VikingFood.BeatsFloor(food.m_food, floor) || OwnStamina(name, food, level)))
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
		/// it, up to the cauldron's level, and with a windmill and oven what they make of it
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="level">The village's cauldron level, or 0 with none</param>
		/// <param name="bakes">Whether the village has a windmill and an oven</param>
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
			if (level > 0)
			{
				foreach (Recipe recipe in ObjectDB.instance.m_recipes)
				{
					if (recipe == null || recipe.m_item == null || recipe.m_craftingStation == null || recipe.m_craftingStation.gameObject.name != VillageCooking.CauldronPrefab || recipe.m_minStationLevel > level)
					{
						continue;
					}
					if (recipe.m_resources.Any((Piece.Requirement requirement) => requirement.m_resItem != null && requirement.m_resItem.gameObject.name == item))
					{
						made.Add(recipe.m_item.gameObject.name);
					}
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
