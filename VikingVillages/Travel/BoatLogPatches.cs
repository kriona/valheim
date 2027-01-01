using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Notes the damage the vikings' boats take, in test or debug mode, for the line written when one is destroyed (see
	/// BoatLog)
	/// </summary>
	[HarmonyPatch(typeof(WearNTear), nameof(WearNTear.ApplyDamage))]
	public static class BoatLogDamagePatch
	{
		/// <summary>
		/// Notes the damage before the game takes it off the boat's health
		/// </summary>
		/// <param name="__instance">The piece hurt</param>
		/// <param name="damage">How much</param>
		/// <param name="hitData">The hit, or null for wear</param>
		private static void Prefix(WearNTear __instance, float damage, HitData hitData)
		{
			if (PieceGone.Logging)
			{
				BoatLog.Damaging(__instance, damage, hitData);
			}
		}
	}
}
