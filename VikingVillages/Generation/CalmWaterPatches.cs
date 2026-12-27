using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Calms a zone's water as it loads when it's in or beside an area of calm water (see CalmWater)
	/// </summary>
	[HarmonyPatch(typeof(WaterVolume), nameof(WaterVolume.Start))]
	public static class CalmWaterLoadPatch
	{
		/// <summary>
		/// Calms it once the game has worked out how deep it is
		/// </summary>
		/// <param name="__instance">The zone's water</param>
		private static void Postfix(WaterVolume __instance)
		{
			CalmWater.Loaded(__instance);
		}
	}
}
