using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Notes whether the local player's death drains their skills - whether they weren't under the game's No Skill Drain
	/// - so a respawn in a city's Player House after it brings a Viking with food (see CityRespawnAid)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.OnDeath))]
	public static class CityRespawnAidDeathPatch
	{
		/// <summary>
		/// Notes it before the game resets the time since the last death
		/// </summary>
		/// <param name="__instance">The player who died</param>
		private static void Prefix(Player __instance)
		{
			if (__instance == Player.m_localPlayer && __instance.m_nview != null && __instance.m_nview.IsOwner())
			{
				CityRespawnAid.NoteDeath(__instance.HardDeath());
			}
		}
	}

	/// <summary>
	/// Notes that the local player respawned, so their client looks for the Player House they're in (see
	/// CityRespawnAid.NoteSpawned)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.OnSpawned))]
	public static class CityRespawnAidSpawnPatch
	{
		/// <summary>
		/// Notes it once the player is in the world
		/// </summary>
		/// <param name="__instance">The player who spawned</param>
		private static void Postfix(Player __instance)
		{
			if (__instance == Player.m_localPlayer)
			{
				CityRespawnAid.NoteSpawned();
			}
		}
	}
}
