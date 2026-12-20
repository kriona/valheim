using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Keeps the ends of a jump link in a viking's path as the game cleans the path up (see JumpLinks.KeepLinks), since
	/// its look along the navmesh for corners to leave out can pass under the floor a jump lands on
	/// </summary>
	[HarmonyPatch(typeof(Pathfinding), nameof(Pathfinding.FindNextNode))]
	public static class JumpPathCleanPatch
	{
		/// <summary>
		/// Moves the next corner the game keeps back to a jump link's end, for a path found with the jump links' area
		/// in, as only a PC or NPC viking's are
		/// </summary>
		/// <param name="path">The path's corners</param>
		/// <param name="filter">What the path was found over</param>
		/// <param name="start">The corner it starts at</param>
		/// <param name="__result">The next corner to keep</param>
		private static void Postfix(List<Vector3> path, NavMeshQueryFilter filter, int start, ref int __result)
		{
			if ((filter.areaMask & JumpLinks.AreaMask) != 0)
			{
				__result = JumpLinks.KeepLinks(path, start, __result);
			}
		}
	}
}
