using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Has the vines of a city climb its walls of reinforced grausten (see CityVines.WallFor) when they have no building
	/// piece to climb
	/// </summary>
	[HarmonyPatch(typeof(Plant), nameof(Plant.GetClosestAttachObject), new[] { typeof(Vector3) })]
	public static class CityVinesWallPatch
	{
		/// <summary>
		/// Finds the wall when the game finds nothing
		/// </summary>
		/// <param name="__instance">The vine's sapling</param>
		/// <param name="from">Where it looks from</param>
		/// <param name="__result">What the game found to climb, or null, set to the wall</param>
		private static void Postfix(Plant __instance, Vector3 from, ref Collider __result)
		{
			if (__result == null)
			{
				__result = CityVines.WallFor(__instance, from);
			}
		}
	}
}
