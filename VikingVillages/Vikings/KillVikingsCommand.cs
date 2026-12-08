using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// The kri_vv_killvikings console command, which kills every living viking loaded in this game of a city
	/// profession, or going by a name - taking them out of the world at once, with no death animation, body, drops or
	/// zombie, while their deaths count the way any other is (see VikingDeaths)
	/// </summary>
	/// <remarks>
	/// Only vikings loaded in this game can be found, since a death is noted from the viking itself - so a city's
	/// vikings are only all there while the player is in it. Each is taken over by this client first, since a death is
	/// noted and a viking taken out of the world by the client that owns it
	/// </remarks>
	internal static class KillVikingsCommand
	{
		/// <summary>
		/// The command's name, and the word that kills vikings by name rather than profession
		/// </summary>
		private const string Command = "kri_vv_killvikings";
		private const string NameWord = "name";

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "<profession|" + NameWord + " <name>> - kills every Viking loaded around you of a city profession, or going by a name, at once and without a body, their deaths counting as any other does", Run, isCheat: true, optionsFetcher: Options);
		}

		/// <summary>
		/// Lists what the command takes - the city professions and the word for a name
		/// </summary>
		/// <returns>The options</returns>
		private static List<string> Options()
		{
			List<string> options = ProfessionWords();
			options.Add(NameWord);
			return(options);
		}

		/// <summary>
		/// Lists the city professions as the command takes them, in lowercase
		/// </summary>
		/// <returns>The professions</returns>
		internal static List<string> ProfessionWords()
		{
			List<string> words = new List<string>();
			foreach (CityProfessions.Profession profession in System.Enum.GetValues(typeof(CityProfessions.Profession)))
			{
				if (profession != CityProfessions.Profession.None)
				{
					words.Add(profession.ToString().ToLowerInvariant());
				}
			}
			return(words);
		}

		/// <summary>
		/// Reads a city profession from what was typed, whatever its case and with or without spaces - so "farm guard"
		/// and "FarmGuard" both read as the Farm Guard
		/// </summary>
		/// <param name="text">What was typed</param>
		/// <param name="profession">Set to the profession, or None</param>
		/// <returns>True when it names one</returns>
		internal static bool TryProfession(string text, out CityProfessions.Profession profession)
		{
			string joined = text.Replace(" ", "");
			foreach (CityProfessions.Profession each in System.Enum.GetValues(typeof(CityProfessions.Profession)))
			{
				if (each != CityProfessions.Profession.None && string.Equals(each.ToString(), joined, System.StringComparison.OrdinalIgnoreCase))
				{
					profession = each;
					return(true);
				}
			}
			profession = CityProfessions.Profession.None;
			return(false);
		}

		/// <summary>
		/// Checks whether a viking's name is the one typed - the whole name, or the name before its byname, whatever its
		/// case
		/// </summary>
		/// <param name="name">The viking's name as it's shown</param>
		/// <param name="wanted">The name typed</param>
		/// <returns>True when it is</returns>
		internal static bool NameMatches(string name, string wanted)
		{
			name = name.Trim();
			wanted = wanted.Trim();
			if (name.Length == 0 || wanted.Length == 0)
			{
				return(false);
			}
			if (string.Equals(name, wanted, System.StringComparison.OrdinalIgnoreCase))
			{
				return(true);
			}
			int space = name.IndexOf(' ');
			return(space > 0 && string.Equals(name.Substring(0, space), wanted, System.StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Runs the command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			if (Player.m_localPlayer == null || ZNet.instance == null || ZNetScene.instance == null)
			{
				args.Context.AddString("Load a world first");
				return;
			}
			string usage = "Usage: " + Command + " <profession|" + NameWord + " <name>> - professions: " + string.Join(", ", ProfessionWords());
			if (args.Length < 2)
			{
				args.Context.AddString(usage);
				return;
			}
			bool byName = string.Equals(args.Args[1], NameWord, System.StringComparison.OrdinalIgnoreCase);
			string wanted = string.Join(" ", args.Args, (byName ? 2 : 1), args.Length - (byName ? 2 : 1)).Trim();
			CityProfessions.Profession profession = CityProfessions.Profession.None;
			if (wanted.Length == 0 || (!byName && !TryProfession(wanted, out profession)))
			{
				args.Context.AddString(((wanted.Length > 0) ? "There's no profession called " + wanted + ". " : "") + usage);
				return;
			}
			List<Character> doomed = Find(byName, wanted, profession);
			string which = (byName ? "called " + wanted : "with the profession " + CityProfessions.Name(profession));
			if (doomed.Count == 0)
			{
				args.Context.AddString("Found no living Viking " + which + " loaded around you");
				return;
			}
			List<string> names = new List<string>();
			foreach (Character viking in doomed)
			{
				string name = VikingNames.Get(viking);
				names.Add((name.Length > 0) ? name : Utils.GetPrefabName(viking.gameObject));
				Kill(viking);
			}
			string message = "Killed " + doomed.Count + " Viking" + ((doomed.Count == 1) ? "" : "s") + " " + which + ": " + string.Join(", ", names);
			Plugin.Log.LogInfo(Command + ": " + message);
			args.Context.AddString(message);
		}

		/// <summary>
		/// Finds the living vikings loaded in this game of a profession, or going by a name
		/// </summary>
		/// <param name="byName">Whether they're found by name rather than profession</param>
		/// <param name="wanted">The name typed</param>
		/// <param name="profession">The profession</param>
		/// <returns>The vikings</returns>
		private static List<Character> Find(bool byName, string wanted, CityProfessions.Profession profession)
		{
			List<Character> found = new List<Character>();
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character.IsDead() || !VikingCore.IsLivingViking(character) || character.m_nview == null || !character.m_nview.IsValid())
				{
					continue;
				}
				bool matches = (byName ? NameMatches(VikingNames.Get(character), wanted) : CityProfessions.Of(character.m_nview.GetZDO()) == profession);
				if (matches)
				{
					found.Add(character);
				}
			}
			return(found);
		}

		/// <summary>
		/// Kills a viking without a body - taking it over, noting its death as no player's doing and taking it out of the
		/// world, without the game's death, so there's no ragdoll, nothing dropped and no zombie rising
		/// </summary>
		/// <param name="viking">The viking</param>
		private static void Kill(Character viking)
		{
			viking.m_nview.ClaimOwnership();
			viking.m_lastHit = null;
			VikingDeaths.Note(viking);
			ZNetScene.instance.Destroy(viking.gameObject);
		}
	}
}
