using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a raid that doesn't suit a village's biome from coming for a player in it (see VillageRaidList)
	/// </summary>
	[HarmonyPatch(typeof(RandEventSystem), nameof(RandEventSystem.GetValidEventPoints))]
	public static class VillageRaidBiomePatch
	{
		/// <summary>
		/// Drops the players in villages whose biome the raid doesn't suit
		/// </summary>
		/// <param name="ev">The raid</param>
		/// <param name="__result">Where the players it can come for are</param>
		private static void Postfix(RandomEvent ev, List<Vector3> __result)
		{
			if (ev == null || __result == null || __result.Count == 0)
			{
				return;
			}
			VillageRaidList.DropUnsuited(ev, __result);
		}
	}

	/// <summary>
	/// Lets the raids of a village's biome come for a player in it, whatever their own progress allows (see
	/// VillageRaidList)
	/// </summary>
	[HarmonyPatch(typeof(RandEventSystem), nameof(RandEventSystem.GetPossibleRandomEvents))]
	public static class VillageRaidListPatch
	{
		/// <summary>
		/// Adds the raids of the villages players are in
		/// </summary>
		/// <param name="__instance">The world's event system</param>
		/// <param name="__result">The raids that can come, each with the player's spot picked for it</param>
		private static void Postfix(RandEventSystem __instance, List<KeyValuePair<RandomEvent, Vector3>> __result)
		{
			if (__result == null || WorldGenerator.instance == null)
			{
				return;
			}
			VillageRaidList.AddListed(__instance, __result);
		}
	}
}
