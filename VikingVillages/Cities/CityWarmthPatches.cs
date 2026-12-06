using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Keeps the local player from freezing inside a city's walls on a night that only freezes at night (see
	/// CityWarmth.WarmAt) - the game's freezing weather is set aside while it works out the player's cold and freezing,
	/// so the player gets what they would on a night that doesn't freeze, and put back right after
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.UpdateEnvStatusEffects))]
	public static class CityWarmthPlayerPatch
	{
		/// <summary>
		/// Sets the freezing weather aside while the player is kept warm
		/// </summary>
		/// <param name="__instance">The player</param>
		/// <param name="__state">Set to whether it was set aside</param>
		private static void Prefix(Player __instance, out bool __state)
		{
			__state = (EnvMan.s_isFreezing && CityWarmth.WarmAt(__instance.transform.position));
			if (__state)
			{
				EnvMan.s_isFreezing = false;
			}
		}

		/// <summary>
		/// Puts the freezing weather back, for everything else that reads it
		/// </summary>
		/// <param name="__state">Whether it was set aside</param>
		private static void Finalizer(bool __state)
		{
			if (__state)
			{
				EnvMan.s_isFreezing = true;
			}
		}
	}
}
