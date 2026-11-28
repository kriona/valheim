using HarmonyLib;

namespace CreatureMarker
{
	/// <summary>
	/// Adds each spawner to the spawner list
	/// </summary>
	[HarmonyPatch(typeof(SpawnArea), nameof(SpawnArea.Awake))]
	public static class SpawnAreaAwakePatch
	{
		/// <summary>
		/// Adds the spawner to the spawner list
		/// </summary>
		/// <param name="__instance">The spawner that was just created</param>
		private static void Postfix(SpawnArea __instance)
		{
			SpawnerList.Add(__instance);
		}
	}
}
