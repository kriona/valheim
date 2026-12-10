using System.Collections.Generic;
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

	/// <summary>
	/// Keeps a locked portal's name as it is when it's set some way other than its rename box, like another mod's, on
	/// whichever game owns the portal (see PortalLock)
	/// </summary>
	[HarmonyPatch(typeof(TeleportWorld), nameof(TeleportWorld.RPC_SetTag))]
	public static class PortalLockSetTagPatch
	{
		/// <summary>
		/// Skips the game's renaming when the portal is locked
		/// </summary>
		/// <param name="__instance">The portal</param>
		/// <returns>False to skip the game's renaming</returns>
		private static bool Prefix(TeleportWorld __instance)
		{
			return(!PortalLock.IsLocked(__instance));
		}
	}

	/// <summary>
	/// Joins a locked portal only to another locked portal, and a player's portal only to another player's, on the
	/// server, which joins every portal of the same name - so a player's portal named after a village's or hub's portal
	/// waiting to be joined, or left on its own, never takes the place of the portal on its other side (see PortalLock)
	/// </summary>
	[HarmonyPatch(typeof(Game), nameof(Game.FindRandomUnconnectedPortal))]
	public static class PortalLockJoinPatch
	{
		/// <summary>
		/// Leaves the portals the one being joined may not be joined to out of those the game picks from
		/// </summary>
		/// <param name="portals">The world's portals, set to those it may be joined to</param>
		/// <param name="skip">The portal being joined</param>
		private static void Prefix(ref List<ZDO> portals, ZDO skip)
		{
			bool locked = PortalLock.IsLocked(skip);
			List<ZDO> allowed = new List<ZDO>(portals.Count);
			foreach (ZDO portal in portals)
			{
				if (PortalLock.MayJoin(locked, PortalLock.IsLocked(portal)))
				{
					allowed.Add(portal);
				}
			}
			portals = allowed;
		}
	}
}
