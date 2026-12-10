using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps the pins put down for villages and cities on the map when the player right-clicks or uses the gamepad to
	/// take a pin off, taking off the nearest other pin instead (see VillageMapPins.Keeps)
	/// </summary>
	[HarmonyPatch(typeof(Minimap), nameof(Minimap.RemovePin), new[] { typeof(Vector3), typeof(float) })]
	public static class VillageMapPinRemovePatch
	{
		/// <summary>
		/// Takes off the nearest pin that isn't a village's or city's in place of the game's choice, when the game's
		/// choice is one
		/// </summary>
		/// <param name="__instance">The map</param>
		/// <param name="pos">Where the player pointed</param>
		/// <param name="radius">How far from it the pin can be</param>
		/// <param name="__result">Whether a pin was taken off</param>
		/// <returns>False to skip the game's own</returns>
		private static bool Prefix(Minimap __instance, Vector3 pos, float radius, ref bool __result)
		{
			if (!VillageMapPins.Keeps(__instance.GetClosestPin(pos, radius)))
			{
				return(true);
			}
			Minimap.PinData pin = VillageMapPins.ClosestRemovable(__instance, pos, radius);
			if (pin != null)
			{
				__instance.RemovePin(pin);
			}
			__result = (pin != null);
			return(false);
		}
	}
}
