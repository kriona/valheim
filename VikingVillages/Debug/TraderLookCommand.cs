namespace VikingVillages
{
	/// <summary>
	/// The vv_traderlook console command, for seeing how a Dvergr trader's model follows the Dvergr under it (see
	/// DvergrTraderLook) - showing every trader's Dvergr beside its model on this game, or hiding them again, and
	/// listing what each trader within reach is doing and playing
	/// </summary>
	internal static class TraderLookCommand
	{
		/// <summary>
		/// The command's name
		/// </summary>
		private const string Command = "vv_traderlook";

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "- shows the Dvergr under every Dvergr trader's model beside it, " + DvergrTraderLook.RevealGap.ToString("F1") + " meters to its right, or hides them again, and lists what each trader within " + DvergrSitCommand.Reach.ToString("F0") + " meters is doing and playing", Run, isCheat: true);
		}

		/// <summary>
		/// Runs the command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			Player player = Player.m_localPlayer;
			if (player == null || ZNet.instance == null)
			{
				args.Context.AddString("Load a world first");
				return;
			}
			DvergrTraderLook.Reveal = !DvergrTraderLook.Reveal;
			if (DvergrTraderLook.Reveal)
			{
				DvergrTraderLook.TraceRound++;
			}
			args.Context.AddString((DvergrTraderLook.Reveal ? "Showing the Dvergr under every Dvergr trader's model, and logging each change in what poses them" : "Hiding the Dvergr under every Dvergr trader's model"));
			int found = 0;
			foreach (Character dvergr in DvergrSitCommand.DvergrNear(player.transform.position))
			{
				DvergrTraderLook look = dvergr.GetComponent<DvergrTraderLook>();
				if (look != null)
				{
					string line = dvergr.GetHoverName() + ": " + look.Describe();
					args.Context.AddString(line);
					Plugin.Log.LogInfo(Command + " - " + line);
					found++;
				}
			}
			if (found == 0)
			{
				args.Context.AddString("No Dvergr trader within " + DvergrSitCommand.Reach.ToString("F0") + " meters");
			}
		}
	}
}
