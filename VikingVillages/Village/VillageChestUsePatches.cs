using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Adds the key for keeping the vikings out of a chest in their village, or letting them use it again (see
	/// VillageChestUse), to the chest's hover text, below its own name and keys, and in debug mode what a city's chest is
	/// for and why a viking couldn't get to it lately, with the key that copies them (see ChestDebug) - unless a ward
	/// keeps the player out of the chest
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
			string debug = (Player.m_debugMode ? ChestDebug.Lines(__instance, ChestMisses.HoverWidth) : null);
			if (debug != null)
			{
				debug += "\n" + DebugCopy.Prompt("Copy debug info");
				__result = (string.IsNullOrEmpty(__result) ? debug : __result + "\n" + debug);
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
