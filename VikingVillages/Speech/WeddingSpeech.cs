namespace VikingVillages
{
	/// <summary>
	/// What's said at a city's wedding ceremony (see CityWedding) - the Jarl's speech, a line for each part of it in turn,
	/// each of the couple's vows, the Jarl naming them wed, and the crowd cheering their kiss
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them. "{first}" and "{second}" are the
	/// couple, and "{partner}" the one of them the other makes their vow to
	/// </remarks>
	internal static class WeddingSpeech
	{
		/// <summary>
		/// The tokens a line is filled in at
		/// </summary>
		internal const string FirstToken = "{first}";
		internal const string SecondToken = "{second}";
		internal const string PartnerToken = "{partner}";

		/// <summary>
		/// The Jarl's speech, a line each in turn - gathering everyone, on the couple, and on marriage
		/// </summary>
		internal static readonly string[] JarlOpening =
		{
			"Friends, we're gathered here to see {first} and {second} wed!",
			"Gather round, everyone! Today two of our own become one family.",
			"Quiet now, all of you. We've a wedding to see to."
		};
		internal static readonly string[] JarlCouple =
		{
			"{first} and {second} have stood by this city through good days and hard ones. Now they'll stand by each other.",
			"I've known {first} and {second} a long while. I can't think of two who deserve this more.",
			"Not every day brings a wedding. {first}, {second} - this one's yours."
		};
		internal static readonly string[] JarlMarriage =
		{
			"A marriage is a roof over two. Keep it mended, and it'll keep out any storm.",
			"May your hearth stay warm, your larder full, and your quarrels short.",
			"The gods see what's done here today. Keep your word to each other, always."
		};

		/// <summary>
		/// The vow each of the couple makes to the other
		/// </summary>
		internal static readonly string[] Vows =
		{
			"{partner}, I'll stand by you, at the hearth and on the road, for all my days.",
			"{partner}, my home is yours, my bread is yours, and my heart is yours.",
			"Before the gods and all of you, {partner}, I take you as mine, and give myself as yours."
		};

		/// <summary>
		/// The Jarl naming the couple wed, before their kiss
		/// </summary>
		internal static readonly string[] JarlPronounce =
		{
			"Then by the gods and before this city, I name you wed! Kiss, you two!",
			"It's done - you're wed! Go on, kiss!",
			"Let it be known: {first} and {second} are wed! Now kiss!"
		};

		/// <summary>
		/// What some of the crowd say as they cheer the couple's kiss
		/// </summary>
		internal static readonly string[] CrowdCheer =
		{
			"Hooray!",
			"To the couple!",
			"Skål to {first} and {second}!",
			"Finally!"
		};

		/// <summary>
		/// Picks the Jarl's line of the ceremony - its speech's three lines, and naming the couple wed
		/// </summary>
		/// <param name="line">The line's index (see CityWedding.LineAt)</param>
		/// <returns>The lines to pick from, or null for a line that isn't the Jarl's</returns>
		internal static string[] JarlLines(int line)
		{
			switch (line)
			{
				case 0:
					return(JarlOpening);
				case 1:
					return(JarlCouple);
				case 2:
					return(JarlMarriage);
				case CityWedding.Pronounce:
					return(JarlPronounce);
				default:
					return(null);
			}
		}

		/// <summary>
		/// Fills in a line with the couple's names
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="first">One of the couple</param>
		/// <param name="second">The other</param>
		/// <param name="partner">The one a vow is made to, or ""</param>
		/// <returns>The line filled in</returns>
		internal static string Fill(string line, string first, string second, string partner)
		{
			return(line.Replace(FirstToken, first).Replace(SecondToken, second).Replace(PartnerToken, partner));
		}
	}
}
