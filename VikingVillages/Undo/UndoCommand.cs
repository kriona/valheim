namespace VikingVillages
{
	/// <summary>
	/// The kri_vv_undo console command, which undoes the local player's last placement, hammer removal or
	/// kri_vv_levelground run (see UndoHistory)
	/// </summary>
	internal static class UndoCommand
	{
		/// <summary>
		/// The command's name
		/// </summary>
		private const string Command = "kri_vv_undo";

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "- undoes the last building piece you placed or took down with the hammer, or ground you leveled with kri_vv_levelground, up to " + UndoRules.MostSteps + " back, while you're in this world. A piece you placed comes down, dropping what it's built of, and one you took down is built back as it was, taking back what it dropped from the ground or your inventory. In debug mode with no build cost, nothing is dropped or taken back. Leveled ground is put back as it was, with what it took away, for free", Run, isCheat: true);
		}

		/// <summary>
		/// Runs the command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			Player player = Player.m_localPlayer;
			if (player == null || ZNet.instance == null || ZDOMan.instance == null || ZNetScene.instance == null)
			{
				args.Context.AddString("Load a world first");
				return;
			}
			args.Context.AddString(UndoHistory.Undo(player));
		}
	}
}
