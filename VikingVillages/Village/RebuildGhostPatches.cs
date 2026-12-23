using HarmonyLib;
using UnityEngine;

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
	/// Has a training dummy the local player builds back made the village's own (see VillageTraining.NotePlaced), and the
	/// pieces waiting to be built back looked up again as they place a piece, so one they've just built back stops
	/// showing at once (see RebuildGhosts.RefreshSoon)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.PlacePiece))]
	public static class RebuildGhostPlacedPatch
	{
		/// <summary>
		/// Notes a training dummy as the village's and looks the pieces up again
		/// </summary>
		/// <param name="__instance">The player</param>
		/// <param name="piece">The prefab of the piece placed</param>
		/// <param name="pos">Where it was placed</param>
		private static void Postfix(Player __instance, Piece piece, Vector3 pos)
		{
			if (__instance == Player.m_localPlayer)
			{
				if (piece.gameObject.name == VillageTraining.DummyPrefab)
				{
					VillageTraining.NotePlaced(pos);
				}
				RebuildGhosts.RefreshSoon();
			}
		}
	}
}
