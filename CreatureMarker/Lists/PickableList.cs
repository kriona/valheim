using System.Collections.Generic;
using UnityEngine;

namespace CreatureMarker
{
	/// <summary>
	/// Something growing or lying in the world that is picked up with the use key - a Pickable, like a berry bush,
	/// flint or a mushroom, or a PickableItem, like the random treasure in a Dvergr ruin - with its height measured the
	/// first time it is marked
	/// </summary>
	internal class WorldPickable
	{
		/// <summary>
		/// The pickable, which is either source or item
		/// </summary>
		public Pickable source;
		public PickableItem item;

		/// <summary>
		/// How far the top of the pickable sits above its position, or -1 until it has been measured
		/// </summary>
		private float height = -1f;

		/// <summary>
		/// Whether the pickable is treasure, or null until it has been worked out
		/// </summary>
		private bool? treasure;

		/// <summary>
		/// Whether the pickable is treasure, like coins, amber, pearls, rubies, necklaces, gemstones or a surtling core
		/// - a Pickable when it can give one, whether picking it always does or only sometimes, like a frost cave's
		/// buried remains, and a PickableItem when the item it holds is one
		/// </summary>
		/// <remarks>
		/// A PickableItem whose random item its owner hasn't chosen yet holds none, and isn't treasure until it does
		/// </remarks>
		/// <returns>True for treasure</returns>
		public bool IsTreasure()
		{
			if (treasure.HasValue)
			{
				return(treasure.Value);
			}
			if (source != null)
			{
				treasure = IsTreasure(source);
				return(treasure.Value);
			}
			if (item == null || item.m_itemPrefab == null)
			{
				return(false);
			}
			treasure = IsTreasure(item.m_itemPrefab);
			return(treasure.Value);
		}

		/// <summary>
		/// Whether picking a Pickable can give treasure, as its item or one of its extra drops
		/// </summary>
		/// <param name="pickable">The pickable</param>
		/// <returns>True when it can</returns>
		private static bool IsTreasure(Pickable pickable)
		{
			if (pickable.m_itemPrefab != null && IsTreasure(pickable.m_itemPrefab.GetComponent<ItemDrop>()))
			{
				return(true);
			}
			if (pickable.m_extraDrops == null)
			{
				return(false);
			}
			foreach (DropTable.DropData drop in pickable.m_extraDrops.m_drops)
			{
				if (drop.m_item != null && IsTreasure(drop.m_item.GetComponent<ItemDrop>()))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Whether an item is treasure
		/// </summary>
		/// <param name="drop">The item's prefab, or null</param>
		/// <returns>True for treasure</returns>
		private static bool IsTreasure(ItemDrop drop)
		{
			if (drop == null)
			{
				return(false);
			}
			return(PickableModes.IsTreasureItem(drop.name, drop.m_itemData.m_shared.m_value));
		}

		/// <summary>
		/// The pickable's component, whichever kind it is
		/// </summary>
		/// <returns>The Pickable or PickableItem, or null once it has been destroyed</returns>
		public Component GetComponent()
		{
			if (source != null)
			{
				return(source);
			}
			return(item);
		}

		/// <summary>
		/// How far the top of the pickable sits above its position, measured the first time it is needed, while it can be
		/// picked and anything hidden once it's picked, like a bush's berries, shows
		/// </summary>
		/// <returns>The height in meters</returns>
		public float GetHeight()
		{
			if (height < 0f)
			{
				height = NPC.MeasureHeight(GetComponent());
			}
			return(height);
		}
	}

	/// <summary>
	/// The pickables in the world, gathered as they are created since the game keeps no list of them
	/// </summary>
	/// <remarks>
	/// Every zone loads dozens of them, so they aren't checked against the list as they are added - each object's Awake
	/// only runs once - and the destroyed ones are only removed once the list has doubled since it was last cleared of
	/// them, so it doesn't grow while pickables aren't marked
	/// </remarks>
	internal static class PickableList
	{
		private const int MinPruneCount = 256;

		private static readonly List<WorldPickable> pickables = new List<WorldPickable>();

		/// <summary>
		/// How long the list can get before the destroyed pickables are removed
		/// </summary>
		private static int pruneCount = MinPruneCount;

		/// <summary>
		/// The pickables that still exist
		/// </summary>
		/// <returns>The list, with destroyed pickables removed</returns>
		public static List<WorldPickable> Get()
		{
			Prune();
			return(pickables);
		}

		/// <summary>
		/// Empties the list, for when the mod is turned off
		/// </summary>
		public static void Clear()
		{
			pickables.Clear();
			pruneCount = MinPruneCount;
		}

		/// <summary>
		/// Adds a Pickable, like a berry bush, flint or a mushroom
		/// </summary>
		/// <param name="source">The pickable that was just created</param>
		public static void Add(Pickable source)
		{
			WorldPickable pickable = new WorldPickable();
			pickable.source = source;
			Add(pickable);
		}

		/// <summary>
		/// Adds a PickableItem, like the random treasure in a Dvergr ruin
		/// </summary>
		/// <param name="item">The pickable item that was just created</param>
		public static void Add(PickableItem item)
		{
			WorldPickable pickable = new WorldPickable();
			pickable.item = item;
			Add(pickable);
		}

		/// <summary>
		/// Adds a pickable, removing the destroyed ones first once the list has grown long enough
		/// </summary>
		/// <param name="pickable">The pickable</param>
		private static void Add(WorldPickable pickable)
		{
			if (pickables.Count >= pruneCount)
			{
				Prune();
			}
			pickables.Add(pickable);
		}

		/// <summary>
		/// Removes the destroyed pickables, and lets the list grow to twice what is left before doing it again
		/// </summary>
		private static void Prune()
		{
			pickables.RemoveAll((WorldPickable pickable) => (pickable.GetComponent() == null));
			pruneCount = Mathf.Max(MinPruneCount, pickables.Count * 2);
		}
	}
}
