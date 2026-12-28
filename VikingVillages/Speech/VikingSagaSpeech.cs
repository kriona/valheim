using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a viking named Völsung says now and then to a player it knows - a nod to the Völsunga saga and the king
	/// of its first chapters, whose name the viking shares
	/// </summary>
	internal static class VikingSagaSpeech
	{
		/// <summary>
		/// How likely a viking with one of the names talks about it when a player it knows talks to it
		/// </summary>
		private const float ChatChance = 0.25f;

		/// <summary>
		/// What a viking says by its name, with {0} for the player's name
		/// </summary>
		internal static readonly Dictionary<string, string[]> Lines = new Dictionary<string, string[]>(System.StringComparer.OrdinalIgnoreCase)
		{
			{
				"Völsung", new[]
				{
					"I've told a popular story or two, {0}. Mine's been told a good few more times than most.",
					"I've been told I'm an accomplished poet, {0}. It runs in the family. So do dragons.",
					"My mother carried me six years before I was born, {0}. I've been in no hurry about anything since.",
					"A valkyrie dropped an apple in my father's lap, {0}, and in time there was me. Then I married her. Don't ask.",
					"My great-grandfather is the Allfather, {0}. He drops by now and then, in a hood. Never stays for supper.",
					"My grandson slew a dragon, {0}. I know, everyone's grandson slew a dragon. Mine really did."
				}
			}
		};

		/// <summary>
		/// Picks what a viking with one of the names says when a player it knows talks to it - now and then, when it has
		/// one of them
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <param name="viking">The viking's name, or ""</param>
		/// <returns>The line, or null when it says something else</returns>
		public static string Chat(string player, string viking)
		{
			if (Random.value >= ChatChance)
			{
				return(null);
			}
			return(For(viking, player, (int count) => Random.Range(0, count)));
		}

		/// <summary>
		/// Picks a line for a viking's name, by its first name, filling in the player's name - leaving out what only PC
		/// vikings say for an NPC viking (see VikingSpeech.Says)
		/// </summary>
		/// <param name="viking">The viking's name, with any byname after it, like "Völsung the Old"</param>
		/// <param name="player">The player's name</param>
		/// <param name="pick">Picks an index below the count it's given</param>
		/// <returns>The line, or null when its name has none or it says none of them</returns>
		internal static string For(string viking, string player, System.Func<int, int> pick)
		{
			if (!Lines.TryGetValue(VikingLoreSpeech.FirstName(viking), out string[] lines))
			{
				return(null);
			}
			string[] spoken = System.Array.FindAll(lines, (string line) => VikingSpeech.Says(line));
			if (spoken.Length == 0)
			{
				return(null);
			}
			return(string.Format(LineMemory.PickBy(spoken, pick), player));
		}
	}
}
