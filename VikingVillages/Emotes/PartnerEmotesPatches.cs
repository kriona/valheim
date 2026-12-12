using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Agrees to the handshake or kiss another player asked for as the local player presses the use key looking at them
	/// (see PartnerEmotes.AgreeWith) - a player is nothing the game uses, so the key does nothing else there
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.Interact), new[] { typeof(GameObject), typeof(bool), typeof(bool) })]
	internal static class PartnerEmotesUsePatch
	{
		/// <summary>
		/// Agrees when the one looked at asked, in place of the game's use
		/// </summary>
		/// <param name="__instance">The player pressing the key</param>
		/// <param name="go">What they look at</param>
		/// <param name="hold">Whether the key is held rather than just pressed</param>
		/// <returns>False when they agreed, to skip the game's use</returns>
		private static bool Prefix(Player __instance, GameObject go, bool hold)
		{
			if (hold || __instance != Player.m_localPlayer)
			{
				return(true);
			}
			return(!PartnerEmotes.AgreeWith(__instance, go));
		}
	}

	/// <summary>
	/// Shows the use key on another player who asked the local player for a handshake or kiss (see
	/// PartnerEmotes.HoverLine) - the game shows nothing on a player
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.GetHoverText))]
	internal static class PartnerEmotesHoverPatch
	{
		/// <summary>
		/// Adds the line when they asked
		/// </summary>
		/// <param name="__instance">The player looked at</param>
		/// <param name="__result">What's shown on them</param>
		private static void Postfix(Player __instance, ref string __result)
		{
			string line = PartnerEmotes.HoverLine(__instance);
			if (line.Length > 0)
			{
				__result = ((__result.Length > 0) ? __result + "\n" + line : line);
			}
		}
	}

	/// <summary>
	/// Keeps one of the game's Dvergr holding still for a player's handshake facing them in place of its AI's update (see
	/// PartnerEmotes.Drive)
	/// </summary>
	[HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.UpdateAI))]
	internal static class PartnerEmotesMonsterHoldPatch
	{
		/// <summary>
		/// Holds it still when it's holding for a handshake
		/// </summary>
		/// <param name="__instance">Its AI</param>
		/// <param name="__result">Whether the update was handled, set to true</param>
		/// <returns>False when it holds still, to skip its update</returns>
		private static bool Prefix(MonsterAI __instance, ref bool __result)
		{
			if (!PartnerEmotes.Drive(__instance))
			{
				return(true);
			}
			__result = true;
			return(false);
		}
	}
}
