using HarmonyLib;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// Has the local player call the valkyries for help when a monster hurts them (see ValkyrieHelp.OnHurt)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
	internal static class ValkyrieDistressPatch
	{
		/// <summary>
		/// Calls for help once the hit has landed, on the client that owns who was hurt
		/// </summary>
		/// <param name="__instance">Who was hit</param>
		/// <param name="hit">The hit</param>
		private static void Postfix(Character __instance, HitData hit)
		{
			if (__instance == null || hit == null || __instance.m_nview == null || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner())
			{
				return;
			}
			ValkyrieHelp.OnHurt(__instance, hit.GetAttacker());
		}
	}
}
