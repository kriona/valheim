using HarmonyLib;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// Has a viking's tombstone go when the items it holds would have gone from the ground (see VikingGraves.TimedOut),
	/// where a player's tombstone stays until it's emptied
	/// </summary>
	[HarmonyPatch(typeof(TombStone), nameof(TombStone.UpdateDespawn))]
	public static class VikingGraveDespawnPatch
	{
		/// <summary>
		/// Destroys a viking's tombstone this client owns once it times out, in place of the game's check
		/// </summary>
		/// <param name="__instance">The tombstone</param>
		/// <returns>False when it was destroyed</returns>
		private static bool Prefix(TombStone __instance)
		{
			ZNetView view = __instance.m_nview;
			if (view == null || !view.IsValid() || !view.IsOwner() || !view.GetZDO().GetBool(VikingCore.GraveKey) || !VikingGraves.TimedOut(view))
			{
				return(true);
			}
			view.Destroy();
			return(false);
		}
	}

	/// <summary>
	/// Has the game's removedrops command, which L runs in debug mode, remove vikings' tombstones along with the items on
	/// the ground (see VikingGraves.RemoveAll)
	/// </summary>
	[HarmonyPatch(typeof(Terminal.ConsoleCommand), nameof(Terminal.ConsoleCommand.RunAction))]
	public static class VikingGraveRemoveDropsPatch
	{
		/// <summary>
		/// The command's name
		/// </summary>
		private const string Command = "removedrops";

		/// <summary>
		/// Removes the tombstones once the command has run, and tells the player how many when there were any
		/// </summary>
		/// <param name="__instance">The command that ran</param>
		private static void Postfix(Terminal.ConsoleCommand __instance)
		{
			if (!string.Equals(__instance.Command, Command, System.StringComparison.OrdinalIgnoreCase))
			{
				return;
			}
			int removed = VikingGraves.RemoveAll();
			if (removed > 0 && Player.m_localPlayer != null)
			{
				Player.m_localPlayer.Message(MessageHud.MessageType.TopLeft, "Removed Viking tombstones: " + removed);
			}
		}
	}
}
