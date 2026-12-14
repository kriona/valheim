using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Keeps monsters from seeking out a windmill a village or city built (see FarmMill.IsVillageMill) the way the game
	/// has them seek out a player's - one with no creature to go after looks for the nearest priority target in view
	/// (see MonsterAI.UpdateTarget). It's still a random target, which a monster after a player it can't reach hits
	/// when it's near, so a windmill in the way is still broken but no longer walked to across the farm
	/// </summary>
	[HarmonyPatch(typeof(Piece), nameof(Piece.IsPriorityTarget))]
	public static class VillageMillTargetPatch
	{
		/// <summary>
		/// Leaves a village's windmill out of the priority targets
		/// </summary>
		/// <param name="__instance">The piece</param>
		/// <param name="__result">Whether it's a priority target</param>
		private static void Postfix(Piece __instance, ref bool __result)
		{
			if (__result && FarmMill.IsVillageMill(__instance))
			{
				__result = false;
			}
		}
	}
}
