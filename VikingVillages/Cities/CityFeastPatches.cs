using System.Collections.Generic;
using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Keeps players from eating a city's feasts (see CityFeasts)
	/// </summary>
	[HarmonyPatch(typeof(Feast), nameof(Feast.Interact))]
	public static class CityFeastEatPatch
	{
		/// <summary>
		/// Tells the player the feast is the city's rather than having them eat it
		/// </summary>
		/// <param name="__instance">The feast</param>
		/// <param name="hold">Whether the player holds the key down</param>
		/// <param name="__result">Set to false</param>
		/// <returns>False for a city's feast, to skip eating it</returns>
		private static bool Prefix(Feast __instance, bool hold, ref bool __result)
		{
			if (!CityFeasts.IsCitys(__instance.m_nview))
			{
				return(true);
			}
			__result = false;
			if (!hold)
			{
				CityFeasts.Refuse();
			}
			return(false);
		}
	}

	/// <summary>
	/// Shows only the name of a city's feast, without the key to eat it
	/// </summary>
	[HarmonyPatch(typeof(Feast), nameof(Feast.GetHoverText))]
	public static class CityFeastHoverPatch
	{
		/// <summary>
		/// Leaves the feast's name
		/// </summary>
		/// <param name="__instance">The feast</param>
		/// <param name="__result">The text shown</param>
		private static void Postfix(Feast __instance, ref string __result)
		{
			if (__result.Length > 0 && CityFeasts.IsCitys(__instance.m_nview))
			{
				__result = Localization.instance.Localize(__instance.GetHoverName());
			}
		}
	}

	/// <summary>
	/// Keeps players from eating or picking up a city's feast as the item it also is
	/// </summary>
	[HarmonyPatch(typeof(ItemDrop), nameof(ItemDrop.Interact))]
	public static class CityFeastPickupPatch
	{
		/// <summary>
		/// Tells the player the feast is the city's rather than having them take it
		/// </summary>
		/// <param name="__instance">The item</param>
		/// <param name="repeat">Whether the player holds the key down</param>
		/// <param name="__result">Set to false</param>
		/// <returns>False for a city's feast, to skip taking it</returns>
		private static bool Prefix(ItemDrop __instance, bool repeat, ref bool __result)
		{
			if (!CityFeasts.IsCitys(__instance.m_nview))
			{
				return(true);
			}
			__result = false;
			if (!repeat)
			{
				CityFeasts.Refuse();
			}
			return(false);
		}
	}

	/// <summary>
	/// Shows only the name of a city's feast as the item it also is
	/// </summary>
	[HarmonyPatch(typeof(ItemDrop), nameof(ItemDrop.GetHoverText))]
	public static class CityFeastItemHoverPatch
	{
		/// <summary>
		/// Leaves the feast's name
		/// </summary>
		/// <param name="__instance">The item</param>
		/// <param name="__result">The text shown</param>
		private static void Postfix(ItemDrop __instance, ref string __result)
		{
			if (CityFeasts.IsCitys(__instance.m_nview))
			{
				__result = Localization.instance.Localize(__instance.GetHoverName());
			}
		}
	}

	/// <summary>
	/// Keeps players from taking a city's feast away with a Serving Tray
	/// </summary>
	[HarmonyPatch(typeof(Piece), nameof(Piece.CanBeRemoved))]
	public static class CityFeastRemovePatch
	{
		/// <summary>
		/// Answers false for a city's feast
		/// </summary>
		/// <param name="__instance">The piece</param>
		/// <param name="__result">Whether it can be removed</param>
		private static void Postfix(Piece __instance, ref bool __result)
		{
			if (__result && CityFeasts.IsCitys(__instance.m_nview))
			{
				__result = false;
			}
		}
	}

	/// <summary>
	/// Has a city's feast drop nothing when it breaks, so breaking one doesn't give a player the feast
	/// </summary>
	[HarmonyPatch(typeof(Piece), nameof(Piece.DropResources))]
	public static class CityFeastDropPatch
	{
		/// <summary>
		/// Skips dropping what the feast was set out from
		/// </summary>
		/// <param name="__instance">The piece</param>
		/// <returns>False for a city's feast</returns>
		private static bool Prefix(Piece __instance)
		{
			return(!CityFeasts.IsCitys(__instance.m_nview));
		}
	}

	/// <summary>
	/// Keeps players from taking the feasts out of a city's chests
	/// </summary>
	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnSelectedItem))]
	public static class CityFeastSelectPatch
	{
		/// <summary>
		/// Skips picking up a feast in a city's chest, or swapping another item with it
		/// </summary>
		/// <param name="__instance">The game's inventory window</param>
		/// <param name="grid">The grid clicked in</param>
		/// <param name="item">The item clicked, or null</param>
		/// <returns>False for such a feast, to skip it</returns>
		private static bool Prefix(InventoryGui __instance, InventoryGrid grid, ItemDrop.ItemData item)
		{
			if (grid != __instance.m_containerGrid || !CityFeasts.KeptFromPlayers(__instance.m_currentContainer, item))
			{
				return(true);
			}
			CityFeasts.Refuse();
			return(false);
		}
	}

	/// <summary>
	/// Leaves the feasts in a city's chest when a player takes everything from it
	/// </summary>
	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnTakeAll))]
	public static class CityFeastTakeAllPatch
	{
		/// <summary>
		/// Sets the chest's feasts aside while the game moves the rest
		/// </summary>
		/// <param name="__instance">The game's inventory window</param>
		/// <param name="__state">Set to the feasts, or null when it has none</param>
		private static void Prefix(InventoryGui __instance, out List<ItemDrop.ItemData> __state)
		{
			__state = null;
			Container chest = __instance.m_currentContainer;
			if (chest == null)
			{
				return;
			}
			List<ItemDrop.ItemData> feasts = chest.GetInventory().m_inventory.FindAll((ItemDrop.ItemData item) => CityFeasts.KeptFromPlayers(chest, item));
			if (feasts.Count > 0)
			{
				__state = feasts;
				chest.GetInventory().m_inventory.RemoveAll(feasts.Contains);
			}
		}

		/// <summary>
		/// Puts the feasts back in the chest
		/// </summary>
		/// <param name="__instance">The game's inventory window</param>
		/// <param name="__state">The feasts, or null when it has none</param>
		private static void Finalizer(InventoryGui __instance, List<ItemDrop.ItemData> __state)
		{
			if (__state != null)
			{
				Inventory inventory = __instance.m_currentContainer.GetInventory();
				inventory.m_inventory.AddRange(__state);
				inventory.Changed();
			}
		}
	}
}
