namespace VikingVillages
{
	/// <summary>
	/// What a city's vikings say of their Jarl, to each other and to players - speaking well of the Jarl while the Jarl is
	/// in the city (see VillageLife.JarlPraiseTalk and JarlPraiseAnswer), and remarking on it while the Jarl is away on a
	/// quest (see VillageLife.JarlAwayTalk and JarlAwayAnswer)
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them. "{jarl}" is the Jarl's first name,
	/// "{name}" the viking spoken to in a talk, and "{0}" the player's name. The Jarl may be a woman or a man, so a line
	/// goes by the name or "the Jarl"
	/// </remarks>
	internal static class JarlSpeech
	{
		/// <summary>
		/// The token the Jarl's name is filled in at
		/// </summary>
		internal const string JarlToken = "{jarl}";

		/// <summary>
		/// The share of the talks two of a city's vikings have that they speak well of their Jarl in, when they talk of
		/// nothing newer, and the share of the times a player talks to one that it does
		/// </summary>
		internal const float PraiseTalkChance = 0.1f;
		internal const float PraiseChatChance = 0.15f;

		/// <summary>
		/// The share of the talks two of a city's vikings have that are about their Jarl being away, while the Jarl is,
		/// and the share of the times a player talks to one that it says so
		/// </summary>
		internal const float AwayTalkChance = 0.2f;
		internal const float AwayChatChance = 0.25f;

		/// <summary>
		/// The talks two vikings have speaking well of their Jarl
		/// </summary>
		internal static readonly string[][] PraiseTalks =
		{
			new[] { "The Jarl asked after my family this morning, {name}.", "{jarl} asks everyone. And remembers the answers." },
			new[] { "Say what you like about {jarl}, {name}, but this city's never been better run.", "I wasn't going to say anything.", "Good. Because it's true." },
			new[] { "We could have done worse for a Jarl, {name}.", "Worse? We couldn't have done better than {jarl}." },
			new[] { "Would you want to be Jarl, {name}?", "And settle everyone's quarrels? No. {jarl} is welcome to it.", "And better at it than either of us." },
			new[] { "Some Jarls never leave their throne.", "Not {jarl}. Ours knows every street in the city.", "And everyone who lives on them." },
			new[] { "I'd follow {jarl} anywhere, {name}.", "Even to the Ashlands?", "Well. Most places." }
		};

		/// <summary>
		/// What a viking says to a player, speaking well of its Jarl
		/// </summary>
		internal static readonly string[] PraiseChat =
		{
			"Have you met {jarl}, {0}? You won't find a better Jarl anywhere.",
			"The city's in good hands with {jarl}, {0}.",
			"If something's troubling you, {0}, go and see {jarl}. Our Jarl always listens.",
			"{jarl} is fair with everyone, {0}. That's rarer than silver.",
			"I've heard of other Jarls, {0}. I wouldn't trade {jarl} for any of them.",
			"We sleep well behind these walls, {0}. We have {jarl} to thank for that."
		};

		/// <summary>
		/// The talks two vikings have about their Jarl being away
		/// </summary>
		internal static readonly string[][] AwayTalks =
		{
			new[] { "I'm acting Jarl while {jarl} is gone, {name}.", "No you're not." },
			new[] { "We'll hold down the fort until {jarl} gets back, {name}.", "How hard can it be?", "Don't tempt the gods." },
			new[] { "The Jarl's house is quiet with {jarl} away.", "Don't even think about trying the throne, {name}.", "I only sat in it once." },
			new[] { "Who settles our quarrels while {jarl} is away, {name}?", "No one. We'll have to get along.", "That'll never work." },
			new[] { "Any word from {jarl}, {name}?", "Not yet. The road's long.", "I'll sleep better once our Jarl is home." },
			new[] { "{jarl} left the city in our hands, {name}.", "In whose hands?", "That's what worries me too." }
		};

		/// <summary>
		/// What a viking says to a player while its Jarl is away
		/// </summary>
		internal static readonly string[] AwayChat =
		{
			"We'll hold down the fort until {jarl} gets back, {0}.",
			"If you're looking for {jarl}, {0}, you'll have to wait. Our Jarl is away.",
			"{jarl} is away, {0}, so I'm acting Jarl. Don't ask the others about it.",
			"The city isn't the same with {jarl} away, {0}.",
			"{jarl} will be back before long, {0}. Until then, we pretend to know what we're doing.",
			"Help us keep the walls standing, {0}. {jarl} would like to come home to all of them."
		};

		/// <summary>
		/// Fills in the Jarl's name in each line of a talk
		/// </summary>
		/// <param name="talk">The talk's lines</param>
		/// <param name="jarl">The Jarl's name</param>
		/// <returns>The lines, filled in but for the name of the one spoken to</returns>
		internal static string[] Fill(string[] talk, string jarl)
		{
			return(System.Array.ConvertAll(talk, (string line) => line.Replace(JarlToken, jarl)));
		}

		/// <summary>
		/// Fills in a line said to a player
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="jarl">The Jarl's name</param>
		/// <param name="player">The player's name</param>
		/// <returns>The line to say</returns>
		internal static string Fill(string line, string jarl, string player)
		{
			return(line.Replace(JarlToken, jarl).Replace("{0}", player));
		}
	}
}
