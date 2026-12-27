namespace KrionaDevTools
{
	/// <summary>
	/// The zz_dev console command, for setting up to test - turns on god mode, ghost mode, debug mode and no build
	/// cost, heals the player, repairs their equipment, holds the weather clear and hides the fog and mist, through the
	/// game's own god, ghost, debugmode, nocost, heal, repairall and env commands and zz_mist (see MistCommand), each
	/// saying what it did as it does when typed. Given while god mode is on, it turns them off again, lets the weather
	/// change and shows the fog and mist, through god, ghost, nocost, debugmode, resetenv and zz_mist
	/// </summary>
	/// <remarks>
	/// God, ghost, nocost and zz_mist are given "on" or "off", so whatever's already that way stays that way. Debugmode
	/// has no "on" or "off" and only switches, so it's run only when it would switch the right way. Repairall repairs
	/// every worn item in the player's inventory, equipped or not, and says nothing. Env takes the weather's name as the
	/// game spells it, "Clear", and holds it until resetenv lets the weather change again
	/// </remarks>
	internal static class DevCommand
	{
		/// <summary>
		/// The command's name
		/// </summary>
		private const string Command = "zz_dev";

		/// <summary>
		/// The commands it runs after debugmode, in order, setting up to test and undoing that
		/// </summary>
		private static readonly string[] OnCommands = { "god on", "ghost on", "nocost on", "heal", "repairall", "env Clear", "zz_mist off" };
		private static readonly string[] OffCommands = { "god off", "ghost off", "nocost off", "resetenv", "zz_mist on" };

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			DevCommands.Add(Command, "- turns on god mode, ghost mode, debug mode and no build cost, heals you, repairs your equipment, holds the weather clear and hides the fog and mist - or with god mode on, turns them off, lets the weather change and shows the fog and mist", Run);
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
			bool on = !Player.m_localPlayer.InGodMode();
			if (Player.m_debugMode != on)
			{
				args.Context.TryRunCommand("debugmode");
			}
			else
			{
				args.Context.AddString("Debugmode " + Player.m_debugMode);
			}
			foreach (string command in (on ? OnCommands : OffCommands))
			{
				args.Context.TryRunCommand(command);
			}
		}
	}
}
