using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Adds the key for keeping the vikings out of a chest in their village, or letting them use it again (see
	/// VillageChestUse), to the chest's hover text, below its own name and keys, and in debug mode what a city's chest is
	/// for (see CityStock) and why a viking couldn't get to it lately (see ChestMisses) - unless a ward keeps the player
	/// out of the chest
	/// </summary>
	[HarmonyPatch(typeof(Container), nameof(Container.GetHoverText))]
	public static class VillageChestUseHoverPatch
	{
		/// <summary>
		/// Puts the line below the chest's own hover text
		/// </summary>
		/// <param name="__instance">The chest looked at</param>
		/// <param name="__result">Its hover text</param>
		private static void Postfix(Container __instance, ref string __result)
		{
			if (__instance == null || (__instance.m_checkGuardStone && !PrivateArea.CheckAccess(__instance.transform.position, 0f, false)))
			{
				return;
			}
			string line = VillageChestUse.HoverLine(__instance);
			if (line != null)
			{
				__result = (string.IsNullOrEmpty(__result) ? line : __result + "\n" + line);
			}
			// In debug mode, a city's chest says what it's for
			ZDO zdo = ((__instance.m_nview != null && __instance.m_nview.IsValid()) ? __instance.m_nview.GetZDO() : null);
			string role = ((Player.m_debugMode && zdo != null) ? zdo.GetString(CityStock.RoleKey) : "");
			CityChests.Kept[] keeps = ((role.Length > 0) ? CityChests.KeepsOf(__instance) : null);
			if (keeps != null)
			{
				role += "\n" + CityChests.Describe(keeps, __instance);
			}
			if (role.Length > 0)
			{
				__result = (string.IsNullOrEmpty(__result) ? role : __result + "\n" + role);
			}
			string missed = (Player.m_debugMode ? ChestMisses.HoverLines(__instance) : null);
			if (missed != null)
			{
				__result = (string.IsNullOrEmpty(__result) ? missed : __result + "\n" + missed);
			}
		}
	}

	/// <summary>
	/// Keeps the vikings out of a chest in their village, or lets them use it again (see VillageChestUse), when a player
	/// uses it with the alternate use key on a gamepad, or with the lock key set to None (see LockKey) - the game's chest
	/// opens the same with either key, so the alternate use is free. A chest out of any village opens as usual
	/// </summary>
	[HarmonyPatch(typeof(Container), nameof(Container.Interact))]
	public static class VillageChestUseInteractPatch
	{
		/// <summary>
		/// Takes the alternate use for keeping the vikings out, in place of opening the chest
		/// </summary>
		/// <param name="__instance">The chest</param>
		/// <param name="character">Who uses it</param>
		/// <param name="hold">Whether the key is held</param>
		/// <param name="alt">Whether it's the alternate use</param>
		/// <param name="__result">Whether the use was handled</param>
		/// <returns>False to skip the game's use</returns>
		private static bool Prefix(Container __instance, Humanoid character, bool hold, bool alt, ref bool __result)
		{
			if (!LockKey.Use(alt) || hold || !(character is Player player) || !VillageChestUse.AltUse(player, __instance))
			{
				return(true);
			}
			__result = true;
			return(false);
		}
	}
}
