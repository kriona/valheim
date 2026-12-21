using HarmonyLib;
using Kriona.Ground;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Bends a PC or NPC viking's path around lit fires as the path is found, keeping it clear of their flames (see
	/// FireSafety) - and a dvergr's in a village (see FireDodge). A viking on a ladder's rungs keeps the end of the run
	/// first in its path, the way it climbs to before walking on (see LadderLinks.CornersKept)
	/// </summary>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.FindPath))]
	public static class VikingFirePathPatch
	{
		/// <summary>
		/// Bends the path when one was just found for a creature that keeps out of the flames, from after the corners it
		/// keeps on a ladder
		/// </summary>
		/// <param name="__instance">The AI finding its way</param>
		/// <param name="__result">Whether it found a path</param>
		private static void Postfix(BaseAI __instance, bool __result)
		{
			// A path found earlier and handed back again was bent when it was found
			if (!__result || __instance.m_lastFindPathTime != Time.time || __instance.m_character == null)
			{
				return;
			}
			if (VikingCore.IsPlayerLikeViking(__instance.m_character) || FireDodge.Avoids(__instance.m_character))
			{
				FireSafety.BendPath(__instance.m_character, __instance.m_path, LadderLinks.CornersKept(__instance.transform.position, __instance.m_path));
			}
		}
	}

	/// <summary>
	/// Runs one of the game's dvergr in a village out of a fire's flames before its AI's update (see FireDodge) - a
	/// dvergr viking runs out of them from its own AI (see DvergrVikingAI.TakeOver)
	/// </summary>
	[HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.UpdateAI))]
	public static class FireDodgePatch
	{
		/// <summary>
		/// Skips the AI's update while the creature runs out of the flames
		/// </summary>
		/// <param name="__instance">The AI</param>
		/// <param name="__result">Whether the AI's update ran, set when it's skipped</param>
		/// <returns>False to skip the AI's update</returns>
		private static bool Prefix(MonsterAI __instance, ref bool __result)
		{
			if (__instance is VikingAI || !FireDodge.Update(__instance))
			{
				return(true);
			}
			__result = true;
			return(false);
		}
	}

	/// <summary>
	/// Leaves out the game's own keeping away from fires for the dvergr in a village, who keep out of the flames the way
	/// the vikings do (see FireDodge). The game has the Ashlands' rogues circle away from any fire whose warmth reaches
	/// within 3 meters of them - 9 meters from a wall torch, 11 from a ceiling brazier - which holds them out of a city's
	/// shops and houses, short of wherever they're walking
	/// </summary>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.AvoidFire))]
	public static class FireAvoidPatch
	{
		/// <summary>
		/// Skips the game's keeping away from fires for one of the dvergr in a village
		/// </summary>
		/// <param name="__instance">The AI</param>
		/// <param name="__result">Whether it's keeping away from a fire, set to false when it's skipped</param>
		/// <returns>False to skip the game's keeping away</returns>
		private static bool Prefix(BaseAI __instance, ref bool __result)
		{
			if (__instance.m_character == null || !FireDodge.Avoids(__instance.m_character))
			{
				return(true);
			}
			__result = false;
			return(false);
		}
	}
}
