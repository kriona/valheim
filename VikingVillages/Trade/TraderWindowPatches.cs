using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Has the game count a merchant's window or a village viking's trade as its store being open (see TraderWindow and
	/// VillageTradeWindow), so it frees the mouse, keeps the player's keys from moving them and doesn't open the menu on
	/// the Escape that closes it
	/// </summary>
	[HarmonyPatch(typeof(StoreGui), nameof(StoreGui.IsVisible))]
	public static class TraderWindowVisiblePatch
	{
		/// <summary>
		/// Counts the trade windows as the store
		/// </summary>
		/// <param name="__result">Whether the store is open</param>
		private static void Postfix(ref bool __result)
		{
			if (!__result && (TraderWindow.IsVisible() || VillageTradeWindow.IsVisible()))
			{
				__result = true;
			}
		}
	}
}
