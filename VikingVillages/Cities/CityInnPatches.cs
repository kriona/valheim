using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Counts a tavern bed rented to the local player as their current bed while it's their spawn point (see
	/// CityInn.IsCurrent), so the game respawns them there, sleeps them there and shows it as theirs, as it does a bed
	/// they own
	/// </summary>
	[HarmonyPatch(typeof(Bed), nameof(Bed.IsCurrent))]
	public static class RentedBedCurrentPatch
	{
		/// <summary>
		/// Answers true for a bed rented to the local player that's their spawn point
		/// </summary>
		/// <param name="__instance">The bed</param>
		/// <param name="__result">Whether it's their current bed</param>
		private static void Postfix(Bed __instance, ref bool __result)
		{
			if (!__result)
			{
				__result = CityInn.IsCurrent(__instance);
			}
		}
	}
}
