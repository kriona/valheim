using HarmonyLib;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// Keeps track of the doors in the world, for PC vikings to walk through
	/// </summary>
	[HarmonyPatch(typeof(Door), nameof(Door.Awake))]
	public static class VikingDoorsPatch
	{
		/// <summary>
		/// Adds the door that woke, leaving out a door with no ZDO, such as the ghost of one being placed, which the game
		/// sets up nothing for either
		/// </summary>
		/// <param name="__instance">The door</param>
		private static void Postfix(Door __instance)
		{
			if (__instance.m_nview == null || __instance.m_nview.GetZDO() == null)
			{
				return;
			}
			VikingDoors.Register(__instance);
		}
	}

	/// <summary>
	/// Notes for the log who opens a door through the game's own use of it, or that it's shut - a player, on the door's
	/// owner, where the use lands (see VikingDoors.NoteOpener and VikingDoors.NoteShut)
	/// </summary>
	[HarmonyPatch(typeof(Door), nameof(Door.RPC_UseDoor))]
	public static class DoorOpenerPatch
	{
		/// <summary>
		/// Notes the player whose use opens a shut door, named by their player when it's this client's or by their peer, or
		/// that their use shuts an open one
		/// </summary>
		/// <param name="__instance">The door</param>
		/// <param name="uid">Whose use it is</param>
		private static void Prefix(Door __instance, long uid)
		{
			if ((!TestLog.On && !Player.m_debugMode) || __instance.m_nview == null || !__instance.m_nview.IsValid() || !__instance.CanInteract())
			{
				return;
			}
			if (__instance.m_nview.GetZDO().GetInt(ZDOVars.s_state) != 0)
			{
				VikingDoors.NoteShut(__instance);
				return;
			}
			string who;
			if (Player.m_localPlayer != null && uid == ZDOMan.GetSessionID())
			{
				who = TestLog.Name(Player.m_localPlayer, "F1");
			}
			else
			{
				ZNetPeer peer = ((ZNet.instance != null) ? ZNet.instance.GetPeer(uid) : null);
				who = ((peer != null) ? "the player " + peer.m_playerName : "a player");
			}
			VikingDoors.NoteOpener(__instance, who);
		}
	}

	/// <summary>
	/// Shows on a door a player can use how to close it to the vikings, or open it to them again (see
	/// VikingDoors.ToggleVikings)
	/// </summary>
	[HarmonyPatch(typeof(Door), nameof(Door.GetHoverText))]
	public static class DoorVikingsHoverPatch
	{
		/// <summary>
		/// Adds the line, when the game shows the door's use
		/// </summary>
		/// <param name="__instance">The door</param>
		/// <param name="__result">The door's hover text</param>
		private static void Postfix(Door __instance, ref string __result)
		{
			if (!ServerCheck.Active || string.IsNullOrEmpty(__result) || !VikingDoors.CanCloseToVikings(__instance) || !__instance.CanInteract() || (__instance.m_checkGuardStone && !PrivateArea.CheckAccess(__instance.transform.position, 0f, false)))
			{
				return;
			}
			__result += VikingDoors.VikingsHover(__instance);
		}
	}

	/// <summary>
	/// Closes a door to the vikings, or opens it to them again, when a player uses it with the alternate use key on a
	/// gamepad, or with the lock key set to None (see LockKey) - the game's door does the same with either key, so the
	/// alternate use is free
	/// </summary>
	[HarmonyPatch(typeof(Door), nameof(Door.Interact))]
	public static class DoorVikingsInteractPatch
	{
		/// <summary>
		/// Toggles the door for the vikings in place of opening or closing it
		/// </summary>
		/// <param name="__instance">The door</param>
		/// <param name="character">Who uses it</param>
		/// <param name="hold">Whether the key is held</param>
		/// <param name="alt">Whether it's the alternate use</param>
		/// <param name="__result">Whether the use was handled</param>
		/// <returns>False to skip the game's use</returns>
		private static bool Prefix(Door __instance, Humanoid character, bool hold, bool alt, ref bool __result)
		{
			if (!LockKey.Use(alt) || !ServerCheck.Active || !(character is Player) || !VikingDoors.CanCloseToVikings(__instance) || !__instance.CanInteract())
			{
				return(true);
			}
			__result = true;
			if (hold || (__instance.m_checkGuardStone && !PrivateArea.CheckAccess(__instance.transform.position)))
			{
				return(false);
			}
			VikingDoors.ToggleVikings(__instance, character);
			return(false);
		}
	}
}
