using System.Collections.Generic;
using HarmonyLib;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Leaves the trader camps no player has found yet out of the icons the server shows on its own map and sends every
	/// player (see CampIcons.Filter)
	/// </summary>
	[HarmonyPatch(typeof(ZoneSystem), nameof(ZoneSystem.GetLocationIcons))]
	public static class CampIconsPatch
	{
		/// <summary>
		/// Takes the camps not found yet out of the icons the game gathered
		/// </summary>
		/// <param name="icons">The icons, by where each location stands</param>
		private static void Postfix(Dictionary<Vector3, string> icons)
		{
			CampIcons.Filter(icons);
		}
	}

	/// <summary>
	/// Notes the trader camps players come near on the server (see CampIcons.Track) - also while the mod is off, so a
	/// camp found meanwhile stays found once it's back on
	/// </summary>
	[HarmonyPatch(typeof(ZoneSystem), nameof(ZoneSystem.Update))]
	[KeepPatched]
	public static class CampIconsTrackPatch
	{
		/// <summary>
		/// Looks for camps a player has come near after the game has laid out the ground around them this frame
		/// </summary>
		private static void Postfix()
		{
			CampIcons.Track();
		}
	}
}
