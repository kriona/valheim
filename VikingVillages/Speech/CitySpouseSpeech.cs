using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a city viking says of its spouse now and then - of one it lost when a player talks to it (see
	/// CitySuccession.PastSpousesKey), and of the one it's married to, while they aren't there, to players and to the
	/// city's other vikings (see VillageLife.SpouseAnswer and SpouseTalk)
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them. A spouse may be a woman or a man,
	/// so a line goes by their name
	/// </remarks>
	internal static class CitySpouseSpeech
	{
		/// <summary>
		/// The token the spouse's name is filled in at
		/// </summary>
		internal const string SpouseToken = "{spouse}";

		/// <summary>
		/// The share of the times a player talks to a married viking that it talks of its spouse, and the share of the
		/// talks it starts with another viking that are about them, when it talks of nothing newer
		/// </summary>
		internal const float MarriedChatChance = 0.15f;
		internal const float MarriedTalkChance = 0.1f;

		/// <summary>
		/// What a married viking says to a player of its spouse, with "{0}" for the player's name
		/// </summary>
		internal static readonly string[] MarriedChat =
		{
			"Have you met {spouse}, {0}? We're married. I still don't know how I managed it.",
			"If you run into {spouse}, {0}, say hello from me. I miss that face already.",
			"{spouse} and I never run out of things to talk about, {0}. Mostly which of us snores.",
			"{spouse} says I work too hard, {0}. {spouse} is usually right.",
			"I'd marry {spouse} all over again, {0}. I'd wear better boots, though.",
			"The day goes faster with {spouse} waiting at the end of it, {0}."
		};

		/// <summary>
		/// The talks a married viking starts about its spouse, with "{name}" for the viking spoken to
		/// </summary>
		internal static readonly string[][] MarriedTalks =
		{
			new[] { "{spouse} sang all the way home from the tavern, {name}.", "Was it any good?", "No. I'd have walked twice as far to hear it." },
			new[] { "What should I give {spouse} as a gift, {name}?", "What did you give last time?", "Nothing. That's why I'm asking." },
			new[] { "Have you seen {spouse}, {name}?", "Not for a while. Why?", "No reason. I just like asking." }
		};

		/// <summary>
		/// The share of the time a viking who lost a spouse talks of them
		/// </summary>
		private const float ChatChance = 0.15f;

		/// <summary>
		/// What it says, with "{0}" for the player's name and "{spouse}" for its late spouse's
		/// </summary>
		internal static readonly string[] Chat =
		{
			"I still think of {spouse} every evening, {0}.",
			"{spouse} and I were married, {0}. The house is quiet without that laugh.",
			"Not a day goes by I don't miss {spouse}, {0}.",
			"{spouse} would have liked you, {0}. We'd have had you over for supper.",
			"I kept {spouse}'s cup by the hearth, {0}. Silly, I know."
		};

		/// <summary>
		/// Picks what a viking says of a spouse it lost, ChatChance of the time when it has lost one
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="player">The player's name</param>
		/// <returns>The line, or null when it says something else</returns>
		public static string ChatFor(Character viking, ZDO zdo, string player)
		{
			string past = ((zdo != null) ? zdo.GetString(CitySuccession.PastSpousesKey) : "");
			if (past.Length == 0 || Random.value >= ChatChance)
			{
				return(null);
			}
			string[] spouses = past.Split('\n');
			string spouse = spouses[Random.Range(0, spouses.Length)];
			return(Fill(LineMemory.ChooseFor(viking, Chat), spouse, player));
		}

		/// <summary>
		/// Fills in a line said to a player
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="spouse">The spouse's name</param>
		/// <param name="player">The player's name</param>
		/// <returns>The line to say</returns>
		internal static string Fill(string line, string spouse, string player)
		{
			return(line.Replace(SpouseToken, spouse).Replace("{0}", player));
		}

		/// <summary>
		/// Fills in the spouse's name in each line of a talk
		/// </summary>
		/// <param name="talk">The talk's lines, or null for none</param>
		/// <param name="spouse">The spouse's name</param>
		/// <returns>The lines, filled in but for the name of the one spoken to, or null for none</returns>
		internal static string[] Fill(string[] talk, string spouse)
		{
			return((talk != null) ? System.Array.ConvertAll(talk, (string line) => line.Replace(SpouseToken, spouse)) : null);
		}
	}
}
