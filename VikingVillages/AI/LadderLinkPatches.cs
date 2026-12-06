using System.Collections.Generic;
using HarmonyLib;
using Kriona.Vikings;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Keeps the ends of a ladder's link in a viking's path as the game cleans the path up (see LadderLinks.KeepLinks),
	/// since its look along the navmesh for corners to leave out can pass under the floor at the link's head
	/// </summary>
	[HarmonyPatch(typeof(Pathfinding), nameof(Pathfinding.FindNextNode))]
	public static class LadderPathCleanPatch
	{
		/// <summary>
		/// Moves the next corner the game keeps back to a link's end, for a path found with the ladders' area in, as only
		/// a viking's are
		/// </summary>
		/// <param name="path">The path's corners</param>
		/// <param name="filter">What the path was found over</param>
		/// <param name="start">The corner it starts at</param>
		/// <param name="__result">The next corner to keep</param>
		private static void Postfix(List<Vector3> path, NavMeshQueryFilter filter, int start, ref int __result)
		{
			if ((filter.areaMask & LadderLinks.AreaMask) != 0)
			{
				__result = LadderLinks.KeepLinks(path, start, __result);
			}
		}
	}

	/// <summary>
	/// Keeps a viking climbing a ladder on the path it's following until it's off the ladder, rather than finding it
	/// again from part way up - which the game starts from the nearest navmesh, often the floor at the ladder's foot,
	/// turning the viking back down
	/// </summary>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.FindPath))]
	public static class LadderClimbPathPatch
	{
		/// <summary>
		/// Keeps the path a viking on a ladder found last, when it found one
		/// </summary>
		/// <param name="__instance">The AI finding a path</param>
		/// <param name="__result">Set to true, as it has a path, when it's kept</param>
		/// <returns>False to keep the path it has</returns>
		private static bool Prefix(BaseAI __instance, ref bool __result)
		{
			if (__instance.m_path.Count == 0 || !__instance.m_lastFindPathResult || !VikingCore.IsLivingViking(__instance.m_character) || !LadderLinks.OnLadder(__instance.transform.position, out _))
			{
				return(true);
			}
			__result = true;
			return(false);
		}
	}

	/// <summary>
	/// Keeps a viking on a ladder's steps moving straight up or down it, never off a side (see LadderRuns.SteerAlong) -
	/// after the rest of the mod has bent its move around others and away from ledges, so nothing turns it off the
	/// ladder after
	/// </summary>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.MoveTowards))]
	public static class LadderSteerPatch
	{
		/// <summary>
		/// Turns the move of a viking on a ladder's steps to along the ladder
		/// </summary>
		/// <param name="__instance">The AI moving</param>
		/// <param name="dir">The way it's moving, turned here</param>
		[HarmonyPriority(Priority.Last)]
		private static void Prefix(BaseAI __instance, ref Vector3 dir)
		{
			if (!VikingCore.IsLivingViking(__instance.m_character) || !LadderLinks.OnLadder(__instance.transform.position, out LadderRuns.Ladder link))
			{
				return;
			}
			dir = LadderRuns.SteerAlong(link, __instance.transform.position, dir);
		}
	}
}
