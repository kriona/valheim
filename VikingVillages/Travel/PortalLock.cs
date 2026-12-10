using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps every player from repointing a village's portal or a city's hub portal, whose names join them to the
	/// villages the vikings travel to - no one can rename one, and the server joins one only to another of them, so a
	/// player's portal given the same name never takes its place (see PortalLockPatches)
	/// </summary>
	internal static class PortalLock
	{
		/// <summary>
		/// Checks whether a portal is locked - a village's portal, at either end (see VillagePortals.VillageKey), or one
		/// of a city's hub portals (see CityHub.IsHubPortal)
		/// </summary>
		/// <param name="portal">The portal</param>
		/// <returns>True when no player can rename or repoint it</returns>
		public static bool IsLocked(TeleportWorld portal)
		{
			ZNetView view = ((portal != null) ? portal.m_nview : null);
			if (view == null || !view.IsValid())
			{
				return(false);
			}
			if (IsLocked(view.GetZDO()))
			{
				return(true);
			}
			return(CityHub.IsHubPortal(portal.transform.position));
		}

		/// <summary>
		/// Checks whether a portal is locked by its ZDO alone, for the server's portals that aren't loaded
		/// </summary>
		/// <param name="zdo">The portal's ZDO</param>
		/// <returns>True when no player can rename or repoint it</returns>
		public static bool IsLocked(ZDO zdo)
		{
			if (zdo == null)
			{
				return(false);
			}
			return(zdo.GetVec3(VillagePortals.VillageKey, Vector3.zero) != Vector3.zero || CityHub.IsHubPortal(zdo));
		}

		/// <summary>
		/// Checks whether the game may join two portals of the same name - both locked or neither
		/// </summary>
		/// <param name="firstLocked">Whether the one is locked</param>
		/// <param name="secondLocked">Whether the other is locked</param>
		/// <returns>True when they may be joined</returns>
		internal static bool MayJoin(bool firstLocked, bool secondLocked)
		{
			return(firstLocked == secondLocked);
		}

		/// <summary>
		/// Takes the line offering to rename a portal out of its hover text
		/// </summary>
		/// <param name="text">The hover text, as the game wrote it</param>
		/// <param name="useLine">The rename line, localized the way the game localizes it</param>
		/// <returns>The hover text without the line</returns>
		internal static string WithoutRename(string text, string useLine)
		{
			if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(useLine))
			{
				return(text);
			}
			int at = text.LastIndexOf(useLine, System.StringComparison.Ordinal);
			if (at < 0)
			{
				return(text);
			}
			return(text.Remove(at, useLine.Length).TrimEnd('\n'));
		}
	}
}
