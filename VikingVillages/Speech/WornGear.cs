using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a player wears and holds, as every game sees it - read from the item hashes the player's own game writes to
	/// their ZDO for the other games to show them in (see VisEquipment). A player's equipped items are only kept by their
	/// own game, and a viking's answer is picked by the game that owns the viking, which may be another player's
	/// </summary>
	internal static class WornGear
	{
		/// <summary>
		/// Checks whether a player has an item in a slot
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="slot">The slot's ZDO key, like ZDOVars.s_chestItem</param>
		/// <returns>True when they have</returns>
		public static bool Has(Player player, int slot)
		{
			return(Hash(player, slot) != 0);
		}

		/// <summary>
		/// Finds the prefab of the item a player has in a slot
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="slot">The slot's ZDO key, like ZDOVars.s_chestItem</param>
		/// <returns>The item's prefab, or null when the slot is empty or the item is unknown</returns>
		public static GameObject Item(Player player, int slot)
		{
			int hash = Hash(player, slot);
			if (hash == 0 || ObjectDB.instance == null)
			{
				return(null);
			}
			return(ObjectDB.instance.GetItemPrefab(hash));
		}

		/// <summary>
		/// Gets the style of the cape a player wears
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The style, or 0 when they wear none</returns>
		public static int ShoulderVariant(Player player)
		{
			ZDO zdo = Zdo(player);
			return((zdo != null) ? zdo.GetInt(ZDOVars.s_shoulderItemVariant) : 0);
		}

		/// <summary>
		/// Reads the hash of the item a player has in a slot
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="slot">The slot's ZDO key</param>
		/// <returns>The item's prefab hash, or 0 when the slot is empty</returns>
		private static int Hash(Player player, int slot)
		{
			ZDO zdo = Zdo(player);
			return((zdo != null) ? zdo.GetInt(slot) : 0);
		}

		/// <summary>
		/// Gets a player's ZDO
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The ZDO, or null when the player has none</returns>
		private static ZDO Zdo(Player player)
		{
			ZNetView view = ((player != null) ? player.m_nview : null);
			return((view != null && view.IsValid()) ? view.GetZDO() : null);
		}
	}
}
