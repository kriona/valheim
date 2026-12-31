using HarmonyLib;

namespace KrionaDevTools
{
	/// <summary>
	/// Flies the main menu's camera in place of the game moving it between its own spots (see MenuFlight)
	/// </summary>
	[HarmonyPatch(typeof(FejdStartup), nameof(FejdStartup.UpdateCamera))]
	internal static class MenuFlightCameraPatch
	{
		/// <summary>
		/// Moves the camera while flying
		/// </summary>
		/// <param name="__instance">The menu</param>
		/// <param name="dt">The time since the last frame, in seconds</param>
		/// <returns>False when flying, to skip the game's own move</returns>
		private static bool Prefix(FejdStartup __instance, float dt)
		{
			return(!MenuFlight.Move(__instance, dt));
		}
	}
}
