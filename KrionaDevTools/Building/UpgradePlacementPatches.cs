using HarmonyLib;
using UnityEngine;

namespace KrionaDevTools
{
	/// <summary>
	/// Lets crafting station upgrades be placed anywhere while build costs are off - with no station near, close to other
	/// upgrades, or on a surface the piece doesn't allow. Wards, places nobody can build in and players in the way still
	/// stop them
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.UpdatePlacementGhost))]
	public static class UpgradePlacementPatch
	{
		/// <summary>
		/// Marks an upgrade's placement ghost as placeable when only the piece's own rules stop it. The game keeps just the
		/// last reason it found, which can hide a ward or a no-build place behind one of those rules, so those are checked
		/// again. Runs before Viking Villages' patches, which have the last word on ghosts in its villages and cities
		/// </summary>
		/// <param name="__instance">The player placing the upgrade</param>
		[HarmonyPriority(Priority.High)]
		private static void Postfix(Player __instance)
		{
			GameObject ghost = __instance.m_placementGhost;
			if (ghost == null || !ghost.activeSelf || !__instance.NoCostCheat() || !IsPieceRule(__instance.m_placementStatus) || ghost.GetComponent<StationExtension>() == null)
			{
				return;
			}
			Player.PlacementStatus status = Player.PlacementStatus.Valid;
			if (Location.IsInsideNoBuildLocation(ghost.transform.position))
			{
				status = Player.PlacementStatus.NoBuildZone;
			}
			else if (!PrivateArea.CheckAccess(ghost.transform.position, 0f, false))
			{
				status = Player.PlacementStatus.PrivateZone;
			}
			else if (__instance.CheckPlacementGhostVSPlayers())
			{
				status = Player.PlacementStatus.BlockedbyPlayer;
			}
			__instance.m_placementStatus = status;
			__instance.SetPlacementGhostValid(status == Player.PlacementStatus.Valid);
		}

		/// <summary>
		/// Checks whether a ghost can't be placed because of the piece's own rules, like needing a station or more space,
		/// rather than because of a ward, a no-build place, a player in the way or nothing to place it on
		/// </summary>
		/// <param name="status">The ghost's placement status</param>
		/// <returns>True for the piece's own rules</returns>
		private static bool IsPieceRule(Player.PlacementStatus status)
		{
			switch (status)
			{
				case Player.PlacementStatus.Valid:
				case Player.PlacementStatus.NoRayHits:
				case Player.PlacementStatus.NoBuildZone:
				case Player.PlacementStatus.PrivateZone:
				case Player.PlacementStatus.BlockedbyPlayer:
					return(false);
				default:
					return(true);
			}
		}
	}
}
