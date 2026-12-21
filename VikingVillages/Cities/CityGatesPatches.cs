using HarmonyLib;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// Keeps players from opening or closing a piece of a city's gates - only the gates' opening and closing moves them
	/// (see CityGates.IsGatePiece)
	/// </summary>
	[HarmonyPatch(typeof(Door), nameof(Door.Interact))]
	public static class CityGateUsePatch
	{
		/// <summary>
		/// Skips the game's use of a gate piece
		/// </summary>
		/// <param name="__instance">The door</param>
		/// <param name="__result">Whether the use was handled</param>
		/// <returns>False to skip the game's use</returns>
		private static bool Prefix(Door __instance, ref bool __result)
		{
			if (!ServerCheck.Active || !CityGates.IsGatePiece(__instance))
			{
				return(true);
			}
			__result = false;
			return(false);
		}
	}

	/// <summary>
	/// Shows only a gate piece's name when a player looks at it, without the key that would open or close it
	/// </summary>
	[HarmonyPatch(typeof(Door), nameof(Door.GetHoverText))]
	public static class CityGateHoverPatch
	{
		/// <summary>
		/// Replaces the hover text with the piece's name
		/// </summary>
		/// <param name="__instance">The door</param>
		/// <param name="__result">The door's hover text</param>
		private static void Postfix(Door __instance, ref string __result)
		{
			if (!ServerCheck.Active || !CityGates.IsGatePiece(__instance))
			{
				return;
			}
			__result = Localization.instance.Localize(__instance.m_name);
		}
	}

	/// <summary>
	/// Notes a piece of a city's gates starting to move on this client, as the game sets its animator to its new
	/// state, so the navmesh around it is built again once it settles (see CityGateNavmesh)
	/// </summary>
	[HarmonyPatch(typeof(Door), nameof(Door.SetState))]
	public static class CityGateNavmeshPatch
	{
		/// <summary>
		/// Notes whether the door's animator is about to change state, which the game only sets when it differs
		/// </summary>
		/// <param name="__instance">The door</param>
		/// <param name="state">The state it's set to</param>
		/// <param name="__state">Set to true when its animator is in another state</param>
		private static void Prefix(Door __instance, int state, out bool __state)
		{
			__state = (__instance.m_animator != null && __instance.m_animator.GetInteger("state") != state);
		}

		/// <summary>
		/// Notes the door as moved when its animator changed state and it's a piece of a city's gates
		/// </summary>
		/// <param name="__instance">The door</param>
		/// <param name="__state">Whether its animator changed state</param>
		private static void Postfix(Door __instance, bool __state)
		{
			if (!__state || !ServerCheck.Active || !CityGates.IsGatePiece(__instance))
			{
				return;
			}
			CityGateNavmesh.Moved(__instance);
		}
	}
}
