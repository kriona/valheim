using BepInEx.Configuration;
using HarmonyLib;

namespace KrionaDevTools
{
	/// <summary>
	/// Closes the map or keeps it open, as the setting says, when Ctrl + middle-click on it teleports the player. The
	/// game's own teleport closes it and Server Devcommands', which takes its place, leaves it open
	/// </summary>
	/// <remarks>
	/// The prefix runs before every other mod's, since Server Devcommands' teleports the player in one
	/// </remarks>
	[HarmonyPatch(typeof(Minimap), nameof(Minimap.OnMapMiddleClick))]
	public static class MapTeleportPatch
	{
		/// <summary>
		/// Whether the map closes after the teleport
		/// </summary>
		internal static ConfigEntry<bool> CloseMap;

		/// <summary>
		/// Set while a middle-click on the map is handled with the map to be kept open
		/// </summary>
		internal static bool KeepsOpen;

		/// <summary>
		/// Notes whether the player was teleporting before the click
		/// </summary>
		/// <param name="__state">Set to whether they were</param>
		[HarmonyPriority(Priority.First)]
		private static void Prefix(out bool __state)
		{
			__state = IsTeleporting();
			KeepsOpen = !CloseMap.Value;
		}

		/// <summary>
		/// Closes the map when the click teleported the player and the setting says to, also when handling it failed
		/// </summary>
		/// <param name="__instance">The map</param>
		/// <param name="__state">Whether the player was teleporting before the click</param>
		private static void Finalizer(Minimap __instance, bool __state)
		{
			KeepsOpen = false;
			if (CloseMap.Value && !__state && IsTeleporting())
			{
				__instance.SetMapMode(Minimap.MapMode.Small);
			}
		}

		/// <summary>
		/// Checks whether the local player is teleporting
		/// </summary>
		/// <returns>True when they are</returns>
		private static bool IsTeleporting()
		{
			return(Player.m_localPlayer != null && Player.m_localPlayer.IsTeleporting());
		}
	}

	/// <summary>
	/// Keeps the game from closing the map as a middle-click on it teleports the player, when the setting says to keep it
	/// open (see MapTeleportPatch)
	/// </summary>
	[HarmonyPatch(typeof(Minimap), nameof(Minimap.SetMapMode))]
	public static class MapStaysOpenPatch
	{
		/// <summary>
		/// Leaves the map as it is during the click
		/// </summary>
		/// <returns>False to leave it</returns>
		private static bool Prefix()
		{
			return(!MapTeleportPatch.KeepsOpen);
		}
	}
}
