using HarmonyLib;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Shows the build menu's pieces in color while the local player has build costs turned off - the game grays a
	/// piece's icon when the player doesn't carry its materials, though nocost places it without them (see
	/// Player.PlacePiece)
	/// </summary>
	[HarmonyPatch(typeof(BuildUiPieceButton), nameof(BuildUiPieceButton.UpdateRequirements))]
	public static class NoCostIconsPatch
	{
		/// <summary>
		/// Shows the piece's icon in color when the player has build costs turned off
		/// </summary>
		/// <param name="__instance">The piece's button in the build menu</param>
		private static void Postfix(BuildUiPieceButton __instance)
		{
			if (Player.m_localPlayer != null && Player.m_localPlayer.NoCostCheat())
			{
				__instance.m_icon.color = Color.white;
			}
		}
	}
}
