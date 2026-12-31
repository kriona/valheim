using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Updates the floats Vikings and Dvergr fish with (see FishingLine)
	/// </summary>
	[HarmonyPatch(typeof(FishingFloat), nameof(FishingFloat.FixedUpdate))]
	public static class FishingLineUpdatePatch
	{
		/// <summary>
		/// Updates the float in the game's place when a Viking or Dvergr fishes with it
		/// </summary>
		/// <param name="__instance">The float</param>
		/// <returns>True to run the game's own update, for a player's float</returns>
		private static bool Prefix(FishingFloat __instance)
		{
			return(!FishingLine.Update(__instance));
		}
	}
}
