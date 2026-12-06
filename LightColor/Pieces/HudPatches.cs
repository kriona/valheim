using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace LightColor
{
	/// <summary>
	/// Adds the color key to the hover text of pieces with lights
	/// </summary>
	[HarmonyPatch(typeof(Hud), nameof(Hud.UpdateCrosshair))]
	public static class HudUpdateCrosshairPatch
	{
		/// <summary>
		/// Appends the color line to the hover text, starting with the piece's name when it has no hover text of its own
		/// </summary>
		/// <param name="__instance">The HUD</param>
		/// <param name="player">The local player</param>
		private static void Postfix(Hud __instance, Player player)
		{
			KeyboardShortcut shortcut = Plugin.ColorKey.Value;
			if (shortcut.MainKey == KeyCode.None || TextViewer.instance.IsVisible())
			{
				return;
			}
			GameObject hover = player.GetHoverObject();
			if (hover == null)
			{
				return;
			}
			LightTint tint = hover.GetComponentInParent<LightTint>();
			if (tint == null || !tint.HasEffects || !AdminSync.CanChangeColors)
			{
				return;
			}
			string text = __instance.m_hoverName.text;
			if (text.Length == 0)
			{
				Piece piece = tint.GetComponent<Piece>();
				text = ((piece != null) ? piece.m_name : "");
			}
			string action = (tint.IsSign ? "Set text glow" : "Set light color");
			__instance.m_hoverName.text = Localization.instance.Localize(text + "\n[<color=yellow><b>" + shortcut + "</b></color>] " + action) + SettingNote(tint.GetText());
			__instance.m_crosshair.color = Color.yellow;
		}

		/// <summary>
		/// Shows a light's setting after its key, in ()s, as it was typed - shown as plain text, so a "&lt;" in it isn't
		/// read as formatting, and left out of the localizing, so a "$" in it isn't read as a word to translate
		/// </summary>
		/// <param name="setting">The setting, like "blue 150%", or "" when the light has its own</param>
		/// <returns>The note, starting with a space, or "" when there's no setting</returns>
		internal static string SettingNote(string setting)
		{
			string trimmed = (setting ?? "").Trim();
			if (trimmed.Length == 0)
			{
				return("");
			}
			return(" (<noparse>" + trimmed.Replace("</noparse>", "") + "</noparse>)");
		}
	}
}
