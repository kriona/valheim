using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Lets a sapling planted for a city grow however close the city's pieces stand to it, since a design's trees grow
	/// among its benches and decking, nearer than the game lets a sapling grow
	/// </summary>
	[HarmonyPatch(typeof(Plant), nameof(Plant.HaveGrowSpace))]
	public static class CitySaplingRoomPatch
	{
		/// <summary>
		/// Gives a city's sapling the room it's short of
		/// </summary>
		/// <param name="__instance">The plant</param>
		/// <param name="__result">Whether it has room to grow</param>
		private static void Postfix(Plant __instance, ref bool __result)
		{
			if (!__result && CityRegrowth.KindOf(__instance) != null)
			{
				__result = true;
			}
		}
	}

	/// <summary>
	/// Grows a sapling planted for a city into a tree that suits the city (see CityRegrowth.GrowUp)
	/// </summary>
	[HarmonyPatch(typeof(Plant), nameof(Plant.Grow))]
	public static class CitySaplingGrowPatch
	{
		/// <summary>
		/// Grows a healthy sapling of a city's in place of the game
		/// </summary>
		/// <param name="__instance">The plant</param>
		/// <param name="__result">Set to the tree it grew into</param>
		/// <returns>False when it grew, so the game doesn't grow it too</returns>
		private static bool Prefix(Plant __instance, ref GameObject __result)
		{
			string kind = ((__instance.m_status == Plant.Status.Healthy) ? CityRegrowth.KindOf(__instance) : null);
			GameObject tree = ((kind != null) ? CityRegrowth.GrowUp(__instance, kind) : null);
			if (tree == null)
			{
				return(true);
			}
			__result = tree;
			return(false);
		}
	}
}
