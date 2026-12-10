using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Takes the rename line out of a locked portal's hover text (see PortalLock)
	/// </summary>
	[HarmonyPatch(typeof(TeleportWorld), nameof(TeleportWorld.GetHoverText))]
	public static class PortalLockHoverPatch
	{
		/// <summary>
		/// Drops the line offering to rename the portal when its name is locked
		/// </summary>
		/// <param name="__instance">The portal</param>
		/// <param name="__result">The hover text</param>
		private static void Postfix(TeleportWorld __instance, ref string __result)
		{
			if (Localization.instance == null || !PortalLock.IsLocked(__instance))
			{
				return;
			}
			string useLine = Localization.instance.Localize("[<color=yellow><b>$KEY_Use</b></color>] $piece_portal_settag");
			__result = PortalLock.WithoutRename(__result, useLine);
		}
	}

	/// <summary>
	/// Keeps the box for renaming a locked portal from opening (see PortalLock)
	/// </summary>
	[HarmonyPatch(typeof(TeleportWorld), nameof(TeleportWorld.Interact))]
	public static class PortalLockInteractPatch
	{
		/// <summary>
		/// Skips the game's interaction when the portal's name is locked
		/// </summary>
		/// <param name="__instance">The portal</param>
		/// <param name="__result">Whether the interaction was handled</param>
		/// <returns>False to skip the game's interaction</returns>
		private static bool Prefix(TeleportWorld __instance, ref bool __result)
		{
			if (!PortalLock.IsLocked(__instance))
			{
				return(true);
			}
			__result = false;
			return(false);
		}
	}
}
