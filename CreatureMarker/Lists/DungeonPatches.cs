using HarmonyLib;

namespace CreatureMarker
{
	/// <summary>
	/// Adds the doors of each dungeon to the dungeon list
	/// </summary>
	[HarmonyPatch(typeof(Location), nameof(Location.Awake))]
	public static class LocationAwakeDungeonPatch
	{
		/// <summary>
		/// Adds the location's entrance and exit to the dungeon list, which a location without an interior doesn't have
		/// </summary>
		/// <param name="__instance">The location that was just created</param>
		private static void Postfix(Location __instance)
		{
			DungeonList.Add(__instance);
		}
	}
}
