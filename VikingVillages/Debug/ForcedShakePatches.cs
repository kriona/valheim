using HarmonyLib;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// Moves a viking taken over for a handshake on command in place of its whole update - its village life, its
	/// Dvergr's life and the game's AI (see ForcedShake)
	/// </summary>
	[HarmonyPatch(typeof(VikingAI), nameof(VikingAI.UpdateAI))]
	public static class ForcedShakeVikingPatch
	{
		/// <summary>
		/// Moves the viking when it's taken over
		/// </summary>
		/// <param name="__instance">The viking's AI</param>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="__result">Whether the update was handled, set to true</param>
		/// <returns>False when it's taken over, to skip its update</returns>
		[HarmonyPriority(Priority.First)]
		private static bool Prefix(VikingAI __instance, float dt, ref bool __result)
		{
			if (!ForcedShake.Drive(__instance, dt))
			{
				return(true);
			}
			__result = true;
			return(false);
		}
	}

	/// <summary>
	/// Moves one of the game's Dvergr taken over for a handshake on command in place of its AI's update, and its
	/// envoy's life (see ForcedShake and EnvoyAIPatch)
	/// </summary>
	[HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.UpdateAI))]
	public static class ForcedShakeMonsterPatch
	{
		/// <summary>
		/// Moves the creature when it's taken over
		/// </summary>
		/// <param name="__instance">The creature's AI</param>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="__result">Whether the update was handled, set to true</param>
		/// <returns>False when it's taken over, to skip its update</returns>
		[HarmonyPriority(Priority.First)]
		private static bool Prefix(MonsterAI __instance, float dt, ref bool __result)
		{
			if (!ForcedShake.Drive(__instance, dt))
			{
				return(true);
			}
			__result = true;
			return(false);
		}
	}
}
