namespace VikingVillages
{
	/// <summary>
	/// The kri_vv_redo console command, which redoes the placement, hammer removal or leveling the local player last
	/// undid with kri_vv_undo (see UndoHistory)
	/// </summary>
	internal static class RedoCommand
	{
		/// <summary>
		/// The command's name
		/// </summary>
		private const string Command = "kri_vv_redo";

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "- redoes the last building piece or leveling you undid with kri_vv_undo, and running it again goes on through what you undid, until you place or take down a piece or level ground. A piece you placed is built back, taking back what it dropped from the ground or your inventory, and one you took down comes down again, dropping what it's built of. In debug mode with no build cost, nothing is dropped or taken back. A leveling levels the same square again", Run, isCheat: true);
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
			args.Context.AddString(UndoHistory.Redo(player));
		}
	}
}
