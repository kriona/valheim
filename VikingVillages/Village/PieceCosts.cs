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
		/// What each prefab takes to build, by its hash and its Dvergr Build Pieces skin, worked out as each is first asked
		/// for
		/// </summary>
		private static readonly Dictionary<(int, int), List<KeyValuePair<string, int>>> costs = new Dictionary<(int, int), List<KeyValuePair<string, int>>>();

		/// <summary>
		/// The items some piece takes besides wood and boss drops, worked out as one is first asked for (see IsMaterial)
		/// </summary>
		private static HashSet<string> materials;

		/// <summary>
		/// Gets what a prefab takes to build, as a player pays for it, or for reinforced grausten, which the game gives no
		/// price, what the vikings pay (see ReinforcedGrausten)
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <param name="skin">The Dvergr Build Pieces skin it's built with (see DvergrPiecesLink), or 0 for none</param>
		/// <returns>Each item's prefab name and how many, empty when it isn't a piece or takes nothing</returns>
		public static List<KeyValuePair<string, int>> Of(int prefab, int skin = 0)
		{
			if (costs.TryGetValue((prefab, skin), out List<KeyValuePair<string, int>> cost))
			{
				return(cost);
			}
			GameObject asset = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(prefab) : null);
			Piece piece = ((asset != null) ? asset.GetComponent<Piece>() : null);
			cost = (ReinforcedGrausten.Is(prefab) ? new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(ReinforcedGrausten.Material, ReinforcedGrausten.Cost) } : Read(DvergrPiecesLink.CostOf(prefab, skin) ?? ((piece != null) ? piece.m_resources : null)));
			if (asset != null)
			{
				costs[(prefab, skin)] = cost;
			}
			return(cost);
		}

		/// <summary>
		/// Gets what a prefab, or one of Dvergr Build Pieces' pieces, takes to build, as a player pays for it - for one of
		/// that mod's curved walls, what each half takes
		/// </summary>
		/// <param name="name">Its name</param>
		/// <returns>Each item's prefab name and how many, empty when it isn't a piece or takes nothing</returns>
		public static List<KeyValuePair<string, int>> Of(string name)
		{
			if (string.IsNullOrEmpty(name))
			{
				return(new List<KeyValuePair<string, int>>());
			}
			return(DvergrPiecesLink.PlacedAs(name, out int prefab, out int skin) ? Of(prefab, skin) : Of(name.GetStableHashCode()));
		}

		/// <summary>
		/// Reads what a recipe takes
		/// </summary>
		/// <param name="requirements">The recipe, or null</param>
		/// <returns>Each item's prefab name and how many, empty for none</returns>
		private static List<KeyValuePair<string, int>> Read(Piece.Requirement[] requirements)
		{
			List<KeyValuePair<string, int>> cost = new List<KeyValuePair<string, int>>();
			if (requirements == null)
			{
				return(cost);
			}
			foreach (Piece.Requirement requirement in requirements)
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
		/// <param name="skin">Its skin, as Of takes it</param>
		/// <returns>The wood, 0 when it takes none</returns>
		public static int WoodOf(int prefab, int skin = 0)
		{
			return(Wood(Of(prefab, skin)));
		}

		/// <summary>
		/// Gets what a prefab takes to build besides wood and boss drops, fetched from the village's chests
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <param name="skin">Its skin, as Of takes it</param>
		/// <returns>Each item's prefab name and how many, empty for none</returns>
		public static List<KeyValuePair<string, int>> OthersOf(int prefab, int skin = 0)
		{
			return(Others(Of(prefab, skin)));
		}

		/// <summary>
		/// Gets the boss drops a prefab takes to build, taken from the village's hidden store (see BossStore)
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <param name="skin">Its skin, as Of takes it</param>
		/// <returns>Each drop's prefab name and how many, empty for none</returns>
		public static List<KeyValuePair<string, int>> BossDropsOf(int prefab, int skin = 0)
		{
			return(BossDrops(Of(prefab, skin)));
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
		/// Adds two costs up
		/// </summary>
		/// <param name="first">Each item's prefab name and how many</param>
		/// <param name="second">The other cost</param>
		/// <returns>What they take together, each item once, the first cost's items first</returns>
		internal static List<KeyValuePair<string, int>> Sum(List<KeyValuePair<string, int>> first, List<KeyValuePair<string, int>> second)
		{
			List<KeyValuePair<string, int>> sum = new List<KeyValuePair<string, int>>(first);
			foreach (KeyValuePair<string, int> item in second)
			{
				int at = sum.FindIndex((KeyValuePair<string, int> other) => other.Key == item.Key);
				if (at >= 0)
				{
					sum[at] = new KeyValuePair<string, int>(item.Key, sum[at].Value + item.Value);
				}
				else
				{
					sum.Add(item);
				}
			}
			return(sum);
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
				List<GameObject> prefabs = new List<GameObject>(ZNetScene.instance.m_prefabs);
				prefabs.AddRange(DvergrPiecesLink.HammerPieces());
				foreach (GameObject prefab in prefabs)
				{
					Piece piece = ((prefab != null) ? prefab.GetComponent<Piece>() : null);
					foreach (KeyValuePair<string, int> need in Others(Read((piece != null) ? piece.m_resources : null)))
					{
						materials.Add(need.Key);
					}
				}
			}
			return(materials.Contains(item));
		}
	}
}
