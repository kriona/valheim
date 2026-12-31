using HarmonyLib;

namespace CreatureMarker
{
	/// <summary>
	/// Hides the markers as the game starts logging out or quitting
	/// </summary>
	/// <remarks>
	/// Shutting down destroys the local player before the camera next moves, and with no player the markers aren't placed
	/// again (see Plugin.UpdateMarkers). The frame drawn then, black from the HUD's loading screen, stays on screen while
	/// the start scene loads, so any marker still showing would stay on it
	/// </remarks>
	[HarmonyPatch(typeof(Game), nameof(Game.Shutdown))]
	public static class GameShutdownPatch
	{
		/// <summary>
		/// Hides the markers
		/// </summary>
		private static void Prefix()
		{
			Plugin.HideMarkers();
		}
	}
}
