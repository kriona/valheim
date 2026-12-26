using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What a traveler who's one of the game's Dvergr says, chatting and grumbling the way the game's own Dvergr do -
	/// answering players, talking with the village's vikings about its travels, trading its food and saying goodbye, and
	/// in the game's own talk now and then, greeting players and as they walk off - and what the village's vikings say
	/// about it, to each other and to players, while it's there and for a while after (see Traveler.IsDvergr)
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them. The lines are filled in the way a
	/// viking traveler's are (see TravelerSpeech), and "{name}" in a talk is the one spoken to, left out when that's the
	/// Dvergr, who goes by no name to the vikings (see EnvoySpeech.Address). It tells a player its name the first time
	/// they talk to it, as the game's Dvergr do anywhere (see DvergrTalk.Introduce), and greets players through the
	/// game's own talk, so its sets have no greetings of their own
	/// </remarks>
	internal static class DvergrTravelerSpeech
	{
		/// <summary>
		/// What it says when a player it knows talks to it in a village, by day and at night
		/// </summary>
		internal static readonly string[] DayAnswers =
		{
			"Came from {from}, {player}. My knees felt every step of it.",
			"Off to {to} next. Trading, mostly. And complaining. Mostly complaining.",
			"{fromfolk} in {from} makes a decent ale. For a human.",
			"I promised {tofolk} I'd bring news to {to}. Here's hoping something happens.",
			"You Vikings build everything out of wood. Lovely smell. Terrible idea.",
			"{home} is home, {player}, but a Dvergr likes to see a bit of the world now and then.",
			"Ever tried black marble for a wall, {player}? No? Shame.",
			"Your sun's very bright up here. Does it ever get tired?",
			"The folk of {village} keep a good fire. Nice and hot. Good for the knees.",
			"Does every Viking shout this much, or just the ones in {village}?"
		};
		internal static readonly string[] NightAnswers =
		{
			"No bed for me, {player}. I'll sit by the fire and rest my knees till morning.",
			"Off to {to} at first light. Well, second light. Third, maybe.",
			"Quiet nights are the best nights. Fewer Vikings shouting.",
			"Nights up here are almost as dark as a good mine. Almost.",
			"A warm fire and the stars out. I've had far worse nights in {home}."
		};

		/// <summary>
		/// The talks it starts with one of the village's vikings, a line each in turn, the Dvergr first
		/// </summary>
		internal static readonly string[][] TravelerTalks =
		{
			new[] { "Came here from {from}, {name}. On foot. On these knees.", "{from}? That's a long walk.", "Tell my knees. They've been telling me all day." },
			new[] { "Your walls are wood, {name}. All of them.", "That's how we build.", "Brave. Foolish, but brave." },
			new[] { "I met {fromfolk} back in {from}.", "Is that so? How are they?", "Loud. Like the rest of you." },
			new[] { "In {home}, we'd call weather like this a holiday, {name}.", "Then I'm glad I don't live there." },
			new[] { "Off to {to} next, {name}.", "Safe road, then.", "Safe road, soft ground and a good ale at the end of it." },
			new[] { "Your fire's a good one, {name}.", "We keep it well. Stay as long as you like.", "Just the night. My kin will wonder where I've got to." },
			new[] { "Do Vikings ever stop shouting, {name}?", "Not that I've noticed.", "Ha! Thought not." },
			new[] { "Is there any ale about, {name}? Asking for my knees.", "We've mead.", "Mead! Even better." }
		};

		/// <summary>
		/// The talks one of the village's vikings starts with it, a line each in turn, the village's viking first
		/// </summary>
		internal static readonly string[][] VillagerTalks =
		{
			new[] { "Where are you headed, {name}?", "{to}, if my knees hold out." },
			new[] { "What's it like in {home}, {name}?", "Home. Grim, mind you. You'd hate it.", "I believe you." },
			new[] { "How was the road from {from}, {name}?", "Long, wet and full of things that bite." },
			new[] { "Any news from {from}, {name}?", "{fromfolk} sends greetings. Loudly. They're a Viking, after all." },
			new[] { "You're welcome by our fire, {name}.", "Åtett, and thank you. A good fire's worth a lot on the road." },
			new[] { "I've never seen one of the Dvergr out on the road before, {name}.", "We get about more than you'd think. Just not where you're looking." }
		};

		/// <summary>
		/// The talks two of the village's vikings have about it while it's there, and once it has left
		/// </summary>
		internal static readonly string[][] VisitingTalks =
		{
			new[] { "Have you met {traveler}?", "The Dvergr? Came all the way from {from}." },
			new[] { "A Dvergr by our fire tonight.", "Good. They'll bring news.", "And grumble about our walls." },
			new[] { "{traveler} says they're bound for {to}.", "A long way. Rather them than me." },
			new[] { "{traveler} came all the way from {home}.", "Then they've seen worse than anything around here." },
			new[] { "Did you hear {traveler} grumbling about the noise?", "We're not that loud.", "WHAT?" }
		};
		internal static readonly string[][] VisitedTalks =
		{
			new[] { "I wonder if {traveler} made it to {to}.", "Grumbling the whole way, I'd wager." },
			new[] { "It's been quiet since {traveler} left.", "Too quiet. I miss the grumbling." },
			new[] { "{traveler} left us some food from {home}.", "Dvergr food! I wonder what's in it.", "Best not to ask." }
		};

		/// <summary>
		/// What one of the village's vikings says to a player talking to it about the Dvergr while it's there, and once it
		/// has left
		/// </summary>
		internal static readonly string[] VisitingAnswers =
		{
			"We have a Dvergr guest, {player} - {traveler}, from {from}.",
			"{traveler} is passing through on the way to {to}. Mind your manners.",
			"Have you met {traveler}, {player}? Came all the way from {home}. Grumbles a lot, but good company."
		};
		internal static readonly string[] VisitedAnswers =
		{
			"{traveler} left for {to}, {player}. Grumbled all the way out of the village.",
			"A Dvergr by our fire, {player}! We'll be telling that one for years."
		};

		/// <summary>
		/// What it says as it trades its food at a village chest
		/// </summary>
		internal static readonly string[] TradeLines =
		{
			"A little of yours for a little of mine. That's how the Dvergr trade.",
			"I'll leave you some food from {home}. Don't ask what's in it.",
			"Fair trade. Your food smells better than ours, mind."
		};

		/// <summary>
		/// What it says as it sets off from a village
		/// </summary>
		internal static readonly string[] FarewellLines =
		{
			"Tettå, {village}! Thanks for the fire.",
			"Right, off to {to}. My knees and I thank you.",
			"Time I was on my way. {to} won't come to me.",
			"Tettå! Keep that fire burning."
		};

		/// <summary>
		/// What it says now and then in the game's own talk, in a village and in a city, as a player stands near - in
		/// place of the game's own lines, which are for the Dvergr's mines and the wilds (see DvergrTalk)
		/// </summary>
		internal static readonly string[] IdleTalk =
		{
			"A long road from {home}. My knees want a word with me.",
			"{village} is a busy place. Do Vikings ever stop shouting?",
			"Too much sky up here. It makes my head spin.",
			"I wonder what the ale's like in {to}...",
			"Something smells good. I hope it's for sharing.",
			"A bit of sun on my face... Don't tell anyone in {home} I liked it.",
			"No mines anywhere. How do they live like this?"
		};
		internal static readonly string[] CityIdleTalk =
		{
			"A long road from {home}. My knees want a word with me.",
			"{village} is a busy place. Do Vikings ever stop shouting?",
			"So many shops! Doesn't anyone here just dig?",
			"Stone at the bottom of the walls, at least. That's a start.",
			"I wonder what the ale's like in {to}...",
			"Something smells good. I hope it's for sharing."
		};

		/// <summary>
		/// How it greets a player coming near, and what it says as one walks off, in the game's own talk
		/// </summary>
		internal static readonly string[] Greets =
		{
			"Åtett! Hello there, Viking.",
			"Oh, hello. Another traveler?",
			"Greetings from a Dvergr on the road!"
		};
		internal static readonly string[] Goodbyes =
		{
			"Off you go, then.",
			"Tettå. Mind the road.",
			"Farewell, Viking."
		};

		/// <summary>
		/// The talks a city's Jarl welcomes it with, the Jarl first
		/// </summary>
		internal static readonly string[][] JarlWelcomes =
		{
			new[] { "Welcome to {village}, {name}. I'm the Jarl here.", "Åtett, Jarl. Your city is the talk of {home}.", "Then stay the night and see why." },
			new[] { "A Dvergr on the road! Welcome, {name}.", "Thank you, Jarl. Your walls are nearly as good as ours.", "Nearly? Stay, and I'll show you the rest." },
			new[] { "Welcome, {name}. Where are you bound?", "For {to}, Jarl.", "Then rest here first. The road will wait." },
			new[] { "Welcome, {name}. Make yourself at home.", "Thank you, Jarl. My knees thank you too." }
		};

		/// <summary>
		/// Its lines in a village
		/// </summary>
		internal static readonly TravelerSpeech.LineSet VillageLines = new TravelerSpeech.LineSet
		{
			DayFirstGreetings = new string[0],
			NightFirstGreetings = new string[0],
			DayGreetings = new string[0],
			NightGreetings = new string[0],
			DayAnswers = DayAnswers,
			NightAnswers = NightAnswers,
			TravelerTalks = TravelerTalks,
			VillagerTalks = VillagerTalks,
			VisitingTalks = VisitingTalks,
			VisitedTalks = VisitedTalks,
			VisitingAnswers = VisitingAnswers,
			VisitedAnswers = VisitedAnswers,
			FarewellLines = FarewellLines
		};

		/// <summary>
		/// Its lines in a city, which it comes to by the road or sea, and spends the night in a tavern's chair
		/// </summary>
		internal static readonly TravelerSpeech.LineSet CityLines = new TravelerSpeech.LineSet
		{
			DayFirstGreetings = new string[0],
			NightFirstGreetings = new string[0],
			DayGreetings = new string[0],
			NightGreetings = new string[0],
			DayAnswers = new[]
			{
				"Came from {from}, {player}. My knees felt every step of it.",
				"Off to {to} next. Trading, mostly. And complaining.",
				"{village}'s walls are stone at the bottom, at least. That's a start.",
				"Someone here does nothing but bake bread all day. I could get used to that.",
				"I've never seen so many Vikings in one place, {player}. Or heard them.",
				"{home} is home, {player}, but your city's worth the walk."
			},
			NightAnswers = new[]
			{
				"A chair in a tavern, {player}, and mead within reach. My knees have never been happier.",
				"Off to {to} at first light. Well, second light.",
				"The watch walks the walls all night. Noisy boots, but I feel safe."
			},
			TravelerTalks = new[]
			{
				new[] { "Came here from {from}, {name}. On foot. On these knees.", "{from}? That's a long walk.", "Tell my knees." },
				new[] { "Your walls are almost Dvergr work, {name}.", "Almost?", "Almost." },
				new[] { "Your tavern's mead is the best I've had, {name}.", "Don't tell the Brewer. It'll go to their head." },
				new[] { "How many of you live here, {name}?", "More than I can count most days.", "And all of you shouting." },
				new[] { "Off to {to} next, {name}.", "Safe road, then.", "Safe road and a good ale at the end of it." }
			},
			VillagerTalks = new[]
			{
				new[] { "Welcome to {village}, {name}.", "Åtett! It's even bigger than they say." },
				new[] { "Where are you headed, {name}?", "{to}, if my knees hold out." },
				new[] { "What's it like in {home}, {name}?", "Home. Grim, mind you. You'd hate it.", "I believe you." },
				new[] { "Have you found somewhere to sit tonight, {name}?", "A tavern chair near the hearth. That'll do me." }
			},
			VisitingTalks = new[]
			{
				new[] { "Have you met {traveler}?", "The Dvergr? Came all the way from {from}." },
				new[] { "A Dvergr in the tavern tonight.", "Good. They'll bring news.", "And drink our mead." },
				new[] { "{traveler} says they're bound for {to}.", "A long way. Rather them than me." }
			},
			VisitedTalks = VisitedTalks,
			VisitingAnswers = VisitingAnswers,
			VisitedAnswers = new[]
			{
				"{traveler} left for {to}, {player}. Grumbled all the way out of the gate.",
				"{traveler} sat up all night in our tavern on the way to {to}, {player}."
			},
			FarewellLines = new[]
			{
				"Tettå, {village}! Thanks for the chair.",
				"Right, off to {to}. Keep those walls standing.",
				"Time I was on my way. {to} won't come to me."
			}
		};

		/// <summary>
		/// Picks its lines, in a village or a city
		/// </summary>
		/// <param name="city">Whether it's visiting a city</param>
		/// <param name="ashlands">Whether it's one of the Ashlands' Dvergr (see AshlandsDvergrSpeech) - what's said about
		/// it is the same either way</param>
		/// <returns>The lines</returns>
		internal static TravelerSpeech.LineSet Lines(bool city, bool ashlands)
		{
			if (ashlands)
			{
				return(city ? AshlandsDvergrSpeech.CityLines : AshlandsDvergrSpeech.VillageLines);
			}
			return(city ? CityLines : VillageLines);
		}

		/// <summary>
		/// Fills in the lines of the game's own talk that fit - in a village or a city
		/// </summary>
		/// <param name="lines">The lines</param>
		/// <param name="values">The values, by token (see TravelerSpeech.Values)</param>
		/// <returns>The lines that fit, filled in</returns>
		internal static List<string> FillAll(string[] lines, Dictionary<string, string> values)
		{
			return(TravelerSpeech.FittingLines(lines, values));
		}
	}
}
