using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Notes what the local player takes from a village chest or puts in it, for the test log's resource and food
	/// ledgers (see ResourceLedger.PlayerOpened) - the game marks a chest in use only as the local player opens it and
	/// closes it
	/// </summary>
	[HarmonyPatch(typeof(Container), nameof(Container.SetInUse))]
	public static class ResourceLedgerChestPatch
	{
		/// <summary>
		/// Notes what the chest holds as the player opens it, and what changed as they close it
		/// </summary>
		/// <param name="__instance">The chest</param>
		/// <param name="inUse">Whether it's being opened</param>
		private static void Prefix(Container __instance, bool inUse)
		{
			// The game marks it in use every frame it's open, and only the first time changes anything
			if (__instance.m_inUse == inUse || __instance.m_nview == null || !__instance.m_nview.IsOwner())
			{
				return;
			}
			if (inUse)
			{
				ResourceLedger.PlayerOpened(__instance);
			}
			else
			{
				ResourceLedger.PlayerClosed(__instance);
			}
		}
	}

	/// <summary>
	/// Notes what the local player drops in a village, for the test log's resource ledger (see
	/// ResourceLedger.PlayerDropped)
	/// </summary>
	[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.DropItem))]
	public static class ResourceLedgerDropPatch
	{
		/// <summary>
		/// Notes the item and how many of it go, before the game takes them out of the inventory
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="amount">How many the player drops</param>
		/// <param name="__state">Set to the item's prefab name and how many, or a null name when it isn't noted</param>
		private static void Prefix(ItemDrop.ItemData item, int amount, out (string, int) __state)
		{
			__state = ((TestLog.On && item != null && item.m_dropPrefab != null && amount > 0) ? (item.m_dropPrefab.name, Mathf.Min(amount, item.m_stack)) : (null, 0));
		}

		/// <summary>
		/// Notes the drop once it's made
		/// </summary>
		/// <param name="__instance">Who dropped it</param>
		/// <param name="__result">Whether it was dropped</param>
		/// <param name="__state">The item's prefab name and how many</param>
		private static void Postfix(Humanoid __instance, bool __result, (string, int) __state)
		{
			if (__result && __state.Item1 != null)
			{
				ResourceLedger.PlayerDropped(__instance, __state.Item1, __state.Item2);
			}
		}
	}

	/// <summary>
	/// Notes what the local player picks up lying in a village, for the test log's resource ledger (see
	/// ResourceLedger.PlayerPickedUp)
	/// </summary>
	[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.Pickup))]
	public static class ResourceLedgerPickupPatch
	{
		/// <summary>
		/// Notes the item, how many and where it lies, before the game takes it away
		/// </summary>
		/// <param name="go">The item lying on the ground</param>
		/// <param name="__state">Set to the item's prefab name, how many and where it lies, or a null name when it
		/// isn't noted</param>
		private static void Prefix(GameObject go, out (string, int, Vector3) __state)
		{
			ItemDrop drop = ((TestLog.On && go != null) ? go.GetComponent<ItemDrop>() : null);
			bool noted = (drop != null && drop.m_itemData != null && drop.m_itemData.m_dropPrefab != null);
			__state = (noted ? (drop.m_itemData.m_dropPrefab.name, drop.m_itemData.m_stack, go.transform.position) : (null, 0, Vector3.zero));
		}

		/// <summary>
		/// Notes the pickup once it's made
		/// </summary>
		/// <param name="__instance">Who picked it up</param>
		/// <param name="__result">Whether it was picked up</param>
		/// <param name="__state">The item's prefab name, how many and where it lay</param>
		private static void Postfix(Humanoid __instance, bool __result, (string, int, Vector3) __state)
		{
			if (__result && __state.Item1 != null)
			{
				ResourceLedger.PlayerPickedUp(__instance, __state.Item1, __state.Item2, __state.Item3);
			}
		}
	}
}
