namespace VikingVillages
{
	/// <summary>
	/// The chests the inventory window shows only to look at - nothing taken out or put in, and no take-all or
	/// place-stacks (see VillageStockPatches): a village's stock (see VillageStock), a city's own chests while the city
	/// doesn't welcome the local player, and the inventory of a viking living in or visiting a village that doesn't (see
	/// VillageFavor)
	/// </summary>
	internal static class ViewOnlyChests
	{
		/// <summary>
		/// Checks whether the inventory window shows a chest to look at only
		/// </summary>
		/// <param name="gui">The game's inventory window</param>
		/// <returns>True when it does</returns>
		public static bool Showing(InventoryGui gui)
		{
			return(VillageStock.Showing(gui) || WhyNot(gui) != null);
		}

		/// <summary>
		/// Says why the window shows a city's chest or a viking's inventory only to look at - why its village doesn't
		/// welcome the local player
		/// </summary>
		/// <param name="gui">The game's inventory window</param>
		/// <returns>Why, or null when it shows neither or the village welcomes them</returns>
		public static string WhyNot(InventoryGui gui)
		{
			Container chest = ((gui != null) ? gui.m_currentContainer : null);
			if (chest == null || VillageStock.Showing(gui))
			{
				return(null);
			}
			if (VikingInventory.Showing(gui))
			{
				return(VillageFavor.WhyNotLocal(VillageFavor.HostOrHomeOf(VikingInventory.OpenViking())));
			}
			return(WhyNot(chest));
		}

		/// <summary>
		/// Says why a chest is only to look at - one of a city's own, built with it rather than by a player, while the city
		/// doesn't welcome the local player
		/// </summary>
		/// <param name="chest">The chest, or null</param>
		/// <returns>Why, or null when it isn't</returns>
		public static string WhyNot(Container chest)
		{
			if (chest == null || chest.m_nview == null || !chest.m_nview.IsValid() || VillageChestUse.PlayerBuilt(chest.m_nview) || VikingInventory.IsVikingInventory(chest.m_inventory))
			{
				return(null);
			}
			Village village = Village.Find(chest.transform.position);
			if (village == null || !village.IsCity() || !VillageLife.ChestOfVillage(village, chest))
			{
				return(null);
			}
			return(VillageFavor.WhyNotLocal(village));
		}

		/// <summary>
		/// Tells the local player why they can't change what the window shows, when it's a chest or inventory their
		/// village doesn't welcome them to - a village's stock needs no telling
		/// </summary>
		/// <param name="gui">The game's inventory window</param>
		public static void Refuse(InventoryGui gui)
		{
			VillageFavor.Refuse(WhyNot(gui));
		}
	}
}
