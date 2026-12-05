using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps monsters from spawning inside a city's walls - the world's own spawns and a raid's alike, since both pick
	/// their spots through the spawn system
	/// </summary>
	[HarmonyPatch(typeof(SpawnSystem), nameof(SpawnSystem.IsSpawnPointGood))]
	public static class CityNoSpawnPatch
	{
		/// <summary>
		/// Turns down a spot inside a city's walls
		/// </summary>
		/// <param name="spawnPoint">The spot</param>
		/// <param name="__result">Whether the spot will do</param>
		private static void Postfix(ref Vector3 spawnPoint, ref bool __result)
		{
			if (__result && CityBounds.CityAround(spawnPoint) != null)
			{
				__result = false;
			}
		}
	}
}
