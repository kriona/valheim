using System.Collections.Generic;

namespace CreatureMarker
{
	/// <summary>
	/// A treasure chest in the world, with its height measured the first time it is marked
	/// </summary>
	internal class WorldChest
	{
		/// <summary>
		/// The ZDO flag set on a treasure chest once a player with the mod has opened it
		/// </summary>
		private static readonly int OpenedHash = "kriona.CreatureMarker.opened".GetStableHashCode();

		/// <summary>
		/// The ZDO flag Viking Villages sets on a treasure chest that's a village's own storage
		/// </summary>
		private static readonly int VillageChestHash = "kriona.VikingVillages.ownChest".GetStableHashCode();

		/// <summary>
		/// The chest
		/// </summary>
		public Container source;

		/// <summary>
		/// How far the top of the chest sits above its position, or -1 until it has been measured
		/// </summary>
		private float height = -1f;

		/// <summary>
		/// How far the top of the chest sits above its position, measured the first time it is needed
		/// </summary>
		/// <returns>The height in meters</returns>
		public float GetHeight()
		{
			if (height < 0f)
			{
				height = NPC.MeasureHeight(source);
			}
			return(height);
		}

		/// <summary>
		/// Checks whether the chest still has its treasure - it has something in it, no player with the mod has opened it,
		/// and it's neither built by a player nor a Viking Villages village's own
		/// </summary>
		/// <returns>True when it does</returns>
		public bool HasTreasure()
		{
			ZNetView nview = source.m_nview;
			if (nview == null || !nview.IsValid())
			{
				return(false);
			}
			Inventory inventory = source.GetInventory();
			if (inventory == null || inventory.NrOfItems() == 0)
			{
				return(false);
			}
			if (source.m_piece != null && source.m_piece.IsPlacedByPlayer())
			{
				return(false);
			}
			ZDO zdo = nview.GetZDO();
			return(!zdo.GetBool(OpenedHash) && !zdo.GetBool(VillageChestHash));
		}

		/// <summary>
		/// Checks whether a container is filled with loot the first time it loads, as the game's treasure chests are
		/// </summary>
		/// <param name="container">The container</param>
		/// <returns>True when it is</returns>
		public static bool HasLootTable(Container container)
		{
			return(container.m_defaultItems != null && !container.m_defaultItems.IsEmpty());
		}

		/// <summary>
		/// Saves on a treasure chest that a player has opened it, which only the chest's owner can do
		/// </summary>
		/// <param name="container">The container the local player has open</param>
		public static void SetOpened(Container container)
		{
			if (!HasLootTable(container) || !container.IsOwner())
			{
				return;
			}
			ZDO zdo = container.m_nview.GetZDO();
			if (!zdo.GetBool(OpenedHash))
			{
				zdo.Set(OpenedHash, true);
			}
		}
	}

	/// <summary>
	/// The treasure chests in the world, gathered as they are created since the game keeps no list of them
	/// </summary>
	internal static class ChestList
	{
		private static readonly List<WorldChest> chests = new List<WorldChest>();

		/// <summary>
		/// The treasure chests that still exist
		/// </summary>
		/// <returns>The list, with destroyed chests removed</returns>
		public static List<WorldChest> Get()
		{
			chests.RemoveAll((WorldChest chest) => (chest.source == null));
			return(chests);
		}

		/// <summary>
		/// Empties the list, for when the mod is turned off
		/// </summary>
		public static void Clear()
		{
			chests.Clear();
		}

		/// <summary>
		/// Adds a container when it's a treasure chest, removing the destroyed ones so the list stays as long as the
		/// chests loaded even while chests aren't marked
		/// </summary>
		/// <param name="source">The container</param>
		public static void Add(Container source)
		{
			if (!WorldChest.HasLootTable(source))
			{
				return;
			}
			chests.RemoveAll((WorldChest entry) => (entry.source == null));
			foreach (WorldChest existing in chests)
			{
				if (existing.source == source)
				{
					return;
				}
			}
			WorldChest chest = new WorldChest();
			chest.source = source;
			chests.Add(chest);
		}
	}
}
