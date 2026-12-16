namespace VikingVillages
{
	/// <summary>
	/// The vv_redo console command, which redoes the placement, hammer removal, leveling or PlanBuild blueprint rune
	/// action the local player last undid with vv_undo (see UndoHistory)
	/// </summary>
	internal static class RedoCommand
	{
		/// <summary>
		/// The command's name
		/// </summary>
		private const string Command = "vv_redo";

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "- redoes the last building piece, leveling or PlanBuild blueprint rune action you undid with vv_undo, and running it again goes on through what you undid, until you place or take down a piece, level ground or use the blueprint rune. A piece you placed is built back, taking back what it dropped from the ground or your inventory, and one you took down comes down again, dropping what it's built of. In debug mode with no build cost, nothing is dropped or taken back. A leveling levels the same square again. PlanBuild redoes its own actions, as its bp.redo does", Run, isCheat: true);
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
