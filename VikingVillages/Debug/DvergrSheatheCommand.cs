using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The kri_vv_dvergrsheathe console command, for trying out the Dvergr's sheathing (see DvergrSheathe) - holding the
	/// weapon of the Dvergr nearest the player slung on its back or drawn, whatever the rules say, or handing it back to
	/// the rules
	/// </summary>
	internal static class DvergrSheatheCommand
	{
		/// <summary>
		/// The command's name and its word for going back to the rules
		/// </summary>
		private const string Command = "kri_vv_dvergrsheathe";
		private const string RulesWord = "rules";

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "[" + RulesWord + "] - slings the weapon of the Dvergr nearest you on its back, or draws it when it's slung, holding it that way - " + RulesWord + " has it go by the rules again, slung inside a village or city while it isn't fighting", Run, isCheat: true, optionsFetcher: () => new List<string> { RulesWord });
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
			Character dvergr = DvergrSitCommand.NearestDvergr(player.transform.position);
			if (dvergr == null)
			{
				args.Context.AddString("No Dvergr within " + DvergrSitCommand.Reach.ToString("F0") + " meters");
				return;
			}
			DvergrSheathe sheathe = DvergrSheathe.Of(dvergr);
			if (sheathe == null)
			{
				args.Context.AddString(dvergr.GetHoverName() + " doesn't have a Dvergr's skeleton");
				return;
			}
			string word = ((args.Length > 1) ? args[1].ToLowerInvariant() : "");
			if (word == RulesWord)
			{
				sheathe.Held = DvergrSheathe.Hold.Rules;
				args.Context.AddString(dvergr.GetHoverName() + " slings and draws their weapon by the rules again - slung inside a village or city, " + DvergrSheatheRules.SheatheDelay.ToString("F0") + " seconds after their last fight");
				return;
			}
			sheathe.Held = (sheathe.Slung ? DvergrSheathe.Hold.Drawn : DvergrSheathe.Hold.Slung);
			args.Context.AddString(dvergr.GetHoverName() + ((sheathe.Held == DvergrSheathe.Hold.Slung) ? " slung their weapon on their back" : " drew their weapon") + " - " + Command + " " + RulesWord + " has them go by the rules again");
		}
	}
}
