using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What the vikings pay to build a piece - what a player pays, from the piece's own recipe - split three ways: the
	/// wood they gather and store (see VillageLife.HaveWood), the rest of what it takes, fetched from the village's chests
	/// (see VillageLife.HasBuildNeeds), and the boss drops, taken from the village's hidden store (see BossStore)
	/// </summary>
	internal static class PieceCosts
	{
		/// <summary>
		/// The wood the vikings gather and store
		/// </summary>
		public const string WoodItem = "Wood";

		/// <summary>
		/// What each prefab takes to build, by its hash, worked out as each is first asked for
		/// </summary>
		private static readonly Dictionary<int, List<KeyValuePair<string, int>>> costs = new Dictionary<int, List<KeyValuePair<string, int>>>();

		/// <summary>
		/// The items some piece takes besides wood and boss drops, worked out as one is first asked for (see IsMaterial)
		/// </summary>
		private static HashSet<string> materials;

		/// <summary>
		/// Gets what a prefab takes to build, as a player pays for it
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <returns>Each item's prefab name and how many, empty when it isn't a piece or takes nothing</returns>
		public static List<KeyValuePair<string, int>> Of(int prefab)
		{
			if (costs.TryGetValue(prefab, out List<KeyValuePair<string, int>> cost))
			{
				return(cost);
			}
			GameObject asset = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(prefab) : null);
			cost = Read((asset != null) ? asset.GetComponent<Piece>() : null);
			if (asset != null)
			{
				costs[prefab] = cost;
			}
			return(cost);
		}

		/// <summary>
		/// Gets what a prefab takes to build, as a player pays for it
		/// </summary>
		/// <param name="prefab">The prefab's name</param>
		/// <returns>Each item's prefab name and how many, empty when it isn't a piece or takes nothing</returns>
		public static List<KeyValuePair<string, int>> Of(string prefab)
		{
			return(string.IsNullOrEmpty(prefab) ? new List<KeyValuePair<string, int>>() : Of(prefab.GetStableHashCode()));
		}

		/// <summary>
		/// Reads what a piece takes to build from its recipe
		/// </summary>
		/// <param name="piece">The piece, or null</param>
		/// <returns>Each item's prefab name and how many, empty for none</returns>
		private static List<KeyValuePair<string, int>> Read(Piece piece)
		{
			List<KeyValuePair<string, int>> cost = new List<KeyValuePair<string, int>>();
			if (piece == null || piece.m_resources == null)
			{
				return(cost);
			}
			foreach (Piece.Requirement requirement in piece.m_resources)
			{
				if (requirement.m_resItem != null && requirement.m_amount > 0)
				{
					cost.Add(new KeyValuePair<string, int>(requirement.m_resItem.gameObject.name, requirement.m_amount));
				}
			}
			return(cost);
		}

		/// <summary>
		/// Gets the wood a prefab takes to build
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <returns>The wood, 0 when it takes none</returns>
		public static int WoodOf(int prefab)
		{
			return(Wood(Of(prefab)));
		}

		/// <summary>
		/// Gets what a prefab takes to build besides wood and boss drops, fetched from the village's chests
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <returns>Each item's prefab name and how many, empty for none</returns>
		public static List<KeyValuePair<string, int>> OthersOf(int prefab)
		{
			return(Others(Of(prefab)));
		}

		/// <summary>
		/// Gets the boss drops a prefab takes to build, taken from the village's hidden store (see BossStore)
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <returns>Each drop's prefab name and how many, empty for none</returns>
		public static List<KeyValuePair<string, int>> BossDropsOf(int prefab)
		{
			return(BossDrops(Of(prefab)));
		}

		/// <summary>
		/// Adds up the wood in a cost
		/// </summary>
		/// <param name="cost">Each item's prefab name and how many</param>
		/// <returns>The wood</returns>
		internal static int Wood(List<KeyValuePair<string, int>> cost)
		{
			int wood = 0;
			foreach (KeyValuePair<string, int> item in cost)
			{
				wood += ((item.Key == WoodItem) ? item.Value : 0);
			}
			return(wood);
		}

		/// <summary>
		/// Picks out what a cost takes besides wood and boss drops
		/// </summary>
		/// <param name="cost">Each item's prefab name and how many</param>
		/// <returns>The rest, in the cost's order</returns>
		internal static List<KeyValuePair<string, int>> Others(List<KeyValuePair<string, int>> cost)
		{
			return(cost.FindAll((KeyValuePair<string, int> item) => item.Key != WoodItem && !BossStore.IsBossDrop(item.Key)));
		}

		/// <summary>
		/// Picks out the boss drops a cost takes
		/// </summary>
		/// <param name="cost">Each item's prefab name and how many</param>
		/// <returns>The boss drops, in the cost's order</returns>
		internal static List<KeyValuePair<string, int>> BossDrops(List<KeyValuePair<string, int>> cost)
		{
			return(cost.FindAll((KeyValuePair<string, int> item) => BossStore.IsBossDrop(item.Key)));
		}

		/// <summary>
		/// Works out what several of a piece take
		/// </summary>
		/// <param name="cost">What one takes, each item's prefab name and how many</param>
		/// <param name="count">How many pieces</param>
		/// <returns>What they take, in the cost's order</returns>
		internal static List<KeyValuePair<string, int>> Times(List<KeyValuePair<string, int>> cost, int count)
		{
			return(cost.ConvertAll((KeyValuePair<string, int> item) => new KeyValuePair<string, int>(item.Key, item.Value * Mathf.Max(0, count))));
		}

		/// <summary>
		/// Checks whether an item is one some piece takes to build besides wood and boss drops - looked at before listing
		/// a village's missing pieces for one that takes it, since that reads every noted piece
		/// </summary>
		/// <param name="item">The item's prefab name, or null</param>
		/// <returns>True when some piece takes it</returns>
		public static bool IsMaterial(string item)
		{
			if (item == null || item == WoodItem || BossStore.IsBossDrop(item) || ZNetScene.instance == null)
			{
				return(false);
			}
			if (materials == null)
			{
				materials = new HashSet<string>();
				foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
				{
					foreach (KeyValuePair<string, int> need in Others(Read((prefab != null) ? prefab.GetComponent<Piece>() : null)))
					{
						materials.Add(need.Key);
					}
				}
			}
			return(materials.Contains(item));
		}
	}
}
