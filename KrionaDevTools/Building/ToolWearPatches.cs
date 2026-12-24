using HarmonyLib;

namespace KrionaDevTools
{
	/// <summary>
	/// Keeps the hammer, hoe, cultivator and other building tools from wearing down as they build or take down while
	/// build costs are off, as the game's nocost turns them off
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.GetPlaceDurability))]
	public static class ToolPlaceWearPatch
	{
		/// <summary>
		/// Takes nothing off the tool while build costs are off
		/// </summary>
		/// <param name="__instance">The player using the tool</param>
		/// <param name="__result">How much the tool wears, set to none</param>
		private static void Postfix(Player __instance, ref float __result)
		{
			if (__instance.NoCostCheat())
			{
				__result = 0f;
			}
		}
	}

	/// <summary>
	/// Keeps the hammer from wearing down as it repairs while build costs are off, putting back what the repair took
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.Repair))]
	public static class ToolRepairWearPatch
	{
		/// <summary>
		/// Notes how worn the tool is before the repair
		/// </summary>
		/// <param name="toolItem">The tool</param>
		/// <param name="__state">Set to its durability</param>
		private static void Prefix(ItemDrop.ItemData toolItem, out float __state)
		{
			__state = ((toolItem != null) ? toolItem.m_durability : 0f);
		}

		/// <summary>
		/// Puts back the durability the repair took while build costs are off
		/// </summary>
		/// <param name="__instance">The player repairing</param>
		/// <param name="toolItem">The tool</param>
		/// <param name="__state">Its durability before the repair</param>
		private static void Postfix(Player __instance, ItemDrop.ItemData toolItem, float __state)
		{
			if (toolItem != null && __instance.NoCostCheat() && toolItem.m_durability < __state)
			{
				toolItem.m_durability = __state;
			}
		}
	}
}
