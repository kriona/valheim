using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a village's piece from wearing as it wakes, until its village has been put right (see VillageSupport)
	/// </summary>
	[HarmonyPatch(typeof(WearNTear), nameof(WearNTear.Awake))]
	public static class VillageSupportAwakePatch
	{
		/// <summary>
		/// Notes the piece once it has woken
		/// </summary>
		/// <param name="__instance">The piece</param>
		private static void Postfix(WearNTear __instance)
		{
			VillageSupport.OnAwake(__instance);
		}
	}

	/// <summary>
	/// Skips a village's piece's wear - breaking for want of support among it - while it's kept from wearing (see
	/// VillageSupport)
	/// </summary>
	[HarmonyPatch(typeof(WearNTear), nameof(WearNTear.UpdateWear))]
	public static class VillageSupportWearPatch
	{
		/// <summary>
		/// Skips the update for a piece kept from wearing
		/// </summary>
		/// <param name="__instance">The piece</param>
		/// <returns>False to skip it</returns>
		private static bool Prefix(WearNTear __instance)
		{
			return(!VillageSupport.Holds(__instance));
		}
	}
}
