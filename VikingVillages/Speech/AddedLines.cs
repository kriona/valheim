using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// The lines and talks other mods and content packs add (see VikingApi.AddLine and VikingApi.AddTalk), which join the
	/// mod's own wherever those are picked, and the moments whose own lines they take out (see VikingApi.RemoveLines)
	/// </summary>
	internal class AddedLines
	{
		/// <summary>
		/// Every line and talk added
		/// </summary>
		public static readonly AddedLines All = new AddedLines();

		/// <summary>
		/// The most characters a line can have, so it fits over a viking's head
		/// </summary>
		internal const int MaxLength = 200;

		/// <summary>
		/// The most lines a talk can have, which is as many as there's time for before the vikings move on
		/// </summary>
		internal const int MaxTurns = 4;

		/// <summary>
		/// The placeholders a line or talk can use
		/// </summary>
		private const string PlayerToken = "{player}";
		private const string NameToken = "{name}";
		private const string EnemyToken = "{enemy}";
		internal const string FallenToken = "{fallen}";

		/// <summary>
		/// What can be said at a moment - who has it, the placeholders its lines can use, and which of those is filled in
		/// by string.Format as "{0}" where the mod's own lines for it are picked, or null for none
		/// </summary>
		private class Rule
		{
			public VikingSpeakers Who;
			public string[] Tokens;
			public string Formatted;
		}

		/// <summary>
		/// The rules of each moment
		/// </summary>
		private static readonly Dictionary<VikingMoment, Rule> Rules = new Dictionary<VikingMoment, Rule>
		{
			{ VikingMoment.FirstMeeting, new Rule { Who = VikingSpeakers.Everyone, Tokens = new[] { VikingSpeech.VillageToken } } },
			{ VikingMoment.GreetDay, new Rule { Who = VikingSpeakers.Everyone, Tokens = new[] { PlayerToken, VikingSpeech.VillageToken }, Formatted = PlayerToken } },
			{ VikingMoment.GreetNight, new Rule { Who = VikingSpeakers.Everyone, Tokens = new[] { PlayerToken, VikingSpeech.VillageToken }, Formatted = PlayerToken } },
			{ VikingMoment.ChatDay, new Rule { Who = VikingSpeakers.Everyone, Tokens = new[] { PlayerToken, VikingSpeech.VillageToken }, Formatted = PlayerToken } },
			{ VikingMoment.ChatNight, new Rule { Who = VikingSpeakers.Everyone, Tokens = new[] { PlayerToken, VikingSpeech.VillageToken }, Formatted = PlayerToken } },
			{ VikingMoment.Busy, new Rule { Who = VikingSpeakers.Everyone, Tokens = new string[0] } },
			{ VikingMoment.Swimming, new Rule { Who = VikingSpeakers.Everyone, Tokens = new string[0] } },
			{ VikingMoment.Sleepy, new Rule { Who = VikingSpeakers.Everyone, Tokens = new string[0] } },
			{ VikingMoment.Named, new Rule { Who = VikingSpeakers.Everyone, Tokens = new[] { NameToken }, Formatted = NameToken } },
			{ VikingMoment.Goodnight, new Rule { Who = VikingSpeakers.Everyone, Tokens = new[] { VikingSpeech.VillageToken } } },
			{ VikingMoment.Mourn, new Rule { Who = VikingSpeakers.Vikings, Tokens = new[] { FallenToken } } },
			{ VikingMoment.Spotted, new Rule { Who = VikingSpeakers.Everyone, Tokens = new[] { EnemyToken }, Formatted = EnemyToken } },
			{ VikingMoment.Help, new Rule { Who = VikingSpeakers.Everyone, Tokens = new string[0] } },
			{ VikingMoment.Alarm, new Rule { Who = VikingSpeakers.PC | VikingSpeakers.Dvergr, Tokens = new[] { EnemyToken, VikingSpeech.VillageToken }, Formatted = EnemyToken } },
			{ VikingMoment.Raid, new Rule { Who = VikingSpeakers.PC | VikingSpeakers.Dvergr, Tokens = new[] { VikingSpeech.VillageToken } } },
			{ VikingMoment.Flee, new Rule { Who = VikingSpeakers.NPC | VikingSpeakers.Dvergr, Tokens = new string[0] } },
			{ VikingMoment.Cornered, new Rule { Who = VikingSpeakers.NPC | VikingSpeakers.Dvergr, Tokens = new string[0] } }
		};

		/// <summary>
		/// The placeholders a talk's lines can use
		/// </summary>
		private static readonly string[] TalkTokens = { NameToken, VikingSpeech.VillageToken };

		/// <summary>
		/// A line or talk that was added, and who says it
		/// </summary>
		private class Added
		{
			public VikingSpeakers Who;
			public string[] Lines;
		}

		private readonly Dictionary<VikingMoment, List<Added>> lines = new Dictionary<VikingMoment, List<Added>>();
		private readonly List<Added> talks = new List<Added>();

		/// <summary>
		/// Who doesn't say the mod's own lines for a moment, by moment
		/// </summary>
		private readonly Dictionary<VikingMoment, VikingSpeakers> cleared = new Dictionary<VikingMoment, VikingSpeakers>();

		/// <summary>
		/// Adds a line
		/// </summary>
		/// <param name="when">When it's said</param>
		/// <param name="who">Who says it</param>
		/// <param name="line">The line</param>
		/// <returns>Why it can't be added, or null once it's added</returns>
		public string Add(VikingMoment when, VikingSpeakers who, string line)
		{
			if (!Rules.TryGetValue(when, out Rule rule))
			{
				return("there's no such moment");
			}
			string problem = WhoProblem(who);
			if (problem != null)
			{
				return(problem);
			}
			if ((who & rule.Who) == 0)
			{
				return("only " + rule.Who + " have lines for " + when);
			}
			problem = LineProblem(line, rule.Tokens);
			if (problem != null)
			{
				return(problem);
			}
			if (!lines.TryGetValue(when, out List<Added> added))
			{
				added = new List<Added>();
				lines[when] = added;
			}
			string written = line.Trim();
			added.Add(new Added { Who = who, Lines = new[] { ((rule.Formatted != null) ? written.Replace(rule.Formatted, "{0}") : written) } });
			return(null);
		}

		/// <summary>
		/// Adds a talk between two
		/// </summary>
		/// <param name="who">Who can have it</param>
		/// <param name="talk">Its lines, each said by the other of the two in turn</param>
		/// <returns>Why it can't be added, or null once it's added</returns>
		public string AddTalk(VikingSpeakers who, string[] talk)
		{
			string problem = WhoProblem(who);
			if (problem != null)
			{
				return(problem);
			}
			if (talk == null || talk.Length < 2 || talk.Length > MaxTurns)
			{
				return("a talk has 2 to " + MaxTurns + " lines");
			}
			foreach (string line in talk)
			{
				problem = LineProblem(line, TalkTokens);
				if (problem != null)
				{
					return("in \"" + line + "\", " + problem);
				}
			}
			talks.Add(new Added { Who = who, Lines = Array.ConvertAll(talk, (string line) => line.Trim()) });
			return(null);
		}

		/// <summary>
		/// Takes out every line of the mod's own for a moment, leaving the added ones
		/// </summary>
		/// <param name="when">The moment</param>
		/// <param name="who">Who stops saying them</param>
		/// <returns>Why they can't be taken out, or null once they are</returns>
		public string Clear(VikingMoment when, VikingSpeakers who)
		{
			if (!Rules.TryGetValue(when, out Rule rule))
			{
				return("there's no such moment");
			}
			string problem = WhoProblem(who);
			if (problem != null)
			{
				return(problem);
			}
			if ((who & rule.Who) == 0)
			{
				return("only " + rule.Who + " have lines for " + when);
			}
			cleared.TryGetValue(when, out VikingSpeakers already);
			cleared[when] = already | who;
			return(null);
		}

		/// <summary>
		/// Lists the lines a viking could say at a moment, the added ones after the mod's own unless those are taken out
		/// (see Clear)
		/// </summary>
		/// <param name="when">The moment</param>
		/// <param name="own">The mod's own lines</param>
		/// <param name="speaker">What the viking is (see KindOf)</param>
		/// <returns>The lines, as they're written for where the mod's own are picked</returns>
		public string[] With(VikingMoment when, string[] own, VikingSpeakers speaker)
		{
			if (cleared.TryGetValue(when, out VikingSpeakers silent) && Suits(silent, speaker))
			{
				own = new string[0];
			}
			if (!lines.TryGetValue(when, out List<Added> added))
			{
				return(own);
			}
			List<string> all = new List<string>(own);
			foreach (Added line in added)
			{
				if (Suits(line.Who, speaker))
				{
					all.Add(line.Lines[0]);
				}
			}
			return(all.ToArray());
		}

		/// <summary>
		/// Lists the added talks two could have
		/// </summary>
		/// <param name="leader">What the one who starts it is (see KindOf)</param>
		/// <param name="partner">What the other is</param>
		/// <param name="named">Whether their village has a name to fill in</param>
		/// <returns>The talks' lines</returns>
		public List<string[]> Talks(VikingSpeakers leader, VikingSpeakers partner, bool named)
		{
			List<string[]> suited = new List<string[]>();
			foreach (Added talk in talks)
			{
				if (Suits(talk.Who, leader) && Suits(talk.Who, partner) && (named || !Array.Exists(talk.Lines, (string line) => line.Contains(VikingSpeech.VillageToken))))
				{
					suited.Add(talk.Lines);
				}
			}
			return(suited);
		}

		/// <summary>
		/// Checks whether something added is said by a viking
		/// </summary>
		/// <param name="who">Who it was added for</param>
		/// <param name="speaker">What the viking is, 0 for one who says nothing added</param>
		/// <returns>True when it is</returns>
		internal static bool Suits(VikingSpeakers who, VikingSpeakers speaker)
		{
			return(speaker != 0 && (who & speaker) == speaker);
		}

		/// <summary>
		/// Gets which of those lines are added for a viking is
		/// </summary>
		/// <param name="viking">The viking, or null when it isn't known who's speaking</param>
		/// <returns>What it is - PC and NPC together when it isn't known, for only lines both say, or 0 for one of any
		/// other kind, like a hired Dvergr</returns>
		public static VikingSpeakers KindOf(Character viking)
		{
			if (viking == null)
			{
				return(VikingSpeakers.Vikings);
			}
			if (VikingCore.IsVillageDvergr(viking))
			{
				return(VikingSpeakers.Dvergr);
			}
			if (VikingCore.IsNPCViking(viking))
			{
				return(VikingSpeakers.NPC);
			}
			return(VikingCore.IsPCViking(viking) ? VikingSpeakers.PC : 0);
		}

		/// <summary>
		/// Finds what's wrong with who a line or talk is for
		/// </summary>
		/// <param name="who">Who it's for</param>
		/// <returns>What's wrong, or null</returns>
		private static string WhoProblem(VikingSpeakers who)
		{
			return(((who & VikingSpeakers.Everyone) == 0 || (who & ~VikingSpeakers.Everyone) != 0) ? "it's for nobody who can say it" : null);
		}

		/// <summary>
		/// Finds what's wrong with a line
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="tokens">The placeholders it can use</param>
		/// <returns>What's wrong, or null when it can be said</returns>
		private static string LineProblem(string line, string[] tokens)
		{
			if (string.IsNullOrWhiteSpace(line))
			{
				return("it's empty");
			}
			if (line.Trim().Length > MaxLength)
			{
				return("it's longer than " + MaxLength + " characters");
			}
			if (line.Trim().IndexOfAny(new[] { '\r', '\n' }) >= 0)
			{
				return("it has a line break");
			}
			string left = line;
			foreach (string token in tokens)
			{
				left = left.Replace(token, "");
			}
			Match wrong = Regex.Match(left, "\\{[^{}]*\\}?|\\}");
			if (wrong.Success)
			{
				return("it can't use " + wrong.Value + ((tokens.Length > 0) ? ", only " + string.Join(" and ", tokens) : ", or any other placeholder"));
			}
			return(null);
		}
	}
}
