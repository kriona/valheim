using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Notes the food the local player takes from a village chest or puts in it, for the test log's food ledger (see
	/// FoodLedger.PlayerOpened) - the game marks a chest in use only as the local player opens it and closes it
	/// </summary>
	[HarmonyPatch(typeof(Container), nameof(Container.SetInUse))]
	public static class FoodLedgerChestPatch
	{
		/// <summary>
		/// Notes the chest's food as the player opens it, and what changed as they close it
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
				FoodLedger.PlayerOpened(__instance);
			}
			else
			{
				FoodLedger.PlayerClosed(__instance);
			}
		}
	}
}
