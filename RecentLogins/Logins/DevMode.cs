namespace RecentLogins.Logins
{
	/// <summary>
	/// Viking Villages' dev mode - its vv_dev command, which turns on god mode, ghost mode, debug mode and no build cost
	/// for testing, and turns them off again when given with god mode on. A login played in it starts it again when the
	/// character first spawns
	/// </summary>
	/// <remarks>
	/// The command is found by its name in the game's console, so this needs nothing from Viking Villages and does
	/// nothing without it. Cheats only work in a world the player hosts, so dev mode is only started there
	/// </remarks>
	internal static class DevMode
	{
		/// <summary>
		/// Viking Villages' command, and the game's command that turns on the cheats it needs
		/// </summary>
		private const string Command = "vv_dev";
		private const string CheatsCommand = "devcommands";

		/// <summary>
		/// Whether vv_dev has been run in this game, and whether the character has spawned in it yet
		/// </summary>
		private static bool ran;
		private static bool spawned;

		/// <summary>
		/// Whether the character is in dev mode - vv_dev was run in this game and god mode is on
		/// </summary>
		public static bool On => (ran && Player.m_localPlayer != null && Player.m_localPlayer.InGodMode());

		/// <summary>
		/// Notes a command run in the console or chat, so a game where vv_dev was run is known
		/// </summary>
		/// <param name="text">The command line</param>
		public static void Noted(string text)
		{
			if (IsCommand(text))
			{
				ran = true;
			}
		}

		/// <summary>
		/// Checks whether a command line runs vv_dev
		/// </summary>
		/// <param name="text">The command line, or null</param>
		/// <returns>True when its first word is vv_dev, in any case</returns>
		internal static bool IsCommand(string text)
		{
			if (string.IsNullOrEmpty(text))
			{
				return(false);
			}
			string first = text.Trim().Split(' ')[0];
			return(string.Equals(first, Command, System.StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Starts dev mode again the first time the character spawns in a game, when their login was in it - turning on
		/// the game's cheats first when they're off, as the player did before running vv_dev. Respawning after dying
		/// leaves it as it is
		/// </summary>
		/// <param name="login">The login just recorded</param>
		public static void Spawned(Login login)
		{
			if (spawned)
			{
				return;
			}
			spawned = true;
			if (!login.DevMode || !login.IsLocal || Console.instance == null || ZNet.instance == null || !ZNet.instance.IsServer() || !Terminal.commands.ContainsKey(Command) || Player.m_localPlayer == null || Player.m_localPlayer.InGodMode())
			{
				return;
			}
			if (!Console.instance.IsCheatsEnabled())
			{
				Console.instance.TryRunCommand(CheatsCommand);
			}
			Console.instance.TryRunCommand(Command);
		}

		/// <summary>
		/// Forgets the game being left, so the next starts with vv_dev not run and the character not spawned
		/// </summary>
		public static void Ended()
		{
			ran = false;
			spawned = false;
		}
	}
}
