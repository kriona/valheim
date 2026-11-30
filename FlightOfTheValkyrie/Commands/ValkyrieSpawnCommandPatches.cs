using HarmonyLib;
using Kriona.Shared;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// Adds the mod's console command (see ValkyrieSpawnCommand) - while the mod is off too, since the console is only
	/// set up once, and CommandGuard holds the command back while it's off
	/// </summary>
	[HarmonyPatch(typeof(Terminal), nameof(Terminal.InitTerminal))]
	[KeepPatched]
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
