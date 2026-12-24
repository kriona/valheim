using HarmonyLib;
using Kriona.Shared;

namespace KrionaDevTools
{
	/// <summary>
	/// Adds the mod's commands when the console sets up its own - also while the mod is turned off, since the console
	/// sets them up only once, with the commands held back meanwhile (see DevCommands and HealCommand)
	/// </summary>
	[HarmonyPatch(typeof(Terminal), nameof(Terminal.InitTerminal))]
	[KeepPatched]
	public static class DevCommandsPatch
	{
		/// <summary>
		/// Registers the commands after the game's own
		/// </summary>
		private static void Postfix()
		{
			DevCommands.Register();
		}
	}
}
