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
}
