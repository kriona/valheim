using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What vikings leave behind as they move to a village of an easier biome - the loot in their packs and carts from
	/// biomes harder than the village's, so none of it ends up in chests where players could take it before they reach
	/// those biomes. Food, what came from players (see NoLoot.IsGiven) and a viking's own gear go along
	/// </summary>
	/// <remarks>
	/// Vikings leaving a disbanded village leave it in the chests there (see VillageLife.WantsDisbandLoot). What they
	/// still have with them as they join a village, like what they picked up on the way, is gone
	/// </remarks>
	internal static class LeftBehind
	{
		/// <summary>
		/// On a viking that just joined a village of an easier biome, the index of the biome its loot comes from, until
		/// it has left behind what's from harder biomes than the village's - 0 for none
		/// </summary>
		private static readonly int LoadKey = "kriona.VikingVillages.vikingMovedLoad".GetStableHashCode();

		/// <summary>
		/// Checks whether an item is left behind by the biomes alone - only by vikings coming from a harder biome than
		/// the village's, with an item no known way gets counted as from the biome they come from
		/// </summary>
		/// <param name="item">The index of the item's biome, or -1 when it isn't known (see ResourceBook.BiomeOf)</param>
		/// <param name="load">The index of the biome the vikings come from</param>
		/// <param name="village">The index of the village's biome</param>
		/// <returns>True when it is</returns>
		internal static bool Leaves(int item, int load, int village)
		{
			return(load > village && (item < 0 || item > village));
		}

		/// <summary>
		/// Checks whether vikings moving to a village leave an item behind
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="load">The index of the biome they come from</param>
		/// <param name="village">The index of the village's biome</param>
		/// <returns>True when they do</returns>
		public static bool Leaves(ItemDrop.ItemData item, int load, int village)
		{
			if (load <= village || item.m_dropPrefab == null || VikingFood.IsFood(item) || NoLoot.IsGiven(item))
			{
				return(false);
			}
			ResourceBook book = ResourceBookGame.Get();
			return(Leaves(((book != null) ? book.BiomeOf(PrefabNames.Of(item.m_dropPrefab)) : -1), load, village));
		}

		/// <summary>
		/// Notes the biome a viking joining a village brings its loot from, when it's harder than the village's, for it to
		/// leave behind what it has to (see Update) - its own biome, or that of the village it comes from when that's
		/// harder
		/// </summary>
		/// <param name="viking">The viking's ZDO, owned by this client</param>
		/// <param name="from">The farm of the village it comes from, or zero for none</param>
		/// <param name="village">The village it joins</param>
		public static void NoteJoined(ZDO viking, Vector3 from, Village village)
		{
			VikingData data = VikingData.FromBytes(viking.GetByteArray(VikingCore.DataKey));
			int load = Mathf.Max(((data != null) ? data.Biome : -1), ((from != Vector3.zero) ? VillageCooking.BiomeAt(from) : -1));
			viking.Set(LoadKey, ((load > VillageCooking.VillageBiome(village)) ? load : 0));
		}

		/// <summary>
		/// Has a viking that just joined a village leave behind what it carries from harder biomes, before it puts any of
		/// it away
		/// </summary>
		/// <param name="viking">The viking, owned by this client</param>
		/// <param name="village">Its village</param>
		public static void Update(Humanoid viking, Village village)
		{
			ZDO zdo = viking.m_nview.GetZDO();
			int load = zdo.GetInt(LoadKey, 0);
			if (load == 0)
			{
				return;
			}
			zdo.Set(LoadKey, 0);
			int biome = VillageCooking.VillageBiome(village);
			int left = Remove(viking.GetInventory(), (ItemDrop.ItemData item) => VikingItems.IsCarried(item) && Leaves(item, load, biome));
			if (left > 0)
			{
				Plugin.Log.LogInfo(TestLog.Name(zdo) + " left " + left + " items from harder biomes behind on the way to the village at " + Coords.Of(village.Farm));
			}
		}

		/// <summary>
		/// Leaves behind what a cart coming to a village holds from harder biomes
		/// </summary>
		/// <param name="cart">The cart</param>
		/// <param name="village">The village</param>
		public static void Empty(Vagon cart, Village village)
		{
			ZDO zdo = cart.m_nview.GetZDO();
			int load = VillageCarts.BiomeOf(zdo);
			int biome = VillageCooking.VillageBiome(village);
			if (load <= biome || !VillageCarts.HoldsAnything(cart))
			{
				return;
			}
			if (!cart.m_nview.IsOwner())
			{
				cart.m_nview.ClaimOwnership();
			}
			int left = Remove(cart.m_container.GetInventory(), (ItemDrop.ItemData item) => Leaves(item, load, biome));
			if (left > 0)
			{
				Plugin.Log.LogInfo("Cart: " + left + " items from harder biomes were left behind on the way to the village at " + Coords.Of(village.Farm));
			}
		}

		/// <summary>
		/// Takes items out of an inventory for good
		/// </summary>
		/// <param name="inventory">The inventory</param>
		/// <param name="leaves">Which items go</param>
		/// <returns>How many went, counting every item of a stack</returns>
		private static int Remove(Inventory inventory, System.Predicate<ItemDrop.ItemData> leaves)
		{
			int count = 0;
			foreach (ItemDrop.ItemData item in inventory.GetAllItems().FindAll(leaves))
			{
				count += item.m_stack;
				inventory.RemoveItem(item);
			}
			if (count > 0)
			{
				TestLog.Count("Travel", "items from harder biomes left behind", count);
			}
			return(count);
		}
	}
}
