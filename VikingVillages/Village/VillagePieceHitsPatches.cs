using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Leaves a village's pieces whole when a living viking hits them (see VillagePieceHits.SparesPiece) - stopped where
	/// the hit is sent, on the client the swing, throw or arrow comes from
	/// </summary>
	[HarmonyPatch(typeof(WearNTear), nameof(WearNTear.Damage))]
	public static class VillagePieceHitPatch
	{
		/// <summary>
		/// Drops the hit when it's a living viking's on a village's piece
		/// </summary>
		/// <param name="__instance">The piece hit</param>
		/// <param name="hit">The hit</param>
		/// <returns>False to drop the hit, true to let the game send it</returns>
		private static bool Prefix(WearNTear __instance, HitData hit)
		{
			return(!VillagePieceHits.SparesPiece(__instance, hit));
		}
	}
}
