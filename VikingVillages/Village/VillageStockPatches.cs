using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a chest the window shows only to look at (see ViewOnlyChests) that way - clicking, dragging or splitting in
	/// it does nothing, and neither does moving one of the player's own items over to it. A village's stock (see
	/// VillageStock) holds only copies of what's in the village's chests, and a city's chests and a viking's inventory
	/// are so while their village doesn't welcome the player, which they're told
	/// </summary>
	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnSelectedItem))]
	public static class VillageStockSelectPatch
	{
		/// <summary>
		/// Skips picking up, dropping or splitting an item in the chest, and moving an item of the player's to it
		/// </summary>
		/// <param name="__instance">The game's inventory window</param>
		/// <param name="grid">The grid clicked in</param>
		/// <param name="mod">How it was clicked</param>
		/// <returns>False while such a chest is open, for its grid or a move, to skip it</returns>
		private static bool Prefix(InventoryGui __instance, InventoryGrid grid, InventoryGrid.Modifier mod)
		{
			if (!ViewOnlyChests.Showing(__instance) || (grid != __instance.m_containerGrid && mod != InventoryGrid.Modifier.Move))
			{
				return(true);
			}
			ViewOnlyChests.Refuse(__instance);
			return(false);
		}
	}

	/// <summary>
	/// Keeps a chest shown only to look at that way when an item is let go of over it on a touch screen
	/// </summary>
	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnReleasedItem))]
	public static class VillageStockReleasePatch
	{
		/// <summary>
		/// Skips letting go of an item over the chest
		/// </summary>
		/// <param name="__instance">The game's inventory window</param>
		/// <param name="grid">The grid it's let go of over, or null</param>
		/// <returns>False while such a chest is open, over its grid, to skip it</returns>
		private static bool Prefix(InventoryGui __instance, InventoryGrid grid)
		{
			return(!ViewOnlyChests.Showing(__instance) || grid != __instance.m_containerGrid);
		}
	}

	/// <summary>
	/// Keeps a chest shown only to look at that way when one of its items is right-clicked, which would use it - eating
	/// it, say
	/// </summary>
	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnRightClickItem))]
	public static class VillageStockUsePatch
	{
		/// <summary>
		/// Skips using an item in the chest
		/// </summary>
		/// <param name="__instance">The game's inventory window</param>
		/// <param name="grid">The grid right-clicked in</param>
		/// <returns>False while such a chest is open, for its grid, to skip it</returns>
		private static bool Prefix(InventoryGui __instance, InventoryGrid grid)
		{
			if (!ViewOnlyChests.Showing(__instance) || grid != __instance.m_containerGrid)
			{
				return(true);
			}
			ViewOnlyChests.Refuse(__instance);
			return(false);
		}
	}

	/// <summary>
	/// Keeps a chest shown only to look at that way when the take-all button is pressed, which is hidden for it
	/// </summary>
	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnTakeAll))]
	public static class VillageStockTakeAllPatch
	{
		/// <summary>
		/// Skips taking everything from the chest
		/// </summary>
		/// <param name="__instance">The game's inventory window</param>
		/// <returns>False while such a chest is open, to skip it</returns>
		private static bool Prefix(InventoryGui __instance)
		{
			return(!ViewOnlyChests.Showing(__instance));
		}
	}

	/// <summary>
	/// Shows only as many cells in a village's stock as its chests have slots, hiding the rest of its last row
	/// </summary>
	[HarmonyPatch(typeof(InventoryGrid), nameof(InventoryGrid.UpdateInventory))]
	public static class VillageStockCellsPatch
	{
		/// <summary>
		/// Hides the cells past the chests' last slot once the grid is drawn
		/// </summary>
		/// <param name="__instance">The grid drawn</param>
		private static void Postfix(InventoryGrid __instance)
		{
			VillageStock.HideExtraCells(__instance);
		}
	}

	/// <summary>
	/// Keeps a chest shown only to look at that way when the place-stacks button is pressed, which is hidden for it
	/// </summary>
	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnStackAll))]
	public static class VillageStockStackAllPatch
	{
		/// <summary>
		/// Skips placing the player's stacks in the chest
		/// </summary>
		/// <param name="__instance">The game's inventory window</param>
		/// <returns>False while such a chest is open, to skip it</returns>
		private static bool Prefix(InventoryGui __instance)
		{
			return(!ViewOnlyChests.Showing(__instance));
		}
	}
}
