using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// Which biomes the game scatters branches across, read from its own vegetation, so a village foraging for wood
	/// goes where they lie (see QuestLoot.BranchWood)
	/// </summary>
	internal static class BranchGrowth
	{
		/// <summary>
		/// The branch's prefab name
		/// </summary>
		private const string BranchPrefab = "Pickable_Branch";

		/// <summary>
		/// The biomes branches lie in when the game's vegetation can't be read yet, by VikingGear's order - the Meadows
		/// and the Black Forest, as the game scatters them
		/// </summary>
		private static readonly int[] Usual = { ResourceBook.Meadows, ResourceBook.BlackForest };

		/// <summary>
		/// The biomes branches lie in, by VikingGear's order, or null until the game's vegetation has been read
		/// </summary>
		private static HashSet<int> biomes;

		/// <summary>
		/// Checks whether branches lie in a biome, reading the game's vegetation the first time it's there
		/// </summary>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <returns>True when they do</returns>
		public static bool Grows(int biome)
		{
			if (biomes == null && !Read())
			{
				return(System.Array.IndexOf(Usual, biome) >= 0);
			}
			return(biomes.Contains(biome));
		}

		/// <summary>
		/// Reads which biomes branches lie in from the game's vegetation, keeping it once one is found, so it's read
		/// again while the world is still loading
		/// </summary>
		/// <returns>True once it's read</returns>
		private static bool Read()
		{
			if (ZoneSystem.instance == null || ZoneSystem.instance.m_vegetation == null)
			{
				return(false);
			}
			HashSet<int> found = new HashSet<int>();
			foreach (ZoneSystem.ZoneVegetation vegetation in ZoneSystem.instance.m_vegetation)
			{
				if (vegetation == null || !vegetation.m_enable || vegetation.m_prefab == null || vegetation.m_max <= 0f || vegetation.m_prefab.name != BranchPrefab)
				{
					continue;
				}
				for (int i = 0; i < VikingGear.Biomes.Length; i++)
				{
					if ((vegetation.m_biome & VikingGear.Get(i).Biome) != 0)
					{
						found.Add(i);
					}
				}
			}
			if (found.Count == 0)
			{
				return(false);
			}
			biomes = found;
			return(true);
		}
	}
}
