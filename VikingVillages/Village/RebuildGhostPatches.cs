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
	/// Has a training dummy the local player builds back made the village's own (see VillageTraining.NotePlaced), a
	/// city's chest they build back made the city's (see CityChests.NotePlaced), and the pieces waiting to be built back
	/// looked up again as they place a piece, so one they've just built back stops showing at once (see
	/// RebuildGhosts.RefreshSoon)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.PlacePiece))]
	public static class RebuildGhostPlacedPatch
	{
		/// <summary>
		/// Finds the city whose missing chest the piece builds back, while the chest is still missing
		/// </summary>
		/// <param name="__instance">The player</param>
		/// <param name="piece">The prefab of the piece being placed</param>
		/// <param name="pos">Where it's being placed</param>
		/// <param name="__state">Set to the city, or null when it builds back no city's chest</param>
		private static void Prefix(Player __instance, Piece piece, Vector3 pos, out Village __state)
		{
			__state = ((__instance == Player.m_localPlayer) ? CityChests.MissingFrom(piece.gameObject, pos) : null);
		}

		/// <summary>
		/// Notes a training dummy as the village's, or a chest as the city's, and looks the pieces up again
		/// </summary>
		/// <param name="__instance">The player</param>
		/// <param name="piece">The prefab of the piece placed</param>
		/// <param name="pos">Where it was placed</param>
		/// <param name="__state">The city whose missing chest it builds back, or null</param>
		private static void Postfix(Player __instance, Piece piece, Vector3 pos, Village __state)
		{
			if (__instance == Player.m_localPlayer)
			{
				if (__state != null)
				{
					CityChests.NotePlaced(__state, piece.gameObject, pos);
				}
				if (piece.gameObject.name == VillageTraining.DummyPrefab)
				{
					VillageTraining.NotePlaced(pos);
				}
				RebuildGhosts.RefreshSoon();
			}
		}
	}
}
