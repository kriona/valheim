using HarmonyLib;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// Sends each emote the local player starts to the valkyries that see it (see ValkyrieEmoteSender)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.StartEmote))]
	internal static class ValkyrieEmoteStartPatch
	{
		/// <summary>
		/// Sends the emote once the game has started it
		/// </summary>
		/// <param name="__instance">The player</param>
		/// <param name="emote">The emote</param>
		/// <param name="__result">Whether it started</param>
		private static void Postfix(Player __instance, string emote, bool __result)
		{
			if (__result && __instance == Player.m_localPlayer)
			{
				ValkyrieEmoteSender.OnEmote(__instance, emote);
			}
		}
	}
}
