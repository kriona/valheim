using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// Which biomes grow the trees that give each kind of wood, read from the game's own vegetation - every tree it
	/// scatters across the world, with what it and its logs drop (see QuestGame.TreePieces) - so a quest cutting trees
	/// goes where they grow (see QuestTargets.TreeBiome)
	/// </summary>
	internal static class TreeGrowth
	{
		/// <summary>
		/// The biomes, by VikingGear's order, the trees that drop each item grow in, by the item's prefab name - or null
		/// until the game's vegetation has been read
		/// </summary>
		private static Dictionary<string, HashSet<int>> biomesByItem;

		/// <summary>
		/// Checks whether a biome grows trees that drop an item, reading the game's vegetation the first time it's there
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <returns>Whether it does, or null when the game's vegetation can't be read yet</returns>
		public static bool? Grows(string item, int biome)
		{
			if (biomesByItem == null && !Read())
			{
				return(null);
			}
			return(biomesByItem.TryGetValue(item, out HashSet<int> biomes) && biomes.Contains(biome));
		}

		/// <summary>
		/// Reads which biomes grow the trees that drop each item from the game's vegetation, keeping it once a tree is
		/// found, so it's read again while the world is still loading
		/// </summary>
		/// <returns>True once it's read</returns>
		private static bool Read()
		{
			if (ZoneSystem.instance == null || ZoneSystem.instance.m_vegetation == null)
			{
				return(false);
			}
			Dictionary<string, HashSet<int>> found = new Dictionary<string, HashSet<int>>();
			foreach (ZoneSystem.ZoneVegetation vegetation in ZoneSystem.instance.m_vegetation)
			{
				if (vegetation == null || !vegetation.m_enable || vegetation.m_prefab == null || vegetation.m_max <= 0f)
				{
					continue;
				}
				foreach (QuestGame.TreePiece piece in QuestGame.TreePieces(vegetation.m_prefab))
				{
					if (piece.Drops == null || piece.Drops.m_drops == null)
					{
						continue;
					}
					foreach (DropTable.DropData drop in piece.Drops.m_drops)
					{
						if (drop.m_item == null)
						{
							continue;
						}
						if (!found.TryGetValue(drop.m_item.name, out HashSet<int> biomes))
						{
							biomes = new HashSet<int>();
							found[drop.m_item.name] = biomes;
						}
						for (int i = 0; i < VikingGear.Biomes.Length; i++)
						{
							if ((vegetation.m_biome & VikingGear.Get(i).Biome) != 0)
							{
								biomes.Add(i);
							}
						}
					}
				}
			}
			if (found.Count == 0)
			{
				return(false);
			}
			biomesByItem = found;
			return(true);
		}
	}
}
