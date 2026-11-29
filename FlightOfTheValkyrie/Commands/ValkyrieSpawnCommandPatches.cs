using HarmonyLib;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// Adds the mod's console command (see ValkyrieSpawnCommand)
	/// </summary>
	[HarmonyPatch(typeof(Terminal), nameof(Terminal.InitTerminal))]
	internal static class ValkyrieSpawnCommandPatch
	{
		/// <summary>
		/// Registers the command after the game's own
		/// </summary>
		private static void Postfix()
		{
			ValkyrieSpawnCommand.Register();
		}
	}
}
