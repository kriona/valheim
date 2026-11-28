using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Sends each emote the local player starts to the vikings that see it (see PlayerEmotes)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.StartEmote))]
	internal static class PlayerEmoteStartPatch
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
				PlayerEmotes.OnEmote(__instance, emote);
			}
		}
	}

	/// <summary>
	/// Notes the local player falling hard enough to be hurt, for a viking to laugh at them laughing it off (see
	/// PlayerEmotes.NoteFall)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.Damage))]
	internal static class PlayerEmoteFallPatch
	{
		/// <summary>
		/// Notes the fall as its damage is dealt
		/// </summary>
		/// <param name="__instance">The creature hurt</param>
		/// <param name="hit">The hit</param>
		private static void Prefix(Character __instance, HitData hit)
		{
			if (hit != null && hit.m_hitType == HitData.HitType.Fall && __instance == Player.m_localPlayer)
			{
				PlayerEmotes.NoteFall();
			}
		}
	}

	/// <summary>
	/// Notes the local player dying, for a viking to laugh at them laughing it off once they're back (see
	/// PlayerEmotes.NoteDeath)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.OnDeath))]
	internal static class PlayerEmoteDeathPatch
	{
		/// <summary>
		/// Notes the death
		/// </summary>
		/// <param name="__instance">The player</param>
		private static void Postfix(Player __instance)
		{
			if (__instance == Player.m_localPlayer)
			{
				PlayerEmotes.NoteDeath();
			}
		}
	}
}
