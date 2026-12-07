using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The kri_vv_dvergrsheathe console command, for trying out the Dvergr's sheathing (see DvergrSheathe) - holding the
	/// weapons of every Dvergr near the player slung on their backs or drawn, whatever the rules say, or handing them
	/// back to the rules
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
			new Terminal.ConsoleCommand(Command, "[" + RulesWord + "] - slings the weapons of every Dvergr within " + DvergrSitCommand.Reach.ToString("F0") + " meters on their backs, or draws them when they're all slung, holding them that way - " + RulesWord + " has them go by the rules again, slung inside a village or city while they aren't fighting", Run, isCheat: true, optionsFetcher: () => new List<string> { RulesWord });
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
			List<DvergrSheathe> sheathes = new List<DvergrSheathe>();
			foreach (Character dvergr in DvergrSitCommand.DvergrNear(player.transform.position))
			{
				DvergrSheathe sheathe = DvergrSheathe.Of(dvergr);
				if (sheathe != null)
				{
					sheathes.Add(sheathe);
				}
			}
			if (sheathes.Count == 0)
			{
				args.Context.AddString("No Dvergr within " + DvergrSitCommand.Reach.ToString("F0") + " meters");
				return;
			}
			string word = ((args.Length > 1) ? args[1].ToLowerInvariant() : "");
			string count = sheathes.Count + " Dvergr";
			if (word == RulesWord)
			{
				sheathes.ForEach((DvergrSheathe sheathe) => sheathe.Held = DvergrSheathe.Hold.Rules);
				args.Context.AddString(count + " sling and draw their weapons by the rules again - slung inside a village or city, " + DvergrSheatheRules.SheatheDelay.ToString("F0") + " seconds after their last fight");
				return;
			}
			// Any of them still holding their weapon has them all sling it, so a mix ends up alike
			DvergrSheathe.Hold held = (sheathes.TrueForAll((DvergrSheathe sheathe) => sheathe.Slung) ? DvergrSheathe.Hold.Drawn : DvergrSheathe.Hold.Slung);
			sheathes.ForEach((DvergrSheathe sheathe) => sheathe.Held = held);
			args.Context.AddString(count + ((held == DvergrSheathe.Hold.Slung) ? " slung their weapons on their backs" : " drew their weapons") + " - " + Command + " " + RulesWord + " has them go by the rules again");
		}
	}
}
