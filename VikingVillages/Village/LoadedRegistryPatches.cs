using HarmonyLib;
using Kriona.Shared;

namespace VikingVillages
{
	/// <summary>
	/// Notes each cooking station as it wakes (see LoadedObjects) - also while the mod is turned off, since it only
	/// notes what loads
	/// </summary>
	[HarmonyPatch(typeof(CookingStation), nameof(CookingStation.Awake))]
	[KeepPatched]
	public static class CookingStationLoadPatch
	{
		/// <summary>
		/// Notes the cooking station that woke
		/// </summary>
		/// <param name="__instance">The cooking station</param>
		private static void Postfix(CookingStation __instance)
		{
			LoadedObjects.CookingStations.Add(__instance);
		}
	}
}
