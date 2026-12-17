using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Has the game find the floors it joins two navmesh tiles at from the top down, so a house's raised floor isn't
	/// left unjoined by the ground under it, and never under a wall (see NavmeshStitch)
	/// </summary>
	[HarmonyPatch(typeof(Pathfinding), nameof(Pathfinding.FindGround))]
	public static class NavmeshStitchPatch
	{
		/// <summary>
		/// Finds the floors in place of the game
		/// </summary>
		/// <param name="__instance">The game's pathfinding</param>
		/// <param name="p">The point on the edge between the tiles</param>
		/// <param name="testWater">Whether the water's surface counts</param>
		/// <param name="hits">The floors found, added to</param>
		/// <param name="settings">The kind of creature the navmesh is for</param>
		/// <returns>False, so the game's own doesn't run</returns>
		private static bool Prefix(Pathfinding __instance, Vector3 p, bool testWater, List<Vector3> hits, Pathfinding.AgentSettings settings)
		{
			NavmeshStitch.FindGround(__instance, p, testWater, hits, settings);
			return(false);
		}
	}

	/// <summary>
	/// Keeps the small patches of navmesh a viking can stand on, like the landing between two flights of ladders, as the
	/// game sets up its agents (see NavmeshStitch.LeastRegionArea)
	/// </summary>
	[HarmonyPatch(typeof(Pathfinding), nameof(Pathfinding.SetupAgents))]
	public static class NavmeshRegionPatch
	{
		/// <summary>
		/// Sets the least area a patch keeps for the agents the vikings walk as
		/// </summary>
		/// <param name="__instance">The game's pathfinding</param>
		private static void Postfix(Pathfinding __instance)
		{
			NavmeshStitch.SetRegionArea(__instance);
		}
	}
}
