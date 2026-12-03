using HarmonyLib;
using Kriona.Ground;
using UnityEngine;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// Bends a valkyrie's path around lit fires as it's found, keeping her clear of their flames (see FireSafety) - she
	/// runs out of flames she gets too near from her AI's update (see ValkyrieAIFlightPatch)
	/// </summary>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.FindPath))]
	internal static class ValkyrieFirePathPatch
	{
		/// <summary>
		/// Bends the path when one was just found for a valkyrie
		/// </summary>
		/// <param name="__instance">The AI finding its way</param>
		/// <param name="__result">Whether it found a path</param>
		private static void Postfix(BaseAI __instance, bool __result)
		{
			// A path found earlier and handed back again was bent when it was found
			if (!__result || __instance.m_lastFindPathTime != Time.time || __instance.m_character == null || __instance.GetComponent<ValkyrieFlight>() == null)
			{
				return;
			}
			FireSafety.BendPath(__instance.m_character, __instance.m_path);
		}
	}
}
