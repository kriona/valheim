using HarmonyLib;
using Kriona.Teleport;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// Carries a fast trip on in place of the game's teleport, which would move the player off the valkyrie (see
	/// FastTravel)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.UpdateTeleport))]
	internal static class FastTravelStepPatch
	{
		/// <summary>
		/// Steps the local player's trip
		/// </summary>
		/// <param name="__instance">The player</param>
		/// <param name="dt">The time since the last update, in seconds</param>
		/// <returns>False during a trip, to skip the game's teleport</returns>
		private static bool Prefix(Player __instance, float dt)
		{
			if (!FastTravel.Active(__instance))
			{
				return(true);
			}
			FastTravel.Step(dt);
			return(false);
		}
	}

	/// <summary>
	/// Has the valkyrie count as teleporting on a fast trip, as her rider does, so the game keeps her from harm too - on
	/// the rider's client, which owns her and so takes the damage done to her
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.IsTeleporting))]
	internal static class FastTravelImmunePatch
	{
		/// <summary>
		/// Finds her teleporting
		/// </summary>
		/// <param name="__instance">The creature</param>
		/// <param name="__result">Whether it's teleporting</param>
		private static void Postfix(Character __instance, ref bool __result)
		{
			if (!__result && FastTravel.Carries(__instance))
			{
				__result = true;
			}
		}
	}

	/// <summary>
	/// Shows the valkyrie flying off and in during a fast trip, rather than the game's black screen
	/// </summary>
	[HarmonyPatch(typeof(Hud), nameof(Hud.UpdateBlackScreen))]
	internal static class FastTravelScreenPatch
	{
		/// <summary>
		/// Fades the loading screen for the trip (see FastTravel.ShowScreen)
		/// </summary>
		/// <param name="__instance">The HUD</param>
		/// <param name="player">The local player, or null</param>
		/// <returns>False during a trip, to skip the game's loading screen</returns>
		private static bool Prefix(Hud __instance, Player player)
		{
			if (!FastTravel.Active(player) || player.IsDead() || Game.instance.IsShuttingDown())
			{
				return(true);
			}
			FastTravel.ShowScreen(__instance);
			return(false);
		}
	}

	/// <summary>
	/// Has Ctrl + middle-click on the map fast travel there while the player flies on a valkyrie, before the debug mode
	/// teleports of the game and other mods, which wait while the player is on their way somewhere
	/// </summary>
	[HarmonyPatch(typeof(Minimap), nameof(Minimap.OnMapMiddleClick))]
	internal static class FastTravelMapPatch
	{
		/// <summary>
		/// Sets off for the spot clicked
		/// </summary>
		/// <param name="__instance">The map</param>
		/// <returns>False when it's fast travel, to skip the game's ping and debug mode teleport</returns>
		[HarmonyPriority(Priority.First)]
		private static bool Prefix(Minimap __instance)
		{
			if (!ZInput.GetKey(TeleportClick.Modifier, false) || !FastTravel.CanTravel())
			{
				return(true);
			}
			__instance.HidePinTextInput();
			FastTravel.Begin(__instance.ScreenToWorldPoint(ZInput.pointerPosition));
			return(false);
		}
	}
}
