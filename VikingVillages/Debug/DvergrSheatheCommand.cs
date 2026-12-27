using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The vv_dvergrsheathe console command, for trying out the Dvergr's sheathing (see DvergrSheathe) - holding the
	/// weapons of every Dvergr near the player slung on their backs or drawn, whatever the rules say, or handing them
	/// back to the rules
	/// </summary>
	internal static class DvergrSheatheCommand
	{
		/// <summary>
		/// The command's name and its word for going back to the rules
		/// </summary>
		private const string Command = "vv_dvergrsheathe";
		private const string RulesWord = "rules";

		/// <summary>
		/// How far from the player the Dvergr are looked for, in meters
		/// </summary>
		private const float Reach = 30f;

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "[" + RulesWord + "] - slings the weapons of every Dvergr within " + Reach.ToString("F0") + " meters on their backs, or draws them when they're all slung, holding them that way - " + RulesWord + " has them go by the rules again, slung inside a village or city while they aren't fighting", Run, isCheat: true, optionsFetcher: () => new List<string> { RulesWord });
		}

		/// <summary>
		/// Finds every living Dvergr within Reach of a point - Dvergr of the game's, rather than Dvergr Vikings
		/// </summary>
		/// <param name="at">The point</param>
		/// <returns>The Dvergr</returns>
		private static List<Character> DvergrNear(Vector3 at)
		{
			return(Character.GetAllCharacters().FindAll((Character character) => character != null && !character.IsDead() && DvergrSheathe.IsFor(character) && Vector3.Distance(character.transform.position, at) < Reach));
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
			foreach (Character dvergr in DvergrNear(player.transform.position))
			{
				DvergrSheathe sheathe = DvergrSheathe.Of(dvergr);
				if (sheathe != null)
				{
					sheathes.Add(sheathe);
				}
			}
			if (sheathes.Count == 0)
			{
				args.Context.AddString("No Dvergr within " + Reach.ToString("F0") + " meters");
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
