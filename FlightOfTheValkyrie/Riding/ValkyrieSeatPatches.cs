using HarmonyLib;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// Lets a player get on a valkyrie only once she's befriended and while she's friendly with them - or in debug mode,
	/// any befriended valkyrie - and never take her seat off, since it's part of her (see ValkyrieSeat)
	/// </summary>
	[HarmonyPatch(typeof(Sadle), nameof(Sadle.Interact))]
	internal static class ValkyrieSeatInteractPatch
	{
		/// <summary>
		/// Skips getting on a valkyrie that isn't befriended or is angry with the player, and taking off her seat
		/// </summary>
		/// <param name="__instance">The saddle</param>
		/// <param name="character">The player</param>
		/// <param name="alt">Whether the alternate key is down</param>
		/// <param name="__result">Whether the interaction did anything</param>
		/// <returns>False to skip the game's interaction</returns>
		private static bool Prefix(Sadle __instance, Humanoid character, bool alt, ref bool __result)
		{
			if (__instance.m_character == null || __instance.m_character.GetComponent<ValkyrieFlight>() == null)
			{
				return(true);
			}
			if (alt || !ValkyrieSeat.MayMount(__instance.m_character, character as Player))
			{
				__result = false;
				return(false);
			}
			return(true);
		}
	}

	/// <summary>
	/// Tells other mods when the local player gets on a valkyrie (see ValkyrieApi.Mounted)
	/// </summary>
	[HarmonyPatch(typeof(Sadle), nameof(Sadle.RPC_RequestRespons))]
	internal static class ValkyrieMountedPatch
	{
		/// <summary>
		/// Raises the event once the player's on her
		/// </summary>
		/// <param name="__instance">The saddle</param>
		/// <param name="granted">Whether the player got on</param>
		private static void Postfix(Sadle __instance, bool granted)
		{
			Player player = Player.m_localPlayer;
			if (granted && player != null && __instance.m_character != null && __instance.m_character.GetComponent<ValkyrieFlight>() != null)
			{
				ValkyrieApi.OnMounted(__instance.m_character, player);
			}
		}
	}

	/// <summary>
	/// Shows a valkyrie's seat as the prompts to ride her, open her inventory and journey to Valhalla with the one from
	/// the end of the game, by her name as the local player knows her and whether she's hungry, and nothing while she
	/// can't be ridden by them - but in debug mode, the prompt to open her inventory, and the prompt to ride a befriended
	/// valkyrie angry with them, with "(Debug)" after it
	/// </summary>
	[HarmonyPatch(typeof(Sadle), nameof(Sadle.GetHoverText))]
	internal static class ValkyrieSeatHoverPatch
	{
		/// <summary>
		/// Replaces a valkyrie's saddle prompts with the prompts to ride her and open her inventory
		/// </summary>
		/// <param name="__instance">The saddle</param>
		/// <param name="__result">The hover text</param>
		private static void Postfix(Sadle __instance, ref string __result)
		{
			if (__instance.m_character == null || !__instance.m_character.TryGetComponent(out ValkyrieTalk talk))
			{
				return;
			}
			if (!__instance.InUseDistance(Player.m_localPlayer))
			{
				return;
			}
			string pack = ValkyriePackWindow.Prompt(__instance.m_character, Player.m_localPlayer);
			if (!ValkyrieSeat.MayMount(__instance.m_character, Player.m_localPlayer))
			{
				// In debug mode, her pack opens from behind her as well
				__result = ((pack.Length > 0) ? talk.NameWithHunger() + pack : "");
				return;
			}
			string debug = (ValkyrieSeat.CanMount(__instance.m_character, Player.m_localPlayer) ? "" : " (Debug)");
			__result = talk.NameWithHunger() + "\n" + Localization.instance.Localize("[<color=yellow><b>$KEY_Use</b></color>] Ride") + debug + pack + ValkyrieJourney.Prompt(__instance.m_character, Player.m_localPlayer);
		}
	}
}
