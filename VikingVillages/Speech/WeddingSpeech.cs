namespace VikingVillages
{
	/// <summary>
	/// What's said of a city's weddings - engaged vikings of the one they're to wed, the city of the wedding to come, and
	/// at the ceremony (see CityWedding) the Jarl's speech, a line for each part of it in turn, each of the couple's vows,
	/// the Jarl naming them wed, and the crowd cheering their kiss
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
		/// The token for the player's name in what's said to a player, and "{betrothed}" for the one an engaged viking is
		/// to wed
		/// </summary>
		internal const string PlayerToken = "{0}";
		internal const string BetrothedToken = "{betrothed}";

		/// <summary>
		/// How likely an engaged viking, or anyone else of the city while its wedding is on, is to say one of these lines
		/// when a player talks to it
		/// </summary>
		internal const float EngagedChance = 0.25f;
		internal const float AnswerChance = 0.4f;

		/// <summary>
		/// What an engaged viking says to a player of the one it's to wed - any day it's engaged, while the city prepares
		/// for its wedding, and on the day
		/// </summary>
		internal static readonly string[] Engaged =
		{
			"{betrothed} and I are to be wed, {0}! I still can't quite believe it.",
			"Have you met {betrothed}, {0}? We're engaged. I'm the luckiest Viking in the city.",
			"I never thought I'd find someone again, {0}. Then {betrothed} came along.",
			"{betrothed} makes the days lighter, {0}. I can't wait to be wed.",
			"We're only waiting on the right day, {0}. {betrothed} and I will be wed soon enough."
		};
		internal static readonly string[] EngagedPrepare =
		{
			"Tomorrow I marry {betrothed}, {0}! My hands won't stop shaking.",
			"The whole city's getting ready for us, {0}. {betrothed} and I are to be wed tomorrow!",
			"Will you come see {betrothed} and me wed tomorrow, {0}? It'd mean a lot.",
			"I keep going over my vows, {0}. I want them right for {betrothed}."
		};
		internal static readonly string[] EngagedDay =
		{
			"Today's the day, {0}! By evening {betrothed} and I will be wed.",
			"How does the crown look, {0}? I want {betrothed} to remember this day.",
			"Half past five at the maypole, {0}. Don't you dare be late!",
			"I've waited a long while for today, {0}. {betrothed} is worth every day of it."
		};

		/// <summary>
		/// What anyone else of the city says to a player of the wedding to come, while the city prepares for it, and on
		/// the day
		/// </summary>
		internal static readonly string[] CityPrepare =
		{
			"{first} and {second} are to be wed tomorrow, {0}! You'll come, won't you?",
			"Have you heard, {0}? There's a wedding tomorrow. {first} and {second}!",
			"A wedding tomorrow, {0}! The Jarl's even bought fireworks.",
			"About time {first} and {second} were wed, if you ask me, {0}."
		};
		internal static readonly string[] CityDay =
		{
			"The wedding's at the maypole at half past five, {0}. Come along!",
			"{first} and {second} are wed this evening, {0}. I'll have my Tankard ready.",
			"Work first, then the wedding, {0}. The day can't go fast enough.",
			"Fireworks at the wedding tonight, {0}! Don't miss them."
		};

		/// <summary>
		/// Picks the lines a city viking says to a player of a wedding - its own when it's engaged, and the city's for
		/// anyone else while the city prepares for its wedding or holds it
		/// </summary>
		/// <param name="stage">The city's celebration's stage today</param>
		/// <param name="engaged">Whether the viking is engaged</param>
		/// <param name="inCouple">Whether it's one of the couple of the city's wedding</param>
		/// <returns>The lines, or null when it has nothing to say of a wedding</returns>
		internal static string[] AnswersFor(CityCelebration.Stage stage, bool engaged, bool inCouple)
		{
			if (inCouple && stage == CityCelebration.Stage.PrepareWedding)
			{
				return(EngagedPrepare);
			}
			if (inCouple && stage == CityCelebration.Stage.Wedding)
			{
				return(EngagedDay);
			}
			if (engaged)
			{
				return(Engaged);
			}
			if (stage == CityCelebration.Stage.PrepareWedding)
			{
				return(CityPrepare);
			}
			if (stage == CityCelebration.Stage.Wedding)
			{
				return(CityDay);
			}
			return(null);
		}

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
