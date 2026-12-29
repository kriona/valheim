using System;
using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Takes away what a dying creature mustn't leave behind (see NoLoot) as it dies on its owner
	/// </summary>
	/// <remarks>
	/// Runs before VikingDeathPatch makes a viking's tombstone or saves its things for the zombie it rises as
	/// </remarks>
	[HarmonyPatch(typeof(Character), nameof(Character.OnDeath))]
	public static class NoLootDeathPatch
	{
		/// <summary>
		/// Takes it away before the game drops it
		/// </summary>
		/// <param name="__instance">The creature dying</param>
		[HarmonyPriority(Priority.First)]
		private static void Prefix(Character __instance)
		{
			if (__instance.m_nview != null && __instance.m_nview.IsValid() && __instance.m_nview.IsOwner())
			{
				NoLoot.OnDeath(__instance);
			}
		}
	}

	/// <summary>
	/// Keeps the player from taking what a viking doesn't part with out of its inventory (see NoLoot.Locks)
	/// </summary>
	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnSelectedItem))]
	public static class LockedItemPatch
	{
		/// <summary>
		/// Skips picking up, moving, dropping or splitting such an item, and swapping one of the player's for it, telling
		/// them why - an inventory only to look at says why itself (see ViewOnlyChests)
		/// </summary>
		/// <param name="__instance">The game's inventory window</param>
		/// <param name="grid">The grid clicked in</param>
		/// <param name="item">The item clicked, or null</param>
		/// <returns>False for such an item, to skip it</returns>
		private static bool Prefix(InventoryGui __instance, InventoryGrid grid, ItemDrop.ItemData item)
		{
			if (item == null || grid != __instance.m_containerGrid || !VikingInventory.Showing(__instance) || ViewOnlyChests.Showing(__instance) || !NoLoot.Locks(VikingInventory.OpenViking(), item))
			{
				return(true);
			}
			VillageFavor.Refuse(NoLoot.Refusal(LivingVikingBody.NameOf(VikingInventory.OpenViking())));
			return(false);
		}
	}

	/// <summary>
	/// Notes what the player puts in an open viking's inventory with ctrl-click as given (see NoLoot.IsGiven)
	/// </summary>
	[HarmonyPatch(typeof(Inventory), nameof(Inventory.MoveItemToThis), new Type[] { typeof(Inventory), typeof(ItemDrop.ItemData) })]
	public static class GiveItemPatch
	{
		/// <summary>
		/// Notes the item before it moves
		/// </summary>
		/// <param name="__instance">The inventory it moves to</param>
		/// <param name="fromInventory">The inventory it moves from</param>
		/// <param name="item">The item</param>
		private static void Prefix(Inventory __instance, Inventory fromInventory, ItemDrop.ItemData item)
		{
			VikingInventory.BeforeMove(__instance, fromInventory, item);
		}

		/// <summary>
		/// Takes the note off what the player still has
		/// </summary>
		/// <param name="__instance">The inventory it moved to</param>
		/// <param name="fromInventory">The inventory it moved from</param>
		/// <param name="item">The item</param>
		private static void Postfix(Inventory __instance, Inventory fromInventory, ItemDrop.ItemData item)
		{
			VikingInventory.AfterMove(__instance, fromInventory, item);
		}
	}

	/// <summary>
	/// Notes what the player drags into an open viking's inventory as given (see NoLoot.IsGiven)
	/// </summary>
	[HarmonyPatch(typeof(Inventory), nameof(Inventory.MoveItemToThis), new Type[] { typeof(Inventory), typeof(ItemDrop.ItemData), typeof(int), typeof(int), typeof(int) })]
	public static class GiveDraggedItemPatch
	{
		/// <summary>
		/// Notes the item before it moves
		/// </summary>
		/// <param name="__instance">The inventory it moves to</param>
		/// <param name="fromInventory">The inventory it moves from</param>
		/// <param name="item">The item</param>
		private static void Prefix(Inventory __instance, Inventory fromInventory, ItemDrop.ItemData item)
		{
			VikingInventory.BeforeMove(__instance, fromInventory, item);
		}

		/// <summary>
		/// Takes the note off what the player still has
		/// </summary>
		/// <param name="__instance">The inventory it moved to</param>
		/// <param name="fromInventory">The inventory it moved from</param>
		/// <param name="item">The item</param>
		private static void Postfix(Inventory __instance, Inventory fromInventory, ItemDrop.ItemData item)
		{
			VikingInventory.AfterMove(__instance, fromInventory, item);
		}
	}
}
