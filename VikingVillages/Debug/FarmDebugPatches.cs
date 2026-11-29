using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Shows what a village's field or pen is up to when the player looks at a piece of its fence with debug mode on -
	/// after the gate's own hover text, or on its own for a fence piece, which has none (see FarmDebug) - with the key
	/// that copies it (see DebugCopy)
	/// </summary>
	[HarmonyPatch(typeof(Hud), nameof(Hud.UpdateCrosshair))]
	public static class FarmDebugHoverPatch
	{
		/// <summary>
		/// Adds the field's or pen's description to the hover text
		/// </summary>
		/// <param name="__instance">The HUD</param>
		/// <param name="player">The local player</param>
		private static void Postfix(Hud __instance, Player player)
		{
			if (!Player.m_debugMode || player == null || __instance.m_hoverName == null || (TextViewer.instance != null && TextViewer.instance.IsVisible()))
			{
				return;
			}
			GameObject hover = player.GetHoverObject();
			Piece piece = ((hover != null) ? hover.GetComponentInParent<Piece>() : null);
			if (piece == null)
			{
				return;
			}
			string text = FarmDebug.Describe(piece);
			if (text.Length == 0)
			{
				return;
			}
			string own = __instance.m_hoverName.text;
			text += DebugCopy.HoverLine();
			__instance.m_hoverName.text = (string.IsNullOrEmpty(own) ? text : own + "\n" + text);
			__instance.m_crosshair.color = Color.yellow;
		}
	}
}
