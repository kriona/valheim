using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Snaps the local player's placement ghost onto a village piece waiting to be built back, once the game has placed
	/// it - both as it's shown and as the piece is placed, which places it again first (see RebuildGhosts.Snap)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.UpdatePlacementGhost))]
	public static class RebuildGhostSnapPatch
	{
		/// <summary>
		/// Snaps the ghost after the game has placed it
		/// </summary>
		/// <param name="__instance">The player</param>
		/// <param name="flashGuardStone">Whether a ward in the way flashes</param>
		private static void Postfix(Player __instance, bool flashGuardStone)
		{
			if (__instance == Player.m_localPlayer)
			{
				RebuildGhosts.Snap(__instance, flashGuardStone);
			}
		}
	}

	/// <summary>
	/// Has the pieces waiting to be built back looked up again as the local player places a piece, so one they've just
	/// built back stops showing at once (see RebuildGhosts.RefreshSoon)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.PlacePiece))]
	public static class RebuildGhostPlacedPatch
	{
		/// <summary>
		/// Looks the pieces up again
		/// </summary>
		/// <param name="__instance">The player</param>
		private static void Postfix(Player __instance)
		{
			if (__instance == Player.m_localPlayer)
			{
				RebuildGhosts.RefreshSoon();
			}
		}
	}
}
