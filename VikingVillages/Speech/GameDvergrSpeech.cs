using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What the game's Dvergr say to a player talking to them (see DvergrTalk) - giving their name the first time, in the
	/// chatty, grumbling way of the game's own lines, or formally from a city's Ambassador, and answering out in the
	/// world. Those of a Dvergr envoy answer with the envoy's lines once they know a player (see EnvoySpeech), and the
	/// Ashlands' Dvergr say lines of their own in place of these (see AshlandsDvergrSpeech)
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
			"Name's {self}, since you're asking. And who might you be?",
			"I'm {self}. Pleased to meet you, I suppose.",
			"{self}, at your service. Well, not really at your service, but you know what I mean.",
			"They call me {self}. Try not to forget it.",
			"Åtett! I'm {self}. Not many humans bother to ask."
		};

		/// <summary>
		/// What a city's Ambassador says the first time a player talks to them, telling them their name - formally, as
		/// the one who speaks for the Dvergr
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
			"Oh, it's you again, {player}. Still alive, I see.",
			"Back again, {player}? Don't tell me you've lost your way.",
			"If you're looking for work, there's plenty. The pay's terrible, mind.",
			"Got any copper to trade? Tin, maybe? No? Pity.",
			"My feet are killing me. Don't suppose you've got a stool on you?",
			"You've got strong arms for a human. Ever thought about digging for a living?",
			"Our kin in Nidavellir must think us long dead by now. Maybe they're right.",
			"Back in Nidavellir, they'd never believe the things we've seen out here...",
			"Some of our lot stayed up in the Deep North. Brownbeards, they are now. They say they like it. Daft.",
			"{mistlands}We were digging these mines long before your people came, you know.",
			"{mistlands}You never know what's lurking in this mist. Keep your wits about you.",
			"{mistlands}Black marble's heavy work, but there's nothing finer to build with.",
			"{mistlands}These mines are nothing next to the halls of Nidavellir. Still, they're ours now.",
			"{mistlands}Watch out for the seekers, {player}. They don't take kindly to visitors."
		};

		/// <summary>
		/// Picks what a Dvergr says the first time a player talks to it, telling them its name
		/// </summary>
		/// <param name="self">Its name</param>
		/// <param name="ambassador">Whether it's a city's Ambassador</param>
		/// <param name="ashlands">Whether it's one of the Ashlands' Dvergr</param>
		/// <param name="values">The values the line is filled in with, by token (see EnvoySpeech.Values)</param>
		/// <returns>The line, or null when none fits</returns>
		internal static string Introduction(string self, bool ambassador, bool ashlands, Dictionary<string, string> values)
		{
			string line = EnvoySpeech.Pick(AshlandsDvergrSpeech.For((ambassador ? AmbassadorIntroductions : Introductions), ashlands), values);
			return(line?.Replace(SelfToken, self));
		}

		/// <summary>
		/// Picks what one of the game's Dvergr out in the world says to a player it knows talking to it
		/// </summary>
		/// <param name="ashlands">Whether it's one of the Ashlands' Dvergr</param>
		/// <param name="values">The values the line is filled in with, by token (see EnvoySpeech.Values)</param>
		/// <returns>The line, or null when none fits</returns>
		internal static string Answer(bool ashlands, Dictionary<string, string> values)
		{
			return(EnvoySpeech.Pick(AshlandsDvergrSpeech.For(Answers, ashlands), values));
		}
	}
}
