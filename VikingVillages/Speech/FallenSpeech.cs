using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What PC and NPC vikings say fondly about one of their village who died, for as long as they remember them - only one
	/// they knew (see FallenMemory) - to a player who talks to them now and then, and in a talk with a viking who came
	/// after they died and goes by their name. Each line speaks of the dead as the woman or man they were
	/// </summary>
	/// <remarks>
	/// "{they}", "{They}", "{them}" and "{their}" are filled in with the dead viking's words - "she", "She", "her" and
	/// "her" for a woman, and "he", "He", "him" and "his" for a man
	/// </remarks>
	internal static class FallenSpeech
	{
		/// <summary>
		/// The token a dead viking's name is filled in at
		/// </summary>
		internal const string FallenToken = "{fallen}";

		/// <summary>
		/// The tokens a dead viking's words are filled in at, and the words for a woman and for a man, side by side
		/// </summary>
		private static readonly string[][] Pronouns =
		{
			new[] { "{they}", "she", "he" },
			new[] { "{They}", "She", "He" },
			new[] { "{them}", "her", "him" },
			new[] { "{their}", "her", "his" }
		};

		/// <summary>
		/// The share of the times a player talks to a viking who remembers one of its village who died that it talks
		/// about them
		/// </summary>
		private const float ChatChance = 0.2f;

		/// <summary>
		/// What a viking says about one of its village who died when a player talks to it, with "{0}" for the player's
		/// name
		/// </summary>
		internal static readonly string[] Chat =
		{
			"{fallen} would have liked you, {0}.",
			"I keep thinking of {fallen}, {0}. {They} could always make me laugh.",
			"Raise a horn for {fallen} tonight, {0}. {They} earned it.",
			"{fallen} never turned anyone away who needed help, {0}.",
			"The village isn't the same without {fallen}, {0}. {They} had the biggest heart of us all.",
			"I hope {fallen} is feasting in Valhalla, {0}. No one deserves it more.",
			"{fallen} taught me half of what I know, {0}.",
			"Whenever the fire burns bright, {0}, I think of {fallen} and {their} stories.",
			"{fallen} always had a kind word for everyone, {0}. Even for me."
		};

		/// <summary>
		/// The talks a viking starts with one who came to the village after one of its dead died and goes by their name,
		/// where "{name}" is the newcomer's
		/// </summary>
		internal static readonly string[][] KnewNamesakeTalks =
		{
			new[] { "{name}... I knew someone with that name.", "Did you?", "{fallen}. One of the best of us. Wear the name well." },
			new[] { "You know, {name}, I knew someone who went by your name.", "A friend of yours?", "A good one. {fallen} would have liked you." },
			new[] { "Every time I call your name, {name}, I think of {fallen}.", "Someone you knew?", "Someone I'll never forget. {They} made this village a better place." },
			new[] { "There was another {name} here before you came.", "Tell me about {fallen}.", "Kind, stubborn and the first to help. We all miss {them}." }
		};

		/// <summary>
		/// The talks a viking who came to the village after one of its dead died and goes by their name starts with one
		/// who knew them, where "{name}" is the one who knew them
		/// </summary>
		internal static readonly string[][] HeardNamesakeTalks =
		{
			new[] { "They tell me someone here had my name before me, {name}.", "{fallen}. I knew {them} well. {They} had a heart as big as the hall.", "Then I'll try to live up to it." },
			new[] { "Folk look at me oddly when they hear my name, {name}.", "We had a {fallen} here once. Dear to all of us.", "Then I'll wear the name with care." }
		};

		/// <summary>
		/// Picks what a viking says about one of its village who died that it knew when a player talks to it, ChatChance
		/// of the time while it remembers any
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="village">Its village</param>
		/// <param name="player">The player's name</param>
		/// <returns>The line, or null when it says something else</returns>
		public static string ChatAbout(Character viking, Village village, string player)
		{
			if (Random.value >= ChatChance)
			{
				return(null);
			}
			List<FallenMemory.Dead> remembered = FallenMemory.Remembered(viking, village, false);
			if (remembered.Count == 0)
			{
				return(null);
			}
			FallenMemory.Dead dead = remembered[Random.Range(0, remembered.Count)];
			return(Fill(LineMemory.ChooseFor(viking, Chat), player, dead.Name, dead.Woman));
		}

		/// <summary>
		/// Picks a talk between a viking who knew one of the village's dead and one who came after and goes by their name
		/// </summary>
		/// <param name="firstKnew">Whether the one starting the talk knew the dead viking, rather than going by their name
		/// </param>
		/// <returns>The talk's lines</returns>
		public static string[] NamesakeTalk(bool firstKnew)
		{
			return(LineMemory.Choose((firstKnew) ? KnewNamesakeTalks : HeardNamesakeTalks, VikingSpeech.FirstLine));
		}

		/// <summary>
		/// Fills in the player's and the dead viking's names and the dead viking's words in a line
		/// </summary>
		/// <param name="line">The line, with "{0}" for the player's name and "{fallen}" for the dead viking's</param>
		/// <param name="player">The player's name</param>
		/// <param name="fallen">The dead viking's name</param>
		/// <param name="woman">Whether the dead viking was a woman</param>
		/// <returns>The line to say</returns>
		internal static string Fill(string line, string player, string fallen, bool woman)
		{
			return(WithPronouns(line, woman).Replace(FallenToken, fallen).Replace("{0}", player));
		}

		/// <summary>
		/// Fills in a dead viking's words in a line - the woman's or the man's
		/// </summary>
		/// <param name="line">The line, with "{they}", "{They}", "{them}" and "{their}" where they go</param>
		/// <param name="woman">Whether the dead viking was a woman</param>
		/// <returns>The line</returns>
		internal static string WithPronouns(string line, bool woman)
		{
			foreach (string[] pronoun in Pronouns)
			{
				line = line.Replace(pronoun[0], ((woman) ? pronoun[1] : pronoun[2]));
			}
			return(line);
		}
	}
}
