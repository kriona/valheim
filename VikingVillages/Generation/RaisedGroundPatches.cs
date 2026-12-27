using System.Collections.Generic;
using HarmonyLib;
using Kriona.Shared;

namespace VikingVillages
{
	/// <summary>
	/// Raises the ground kept raised in a zone (see RaisedGround) once the game has made its own changes to it - also
	/// while the mod is turned off, since what stands on the ground would lose its support and break
	/// </summary>
	[HarmonyPatch(typeof(TerrainComp), nameof(TerrainComp.ApplyToHeightmap))]
	[KeepPatched]
	public static class RaisedGroundApplyPatch
	{
		/// <summary>
		/// Raises the zone's heights after the game's changes
		/// </summary>
		/// <param name="__instance">The zone's terrain compiler</param>
		/// <param name="heights">The heights of the zone's ground points</param>
		/// <param name="hm">The zone's heightmap</param>
		private static void Postfix(TerrainComp __instance, List<float> heights, Heightmap hm)
		{
			RaisedGround.Apply(__instance, heights, hm.transform.position.y);
		}
	}
}
