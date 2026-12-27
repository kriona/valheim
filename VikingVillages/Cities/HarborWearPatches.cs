using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Has the game work out a harbor's large poles' wear as it does a piece that needs no roof, like marble (see
	/// HarborWear)
	/// </summary>
	[HarmonyPatch(typeof(WearNTear), nameof(WearNTear.UpdateWear))]
	public static class HarborWearPatch
	{
		/// <summary>
		/// Marks the pole as needing no roof while its wear is worked out
		/// </summary>
		/// <param name="__instance">The piece</param>
		/// <param name="__state">Set to whether it was marked</param>
		private static void Prefix(WearNTear __instance, out bool __state)
		{
			__state = (__instance.m_noRoofWear && HarborWear.Spares(__instance));
			if (__state)
			{
				__instance.m_noRoofWear = false;
			}
		}

		/// <summary>
		/// Puts the mark back, even when working out the wear failed
		/// </summary>
		/// <param name="__instance">The piece</param>
		/// <param name="__state">Whether it was marked</param>
		private static void Finalizer(WearNTear __instance, bool __state)
		{
			if (__state)
			{
				__instance.m_noRoofWear = true;
			}
		}
	}
}
