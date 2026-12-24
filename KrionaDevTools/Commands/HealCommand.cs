using System.Collections.Generic;
using Kriona.Shared;

namespace KrionaDevTools
{
	/// <summary>
	/// Adds words to the game's heal command - heal on its own still heals you to full health, stamina and eitr the
	/// way the game's does, and heal tame, heal friendly or heal all heals you and, to full health, every loaded
	/// creature that's tamed, that isn't your enemy (see BaseAI.IsEnemy) - tamed animals, Dvergr you haven't provoked
	/// and other players - or every one there is
	/// </summary>
	/// <remarks>
	/// The command takes the game's place under its name, running the game's own first, so plain heal does just what
	/// it always did. It's set up once, since the console sets up its commands each time it's opened
	/// </remarks>
	internal static class HealCommand
	{
		/// <summary>
		/// The command's name and its words
		/// </summary>
		private const string Command = "heal";
		private const string TameWord = "tame";
		private const string FriendlyWord = "friendly";
		private const string AllWord = "all";

		/// <summary>
		/// The game's own heal command, run first, or null until it's been taken over
		/// </summary>
		private static Terminal.ConsoleCommand game;

		/// <summary>
		/// Takes over the game's heal command, once
		/// </summary>
		public static void Register()
		{
			if (game != null || !Terminal.commands.TryGetValue(Command, out Terminal.ConsoleCommand found))
			{
				return;
			}
			game = found;
			new Terminal.ConsoleCommand(Command, "[" + TameWord + "|" + FriendlyWord + "|" + AllWord + "] - heals you to full health, stamina and eitr. " + TameWord + " also heals every tamed creature loaded to full health, " + FriendlyWord + " every creature that isn't your enemy, other players included, and " + AllWord + " every creature", Run, isCheat: true, allowInDevBuild: true, optionsFetcher: () => new List<string> { TameWord, FriendlyWord, AllWord }, onlyAdmin: true);
			ServerDevcommandsHints.UseWordsOf(Command);
		}

		/// <summary>
		/// Runs the command - the game's own heal, then the creatures its word asks for, which are left out while the mod
		/// is turned off or cheats aren't allowed
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			game?.action?.Invoke(args);
			if (!ModSwitch.IsOn)
			{
				return;
			}
			string word = ((args.Length > 1) ? args[1].ToLowerInvariant() : "");
			if (word.Length == 0)
			{
				return;
			}
			if (word != TameWord && word != FriendlyWord && word != AllWord)
			{
				args.Context.AddString("Give " + TameWord + ", " + FriendlyWord + ", " + AllWord + " or nothing");
				return;
			}
			if (!DevCommands.CheatsAllowed(args, Command + " " + word))
			{
				return;
			}
			Player player = Player.m_localPlayer;
			if (player == null)
			{
				return;
			}
			int healed = 0;
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character == player || character.IsDead() || !Picks(word, character, player))
				{
					continue;
				}
				float missing = character.GetMaxHealth() - character.GetHealth();
				if (missing > 0f)
				{
					character.Heal(missing, true);
					healed++;
				}
			}
			string kind = ((word == TameWord) ? "tamed " : ((word == FriendlyWord) ? "friendly " : ""));
			args.Context.AddString("Healed " + healed + " " + kind + ((healed == 1) ? "creature" : "creatures"));
		}

		/// <summary>
		/// Checks whether the command's word picks a creature to heal
		/// </summary>
		/// <param name="word">The word</param>
		/// <param name="character">The creature</param>
		/// <param name="player">The local player</param>
		/// <returns>True when it does</returns>
		private static bool Picks(string word, Character character, Player player)
		{
			if (word == TameWord)
			{
				return(character.IsTamed());
			}
			if (word == FriendlyWord)
			{
				return(!BaseAI.IsEnemy(player, character));
			}
			return(true);
		}
	}
}
