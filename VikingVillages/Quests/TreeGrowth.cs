using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// Which trees give each kind of wood in each biome, read from the game's own vegetation - every tree it scatters
	/// across the world, with what it and its logs drop (see QuestGame.TreePieces) and how many it puts in a zone - so a
	/// quest chopping trees goes where they grow (see QuestTargets.TreeBiome) and cuts the trees that grow there (see
	/// TreeFor)
	/// </summary>
	internal static class TreeGrowth
	{
		/// <summary>
		/// A tree a quest could cut - its prefab name, how many the game puts in a zone on average, across every
		/// vegetation entry it has in the biome, and the lowest tool tier that cuts it
		/// </summary>
		internal class Tree
		{
			public string Prefab;
			public float Abundance;
			public int Tier;
		}

		/// <summary>
		/// The trees that drop each item, by biome in VikingGear's order, by the item's prefab name - or null until the
		/// game's vegetation has been read
		/// </summary>
		private static Dictionary<string, Dictionary<int, List<Tree>>> treesByItem;

		/// <summary>
		/// Checks whether a biome grows trees that drop an item, reading the game's vegetation the first time it's there
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <returns>Whether it does, or null when the game's vegetation can't be read yet</returns>
		public static bool? Grows(string item, int biome)
		{
			if (treesByItem == null && !Read())
			{
				return(null);
			}
			return(treesByItem.TryGetValue(item, out Dictionary<int, List<Tree>> biomes) && biomes.ContainsKey(biome));
		}

		/// <summary>
		/// Finds the tree a quest cuts for an item in a biome - the commonest there that drops it and an axe of a tier
		/// cuts (see Pick)
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <param name="tier">The tool tier of the axes the quest takes</param>
		/// <returns>The tree's prefab name, or null when none is known</returns>
		public static string TreeFor(string item, int biome, int tier)
		{
			if (treesByItem == null && !Read())
			{
				return(null);
			}
			if (!treesByItem.TryGetValue(item, out Dictionary<int, List<Tree>> biomes) || !biomes.TryGetValue(biome, out List<Tree> trees))
			{
				return(null);
			}
			Tree picked = Pick(trees, tier);
			return((picked != null) ? picked.Prefab : null);
		}

		/// <summary>
		/// Picks the commonest of some trees that an axe of a tier cuts
		/// </summary>
		/// <param name="trees">The trees</param>
		/// <param name="tier">The axe's tool tier</param>
		/// <returns>The tree, or null when the axe cuts none of them</returns>
		internal static Tree Pick(List<Tree> trees, int tier)
		{
			Tree best = null;
			foreach (Tree tree in trees)
			{
				if (tree.Tier <= tier && (best == null || tree.Abundance > best.Abundance))
				{
					best = tree;
				}
			}
			return(best);
		}

		/// <summary>
		/// Reads which trees drop each item in each biome from the game's vegetation, keeping it once a tree is found, so
		/// it's read again while the world is still loading
		/// </summary>
		/// <returns>True once it's read</returns>
		private static bool Read()
		{
			if (ZoneSystem.instance == null || ZoneSystem.instance.m_vegetation == null)
			{
				return(false);
			}
			Dictionary<string, Dictionary<int, List<Tree>>> found = new Dictionary<string, Dictionary<int, List<Tree>>>();
			foreach (ZoneSystem.ZoneVegetation vegetation in ZoneSystem.instance.m_vegetation)
			{
				if (vegetation == null || !vegetation.m_enable || vegetation.m_prefab == null || vegetation.m_max <= 0f)
				{
					continue;
				}
				List<QuestGame.TreePiece> pieces = QuestGame.TreePieces(vegetation.m_prefab);
				if (pieces.Count == 0)
				{
					continue;
				}
				HashSet<string> drops = new HashSet<string>();
				foreach (QuestGame.TreePiece piece in pieces)
				{
					if (piece.Drops == null || piece.Drops.m_drops == null)
					{
						continue;
					}
					foreach (DropTable.DropData drop in piece.Drops.m_drops)
					{
						if (drop.m_item != null)
						{
							drops.Add(drop.m_item.name);
						}
					}
				}
				string prefab = vegetation.m_prefab.name;
				float abundance = (vegetation.m_min + vegetation.m_max) / 2f;
				int tier = ResourceBookGame.MinToolTier(vegetation.m_prefab);
				foreach (string item in drops)
				{
					if (!found.TryGetValue(item, out Dictionary<int, List<Tree>> biomes))
					{
						biomes = new Dictionary<int, List<Tree>>();
						found[item] = biomes;
					}
					for (int i = 0; i < VikingGear.Biomes.Length; i++)
					{
						if ((vegetation.m_biome & VikingGear.Get(i).Biome) == 0)
						{
							continue;
						}
						if (!biomes.TryGetValue(i, out List<Tree> trees))
						{
							trees = new List<Tree>();
							biomes[i] = trees;
						}
						Tree known = trees.Find((Tree tree) => tree.Prefab == prefab);
						if (known == null)
						{
							trees.Add(new Tree { Prefab = prefab, Abundance = abundance, Tier = tier });
						}
						else
						{
							known.Abundance += abundance;
						}
					}
				}
			}
			if (found.Count == 0)
			{
				return(false);
			}
			treesByItem = found;
			return(true);
		}
	}
}
