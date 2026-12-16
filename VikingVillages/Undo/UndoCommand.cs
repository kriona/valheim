namespace VikingVillages
{
	/// <summary>
	/// The vv_undo console command, which undoes the local player's last placement, hammer removal,
	/// vv_levelground run or PlanBuild blueprint rune action (see UndoHistory)
	/// </summary>
	internal static class UndoCommand
	{
		/// <summary>
		/// The command's name
		/// </summary>
		private const string Command = "vv_undo";

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "- undoes the last building piece you placed or took down with the hammer, ground you leveled with vv_levelground, or PlanBuild blueprint rune action, up to " + UndoRules.MostSteps + " back, while you're in this world. A piece you placed comes down, dropping what it's built of, and one you took down is built back as it was, taking back what it dropped from the ground or your inventory. In debug mode with no build cost, nothing is dropped or taken back. Leveled ground is put back as it was, with what it took away, for free. PlanBuild undoes its own actions, as its bp.undo does", Run, isCheat: true);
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
