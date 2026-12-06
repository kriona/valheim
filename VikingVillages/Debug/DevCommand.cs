namespace VikingVillages
{
	/// <summary>
	/// The kri_vv_dev console command, for setting up to test - turns on god mode, ghost mode, debug mode and no build
	/// cost, heals the player, repairs their equipment and holds the weather clear, through the game's own god, ghost,
	/// debugmode, nocost, heal, repairall and env commands, each saying what it did as it does when typed
	/// </summary>
	/// <remarks>
	/// God, ghost and nocost are given "on", so whatever's already on stays on. Debugmode has no "on" and only switches,
	/// so it's run only while debug mode is off. Repairall repairs every worn item in the player's inventory, equipped
	/// or not, and says nothing. Env takes the weather's name as the game spells it, "Clear", and holds it until the
	/// game's resetenv lets the weather change again
	/// </remarks>
	internal static class DevCommand
	{
		/// <summary>
		/// The command's name
		/// </summary>
		private const string Command = "kri_vv_dev";

		/// <summary>
		/// The game's commands it runs after debugmode, in order
		/// </summary>
		private static readonly string[] Commands = { "god on", "ghost on", "nocost on", "heal", "repairall", "env Clear" };

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "- turns on god mode, ghost mode, debug mode and no build cost, heals you, repairs your equipment and holds the weather clear", Run, isCheat: true);
		}

		/// <summary>
		/// Runs the command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			if (Player.m_localPlayer == null)
			{
				args.Context.AddString("Load into a world first");
				return;
			}
			if (!Player.m_debugMode)
			{
				args.Context.TryRunCommand("debugmode");
			}
			else
			{
				args.Context.AddString("Debugmode " + Player.m_debugMode);
			}
			foreach (string command in Commands)
			{
				args.Context.TryRunCommand(command);
			}
		}
	}
}
