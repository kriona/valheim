using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Draws a beehive's cover rays when the local player interacts with it while the navmesh is shown (see HiveRays)
	/// </summary>
	[HarmonyPatch(typeof(Beehive), nameof(Beehive.Interact))]
	public static class HiveRaysInteractPatch
	{
		/// <summary>
		/// Draws the hive's rays after the game has answered the player, once a press
		/// </summary>
		/// <param name="__instance">The beehive</param>
		/// <param name="character">Who interacted with it</param>
		/// <param name="repeat">Whether the key is held</param>
		private static void Postfix(Beehive __instance, Humanoid character, bool repeat)
		{
			if (!repeat && character != null && character == Player.m_localPlayer)
			{
				HiveRays.Show(__instance);
			}
		}
	}
}
