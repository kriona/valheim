using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps every player from renaming a village's portal or a city's hub portal, whose names join them to the
	/// villages the vikings travel to (see PortalLockPatches)
	/// </summary>
	internal static class PortalLock
	{
		/// <summary>
		/// Checks whether a portal's name is locked - a village's portal, at either end (see VillagePortals.VillageKey),
		/// or one of a city's hub portals (see CityHub.IsHubPortal)
		/// </summary>
		/// <param name="portal">The portal</param>
		/// <returns>True when no player can rename it</returns>
		public static bool IsLocked(TeleportWorld portal)
		{
			ZNetView view = ((portal != null) ? portal.m_nview : null);
			if (view == null || !view.IsValid())
			{
				return(false);
			}
			if (view.GetZDO().GetVec3(VillagePortals.VillageKey, Vector3.zero) != Vector3.zero)
			{
				return(true);
			}
			return(CityHub.IsHubPortal(portal.transform.position));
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
