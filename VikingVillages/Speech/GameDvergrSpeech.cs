using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What the game's Dvergr say to a player talking to them (see DvergrTalk) - giving their name the first time, in
	/// their short gruff words, or in whole sentences from a city's Ambassador, and answering out in the world. Those of a
	/// Dvergr envoy answer with the envoy's lines once they know a player (see EnvoySpeech)
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them. The lines are picked and filled
	/// in the way the envoy's are (see EnvoySpeech.Pick), and "{self}" is the Dvergr's own name
	/// </remarks>
	internal static class GameDvergrSpeech
	{
		/// <summary>
		/// The token a Dvergr's own name is filled in at
		/// </summary>
		internal const string SelfToken = "{self}";

		/// <summary>
		/// What one of the game's Dvergr says the first time a player talks to it, telling them its name
		/// </summary>
		internal static readonly string[] Introductions =
		{
			"Hm. {self}. That is me.",
			"{self}. Remember it.",
			"Name? {self}. Yours?",
			"{self}, of the Dvergr. Hm.",
			"They call me {self}. You?"
		};

		/// <summary>
		/// What a city's Ambassador says the first time a player talks to them, telling them their name - in whole
		/// sentences, as the one who speaks for the Dvergr
		/// </summary>
		internal static readonly string[] AmbassadorIntroductions =
		{
			"I am {self}, Ambassador of the Dvergr. Well met, {player}.",
			"My name is {self}. I speak for my elders in {village}.",
			"{self}, Ambassador to {village}. I will remember your face, {player}."
		};

		/// <summary>
		/// What one of the game's Dvergr out in the world says to a player it knows talking to it - not one of an envoy
		/// </summary>
		internal static readonly string[] Answers =
		{
			"Hm. {player}.",
			"You again. Want something?",
			"Talk fast. Work waiting.",
			"Copper? Tin? You trade?",
			"Long day. Short rest.",
			"Strong arms. Good for digging.",
			"{mistlands}Our mine. Not yours.",
			"{mistlands}Mist hides much. Careful.",
			"{mistlands}Black marble. Good stone. Heavy.",
			"{mistlands}Seekers near. Stay sharp.",
			"{ashlands}Charred everywhere. Kill some.",
			"{ashlands}Hot. Beard suffers.",
			"{ashlands}Tower holds. For now."
		};

		/// <summary>
		/// Picks what a Dvergr says the first time a player talks to it, telling them its name
		/// </summary>
		/// <param name="self">Its name</param>
		/// <param name="ambassador">Whether it's a city's Ambassador</param>
		/// <param name="values">The values the line is filled in with, by token (see EnvoySpeech.Values)</param>
		/// <returns>The line, or null when none fits</returns>
		internal static string Introduction(string self, bool ambassador, Dictionary<string, string> values)
		{
			string line = EnvoySpeech.Pick((ambassador ? AmbassadorIntroductions : Introductions), values);
			return(line?.Replace(SelfToken, self));
		}

		/// <summary>
		/// Picks what one of the game's Dvergr out in the world says to a player it knows talking to it
		/// </summary>
		/// <param name="values">The values the line is filled in with, by token (see EnvoySpeech.Values)</param>
		/// <returns>The line, or null when none fits</returns>
		internal static string Answer(Dictionary<string, string> values)
		{
			return(EnvoySpeech.Pick(Answers, values));
		}
	}
}
