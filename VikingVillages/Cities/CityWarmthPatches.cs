using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Keeps the local player from getting cold or freezing inside a city's walls in weather that's only cold or
	/// freezing at night (see CityWarmth.KeepsOutCold and KeepsOutFreezing) - the game's cold and freezing weather are
	/// set aside while it works out the player's cold and freezing, so the player gets what they would in weather that's
	/// neither, and put back right after
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.UpdateEnvStatusEffects))]
	public static class CityWarmthPlayerPatch
	{
		/// <summary>
		/// What was set aside - the freezing weather and the cold
		/// </summary>
		public struct SetAside
		{
			public bool Freezing;
			public bool Cold;
		}

		/// <summary>
		/// Sets the freezing and cold weather aside while the walls keep them off the player
		/// </summary>
		/// <param name="__instance">The player</param>
		/// <param name="__state">Set to what was set aside</param>
		private static void Prefix(Player __instance, out SetAside __state)
		{
			__state = new SetAside();
			if (!EnvMan.s_isFreezing && !EnvMan.s_isCold)
			{
				return;
			}
			__state.Freezing = (EnvMan.s_isFreezing && CityWarmth.KeepsOutFreezing(__instance.transform.position));
			__state.Cold = (EnvMan.s_isCold && CityWarmth.KeepsOutCold(__instance.transform.position));
			if (__state.Freezing)
			{
				EnvMan.s_isFreezing = false;
			}
			if (__state.Cold)
			{
				EnvMan.s_isCold = false;
			}
		}

		/// <summary>
		/// Puts the freezing and cold weather back, for everything else that reads them
		/// </summary>
		/// <param name="__state">What was set aside</param>
		private static void Finalizer(SetAside __state)
		{
			if (__state.Freezing)
			{
				EnvMan.s_isFreezing = true;
			}
			if (__state.Cold)
			{
				EnvMan.s_isCold = true;
			}
		}
	}
}
