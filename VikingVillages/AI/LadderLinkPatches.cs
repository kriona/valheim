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
	/// Keeps a viking climbing a ladder on the path it's following until it's off the ladder, while the path leads to
	/// one of the ladder's ends, and otherwise finds it again from the end toward where it's going (see
	/// LadderLinks.PathFromRunEnd) - never from part way up, which the game starts from the nearest navmesh, often the
	/// floor at the ladder's foot, turning the viking back down, or a floor beside the ladder across a rail
	/// </summary>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.FindPath))]
	public static class LadderClimbPathPatch
	{
		/// <summary>
		/// How long a viking on a ladder that found no way waits before looking again, in seconds - as long as the game's
		/// own search waits
		/// </summary>
		private const float SearchWait = 1f;

		/// <summary>
		/// Keeps the path a viking on a ladder found last, when its next corner is one of the ladder's ends, or finds it
		/// again from the end toward the spot - at most every SearchWait seconds for the same spot while it finds none
		/// </summary>
		/// <param name="__instance">The AI finding a path</param>
		/// <param name="target">Where it's going</param>
		/// <param name="__result">Set to whether it has a path, when the game's search is skipped</param>
		/// <returns>False to skip the game's search</returns>
		private static bool Prefix(BaseAI __instance, Vector3 target, ref bool __result)
		{
			if (!VikingCore.IsLivingViking(__instance.m_character) || !LadderLinks.OnLadder(__instance.transform.position, out LadderRuns.Ladder link))
			{
				return(true);
			}
			List<Vector3> path = __instance.m_path;
			if (path.Count > 0 && __instance.m_lastFindPathResult && LadderRuns.HeadsForEnd(link, path[0]))
			{
				__result = true;
				return(false);
			}
			if (path.Count == 0 && Time.time - __instance.m_lastFindPathTime < SearchWait && Vector3.Distance(target, __instance.m_lastFindPathTarget) < 1f)
			{
				__result = __instance.m_lastFindPathResult;
				return(false);
			}
			__result = LadderLinks.PathFromRunEnd(__instance, link, target);
			return(false);
		}
	}

	/// <summary>
	/// Keeps a viking on a ladder's steps moving straight up or down it, never off a side (see LadderRuns.SteerAlong) -
	/// after the rest of the mod has bent its move around others and away from ledges, so nothing turns it off the
	/// ladder after. A move straight at its path's next corner is left alone when that corner isn't one of the ladder's
	/// ends, since a corner off to the side would turn it up and down by turns, as it passed the corner's height,
	/// without ever getting off
	/// </summary>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.MoveTowards))]
	public static class LadderSteerPatch
	{
		/// <summary>
		/// Turns the move of a viking on a ladder's steps to along the ladder, unless it moves straight at its path's next
		/// corner and that corner isn't one of the ladder's ends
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
			Vector3 position = __instance.transform.position;
			List<Vector3> path = __instance.m_path;
			if (path.Count > 0 && !LadderRuns.HeadsForEnd(link, path[0]) && LadderRuns.MovesAt(position, dir, path[0]))
			{
				return;
			}
			dir = LadderRuns.SteerAlong(link, position, dir);
		}
	}
}
