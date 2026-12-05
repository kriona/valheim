using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Has the rest of a city's gates follow one of its pieces someone opens or closes (see CityGates.Follow) - on the
	/// piece's owner, where the use lands
	/// </summary>
	[HarmonyPatch(typeof(Door), nameof(Door.RPC_UseDoor))]
	public static class CityGateFollowPatch
	{
		/// <summary>
		/// Notes whether the piece was open before the use
		/// </summary>
		/// <param name="__instance">The piece</param>
		/// <param name="__state">Its state before the use</param>
		private static void Prefix(Door __instance, out int __state)
		{
			__state = ((__instance.m_nview != null && __instance.m_nview.IsValid()) ? __instance.m_nview.GetZDO().GetInt(ZDOVars.s_state) : 0);
		}

		/// <summary>
		/// Moves the rest of the gates once the piece has moved
		/// </summary>
		/// <param name="__instance">The piece</param>
		/// <param name="__state">Its state before the use</param>
		private static void Postfix(Door __instance, int __state)
		{
			if (__instance.m_nview == null || !__instance.m_nview.IsValid() || __instance.m_nview.GetZDO().GetInt(ZDOVars.s_state) == __state)
			{
				return;
			}
			CityGates.Follow(__instance);
		}
	}
}
