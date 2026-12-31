using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a traveling viking says, apart from what a village's own vikings say - greeting players, answering them,
	/// talking with the village's vikings about its travels, trading its food and saying goodbye - and what the village's
	/// vikings say about it, to each other and to players, while it's there and for a while after (see Traveler)
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them. "{from}" is the village the
	/// traveler came from, "{to}" the one it goes to, "{fromfolk}" and "{tofolk}" a viking of each, "{home}" the biome it
	/// comes from, "{traveler}" its name, "{village}" the village it visits and "{player}" the player spoken to - a line
	/// with one of them that has nothing to fill it in is left out. "{name}" in a talk is the viking spoken to (see
	/// VikingSpeech.Address)
	/// </remarks>
	internal static class TravelerSpeech
	{
		/// <summary>
		/// The tokens a line is filled in at
		/// </summary>
		internal const string FromToken = "{from}";
		internal const string ToToken = "{to}";
		internal const string FromFolkToken = "{fromfolk}";
		internal const string ToFolkToken = "{tofolk}";
		internal const string HomeToken = "{home}";
		internal const string TravelerToken = "{traveler}";
		internal const string VillageToken = "{village}";
		internal const string PlayerToken = "{player}";

		/// <summary>
		/// How likely a talk two of the village's vikings have is about the traveler, and what a viking of the village says
		/// to a player talking to it
		/// </summary>
		internal const float VillageTalkChance = 0.4f;
		internal const float VillageAnswerChance = 0.3f;

		/// <summary>
		/// What a traveler says greeting a player it doesn't know yet, by day and at night
		/// </summary>
		internal static readonly string[] DayFirstGreetings =
		{
			"Hail, stranger! I'm only passing through.",
			"Well met! Don't mind me - I'm a traveler myself.",
			"Hail! A fellow wanderer, by the look of you.",
			"Hail, friend. I've come a long way to sit by {village}'s fire."
		};
		internal static readonly string[] NightFirstGreetings =
		{
			"Hail, stranger. Come sit by the fire - it's a long night.",
			"Who's there? Ah, another traveler. Sit, sit.",
			"Late to be wandering. I should know."
		};

		/// <summary>
		/// What a traveler says greeting a player it knows, by day and at night
		/// </summary>
		internal static readonly string[] DayGreetings =
		{
			"{player}! The road brings us together again.",
			"Hail, {player}! Still here, for now.",
			"Good to see you, {player}. Fair winds today."
		};
		internal static readonly string[] NightGreetings =
		{
			"Evening, {player}. Pull up a log.",
			"{player}! Come and warm yourself.",
			"A long night ahead, {player}. Sit with me a while."
		};

		/// <summary>
		/// What a traveler says when a player it knows talks to it, by day and at night
		/// </summary>
		internal static readonly string[] DayAnswers =
		{
			"I came from {from}, {player}. A long way, and wet most of it.",
			"I'm bound for {to} next, if the winds are kind.",
			"Ever been to {from}, {player}? Fine mead, finer folk.",
			"{fromfolk} in {from} sends greetings to anyone who'll listen.",
			"I promised {tofolk} I'd reach {to} before the next full moon.",
			"I'm from {home}, {player}. This land is gentle by comparison.",
			"The sea's been my road for weeks now, {player}.",
			"Nothing like a fair wind and a full sail, {player}.",
			"The sea between here and {from} nearly had me twice.",
			"I've seen serpents off the coast as long as a longship.",
			"The folk of {village} keep a good fire. I'll tell them so in {to}.",
			"Every harbor has its story, {player}. {from}'s was a good one."
		};
		internal static readonly string[] NightAnswers =
		{
			"No bed for a traveler, {player}. I'll sit by this fire till morning.",
			"I'll be on my way to {to} at first light.",
			"Do you know the stars, {player}? They brought me here from {from}.",
			"Quiet nights like this are rare at sea, {player}.",
			"A warm fire and a long night. I've had far worse."
		};

		/// <summary>
		/// The talks a traveler starts with one of the village's vikings, a line each in turn, the traveler first
		/// </summary>
		internal static readonly string[][] TravelerTalks =
		{
			new[] { "I came here from {from}, {name}.", "{from}? That's a long way.", "Long, and most of it by sea." },
			new[] { "Ever sailed out past the last island, {name}?", "Can't say I have.", "Don't. The sea goes on forever out there." },
			new[] { "I met {fromfolk} back in {from}.", "Is that so? I've never been that far." },
			new[] { "Where I come from, in {home}, this would be a warm day.", "Then I'm glad I don't live there." },
			new[] { "I'm bound for {to} next.", "Safe winds, then.", "And a dry boat, I hope." },
			new[] { "Your fire's a good one, {name}.", "We keep it well. Stay as long as you like.", "Just the night. The road calls." },
			new[] { "They say {tofolk} in {to} brews the best mead around.", "Bring some back this way, would you?" },
			new[] { "Have you seen the serpents at sea, {name}?", "Only from the shore.", "Keep it that way." },
			new[] { "Three days without sight of land, {name}.", "What did you eat?", "Fish. Then more fish." }
		};

		/// <summary>
		/// The talks one of the village's vikings starts with a traveler, a line each in turn, the village's viking first
		/// </summary>
		internal static readonly string[][] VillagerTalks =
		{
			new[] { "Where are you headed, {name}?", "To {to}, if the winds allow." },
			new[] { "What's it like in {home}, {name}?", "Harsh. You'd hate it.", "I believe you." },
			new[] { "How was the sailing from {from}, {name}?", "Rough. I was bailing water half the way." },
			new[] { "Any news from {from}, {name}?", "{fromfolk} sends greetings to all who'll hear them." },
			new[] { "You're welcome by our fire, {name}.", "Thank you. A warm fire is worth a lot on the road." },
			new[] { "Do you ever stay anywhere long, {name}?", "Not since I first saw the open sea." }
		};

		/// <summary>
		/// The talks two of the village's vikings have about the traveler while it's there, and once it has left
		/// </summary>
		internal static readonly string[][] VisitingTalks =
		{
			new[] { "Have you met {traveler}?", "The traveler? Came all the way from {from}." },
			new[] { "That armor of {traveler}'s is from {home}.", "Then they've seen worse than anything around here." },
			new[] { "{traveler} says they're bound for {to}.", "A long way. Rather them than me." },
			new[] { "A traveler by our fire tonight.", "Good. They'll bring news.", "And eat our food." },
			new[] { "Did you hear {traveler}'s tales of the sea?", "Serpents and storms. I'll stay ashore." }
		};
		internal static readonly string[][] VisitedTalks =
		{
			new[] { "I wonder if {traveler} made it to {to}.", "With that boat? Surely." },
			new[] { "It's been quiet since {traveler} left.", "I miss the stories." },
			new[] { "{traveler} left us some good food.", "Food from {home}! Fancy." }
		};

		/// <summary>
		/// What one of the village's vikings says to a player talking to it about the traveler while it's there, and once
		/// it has left
		/// </summary>
		internal static readonly string[] VisitingAnswers =
		{
			"We have a guest, {player} - {traveler}, from {from}.",
			"{traveler} is passing through on the way to {to}.",
			"Have you met {traveler}, {player}? They've come all the way from {home}."
		};
		internal static readonly string[] VisitedAnswers =
		{
			"{traveler} left for {to}, {player}. Good company while it lasted.",
			"We still talk of {traveler}'s tales of the sea, {player}."
		};

		/// <summary>
		/// What a traveler says as it trades its food at a village chest, and as it sets off
		/// </summary>
		internal static readonly string[] TradeLines =
		{
			"A little of yours for a little of mine. Fair trade.",
			"I'll leave you some food from {home}. Fair's fair.",
			"A bite for the road - and something better in its place."
		};
		internal static readonly string[] FarewellLines =
		{
			"Thank you for the fire. On to {to}!",
			"Farewell, {village}! Fair winds to you all.",
			"Time I was on my way. {to} won't wait.",
			"Safe travels to me, and safe homes to you."
		};

		/// <summary>
		/// The lines a traveler says and is talked about with - in a village, in a city it came to by the road or sea, and
		/// in a city it came to through the portal hub, from the village on the portal's other side, its {from}
		/// </summary>
		internal class LineSet
		{
			public string[] DayFirstGreetings;
			public string[] NightFirstGreetings;
			public string[] DayGreetings;
			public string[] NightGreetings;
			public string[] DayAnswers;
			public string[] NightAnswers;
			public string[][] TravelerTalks;
			public string[][] VillagerTalks;
			public string[][] VisitingTalks;
			public string[][] VisitedTalks;
			public string[] VisitingAnswers;
			public string[] VisitedAnswers;
			public string[] FarewellLines;
		}

		/// <summary>
		/// A village's traveler's lines
		/// </summary>
		internal static readonly LineSet VillageLines = new LineSet
		{
			DayFirstGreetings = DayFirstGreetings,
			NightFirstGreetings = NightFirstGreetings,
			DayGreetings = DayGreetings,
			NightGreetings = NightGreetings,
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
		/// A city's guests' lines at night, in the tavern and its beds, whichever way they came
		/// </summary>
		private static readonly string[] CityNightFirstGreetings =
		{
			"Hail, stranger. There's room by the tavern's hearth.",
			"Who's there? Ah, another traveler. Is there a bed left upstairs?",
			"Late to be wandering, even inside these walls."
		};
		private static readonly string[] CityNightGreetings =
		{
			"Evening, {player}. The mead's good here.",
			"{player}! Come and sit - the tavern's warm.",
			"{player}! I've a bed upstairs tonight. Real luxury."
		};

		/// <summary>
		/// The lines of a traveler that came to a city by the road or sea
		/// </summary>
		internal static readonly LineSet CityRoadLines = new LineSet
		{
			DayFirstGreetings = new[]
			{
				"Hail, stranger! I'm only passing through {village}.",
				"Well met! Don't mind me - I'm a traveler myself.",
				"Hail! I've heard of {village}'s walls for years. They're bigger than the tales.",
				"Hail, friend. A city in the Plains - I had to see it for myself."
			},
			NightFirstGreetings = CityNightFirstGreetings,
			DayGreetings = new[]
			{
				"{player}! The road brings us together again.",
				"Hail, {player}! I've been round every shop in {village} this morning.",
				"Good to see you, {player}. Fair winds today."
			},
			NightGreetings = CityNightGreetings,
			DayAnswers = new[]
			{
				"I came from {from}, {player}. A long way, and wet most of it.",
				"I'm bound for {to} next, if the winds are kind.",
				"I'm from {home}, {player}. This land is gentle by comparison.",
				"{fromfolk} in {from} won't believe me when I tell them about {village}.",
				"I've never seen so many Vikings in one place, {player}.",
				"Someone here does nothing but bake bread all day. Imagine that.",
				"The walls, the moat, the gates - {village} could hold off anything.",
				"I'll tell them in {to} that {village} keeps a fine tavern."
			},
			NightAnswers = new[]
			{
				"A bed in a tavern, {player}! No sitting by a fire till morning this time.",
				"I'll be on my way to {to} at first light.",
				"The watch walks the walls all night. I've never slept so soundly.",
				"Good mead, a warm hall and a bed. {village} spoils its guests."
			},
			TravelerTalks = new[]
			{
				new[] { "I came here from {from}, {name}.", "{from}? That's a long way.", "Long, and most of it by sea." },
				new[] { "I've never seen walls like yours, {name}.", "They keep us safe.", "I believe it." },
				new[] { "Your tavern's mead is the best I've had, {name}.", "Don't tell the Brewer. It'll go to their head." },
				new[] { "How many of you live here, {name}?", "More than I can count most days." },
				new[] { "I'm bound for {to} next.", "Safe winds, then.", "And a dry boat, I hope." },
				new[] { "Where I come from, in {home}, we'd give a lot for a moat like yours.", "It's kept a few raids out." }
			},
			VillagerTalks = new[]
			{
				new[] { "Welcome to {village}, {name}.", "Thank you. It's even bigger than they say." },
				new[] { "Where are you headed, {name}?", "To {to}, if the winds allow." },
				new[] { "What's it like in {home}, {name}?", "Harsh. You'd hate it.", "I believe you." },
				new[] { "Have you found a bed for tonight, {name}?", "Upstairs at the tavern, I hope." },
				new[] { "Any news from {from}, {name}?", "{fromfolk} sends greetings to all who'll hear them." }
			},
			VisitingTalks = new[]
			{
				new[] { "Have you met {traveler}?", "The traveler? Came all the way from {from}." },
				new[] { "That armor of {traveler}'s is from {home}.", "Then they've seen worse than anything around here." },
				new[] { "{traveler} says they're bound for {to}.", "A long way. Rather them than me." },
				new[] { "A traveler in the tavern tonight.", "Good. They'll bring news.", "And drink our mead." }
			},
			VisitedTalks = VisitedTalks,
			VisitingAnswers = VisitingAnswers,
			VisitedAnswers = new[]
			{
				"{traveler} left for {to}, {player}. Good company while it lasted.",
				"{traveler} slept in our tavern on the way to {to}, {player}."
			},
			FarewellLines = new[]
			{
				"Thank you for the bed. On to {to}!",
				"Farewell, {village}! Keep those walls standing.",
				"Time I was on my way. {to} won't wait.",
				"Safe travels to me, and safe homes to you."
			}
		};

		/// <summary>
		/// The lines of a traveler that came to a city through its portal hub, from the village on the portal's other side
		/// </summary>
		internal static readonly LineSet CityPortalLines = new LineSet
		{
			DayFirstGreetings = new[]
			{
				"Hail, stranger! I just came through the portal from {from}.",
				"Well met! First time in {village}? Mine too.",
				"Hail! Everyone in {from} talks about {village}, so I came to see it.",
				"Hail, stranger! I've only just come through the portal."
			},
			NightFirstGreetings = CityNightFirstGreetings,
			DayGreetings = new[]
			{
				"{player}! Fancy meeting you here, so far from {from}.",
				"Hail, {player}! One step through the portal, and here I am.",
				"Good to see you, {player}."
			},
			NightGreetings = CityNightGreetings,
			DayAnswers = new[]
			{
				"I came through the portal from {from}, {player}. One step, and a whole city!",
				"{fromfolk} back in {from} told me I had to see {village} for myself.",
				"In {from} we have one fire and a few houses. Here you have a whole street of shops!",
				"I'll have stories for {fromfolk} when I get back to {from}.",
				"The portal's a strange way to travel, {player}. My stomach's still in {from}.",
				"Have you been to {from}, {player}? It's just through that portal.",
				"So many Vikings, {player}! I've already forgotten half their names.",
				"A portal's a strange way to travel. My stomach hasn't caught up yet."
			},
			NightAnswers = new[]
			{
				"A bed in a tavern, {player}! No sitting by a fire till morning tonight.",
				"I'll go home through the portal in the morning.",
				"Good mead, a warm hall and a bed. {from} will be jealous."
			},
			TravelerTalks = new[]
			{
				new[] { "I came through the portal from {from}, {name}.", "From {from}? How are things there?", "Quiet. Nothing like here." },
				new[] { "Do you ever go through to {from}, {name}?", "Not often. There's always work here.", "You should. The folk would love to meet you." },
				new[] { "{fromfolk} sends greetings from {from}, {name}.", "Send mine back, would you?" },
				new[] { "How many of you live here, {name}?", "More than I can count most days." },
				new[] { "Your tavern's mead is the best I've had, {name}.", "Don't tell the Brewer. It'll go to their head." }
			},
			VillagerTalks = new[]
			{
				new[] { "Welcome to {village}, {name}. You came through from {from}?", "I did. It's like stepping into another world." },
				new[] { "How is {from} doing, {name}?", "Well enough. We could use a Smith like yours." },
				new[] { "Have you found a bed for tonight, {name}?", "Upstairs at the tavern, I hope." },
				new[] { "What brings you through the portal, {name}?", "Curiosity. Everyone in {from} talks about {village}." }
			},
			VisitingTalks = new[]
			{
				new[] { "Have you met {traveler}?", "The one from {from}? Came through the portal to see us." },
				new[] { "{traveler} came through from {from} to see the city.", "Can't blame them. There's nothing like it over there." },
				new[] { "A guest from {from} in the tavern tonight.", "Good. They'll bring news from the other side." }
			},
			VisitedTalks = new[]
			{
				new[] { "I wonder how {traveler} is getting on back in {from}.", "Telling everyone about us, I hope." }
			},
			VisitingAnswers = new[]
			{
				"We have a guest from {from}, {player} - {traveler}, through the portal.",
				"{traveler} came through the portal to see the city, {player}."
			},
			VisitedAnswers = new[]
			{
				"{traveler} went home through the portal to {from}, {player}."
			},
			FarewellLines = new[]
			{
				"Thank you for the bed. Home to {from}!",
				"Farewell, {village}! I'll be back through that portal someday.",
				"Time I went home. {fromfolk} will want to hear all about it.",
				"Thank you for the bed, and the mead."
			}
		};

		/// <summary>
		/// The lines of a traveler that came to a village through its portal for the day, from the village or city of a
		/// harder biome on the portal's other side (see PortalTravelerEvent)
		/// </summary>
		internal static readonly LineSet VillagePortalLines = new LineSet
		{
			DayFirstGreetings = new[]
			{
				"Hail, stranger! I'm only here for the day, from {from}.",
				"Well met! I came through the portal this morning.",
				"Hail, friend. It's so quiet on this side of the portal!"
			},
			NightFirstGreetings = new[]
			{
				"Hail, stranger. I should be getting back through that portal.",
				"Who's there? I'm only a guest, and on my way home."
			},
			DayGreetings = new[]
			{
				"{player}! Come to enjoy the quiet too?",
				"Hail, {player}! I'm here until evening.",
				"Good to see you, {player}. A fine day on this side."
			},
			NightGreetings = new[]
			{
				"Evening, {player}. I'm heading home soon.",
				"{player}! You nearly missed me."
			},
			DayAnswers = new[]
			{
				"I came through the portal from {from}, {player}. I'll be home by nightfall.",
				"I'm from {home}, {player}. A day here is a proper rest.",
				"{fromfolk} back in {from} wanted to come too. Someone had to stay and work.",
				"Nothing has tried to eat me all day, {player}. I could get used to that.",
				"One step through a portal, and the world is a kinder place.",
				"I promised {fromfolk} I'd bring something tasty back to {from}.",
				"If you go through to {from}, {player}, wear your best armor."
			},
			NightAnswers = new[]
			{
				"I've stayed longer than I meant to, {player}. The portal's waiting.",
				"They'll be looking for me in {from} soon.",
				"It's late. I should be home by now."
			},
			TravelerTalks = new[]
			{
				new[] { "I came through from {from} this morning, {name}.", "How are things over there?", "Louder than here. Everything is louder than here." },
				new[] { "You don't know how good you have it, {name}.", "We have our troubles too.", "I'd trade you mine for a day." },
				new[] { "{fromfolk} sends greetings from {from}, {name}.", "Take ours back with you." },
				new[] { "Have you ever gone through to {from}, {name}?", "No, and I'm in no hurry to.", "I live there, and I feel the same." },
				new[] { "In {home}, I sleep with one eye open.", "Sit down, then. We'll keep watch for you." }
			},
			VillagerTalks = new[]
			{
				new[] { "Welcome to {village}, {name}. How was the portal?", "Quick. I'd be a fool not to come." },
				new[] { "Are you staying the night, {name}?", "No, I'll be home by nightfall." },
				new[] { "What's it like in {home}, {name}?", "Ask me something nicer. I'm resting today." },
				new[] { "How is everyone in {from}, {name}?", "Well enough. They'd love a day here too." }
			},
			VisitingTalks = new[]
			{
				new[] { "Have you met {traveler}?", "The one from {from}? They came through the portal this morning." },
				new[] { "{traveler} is here for the day.", "Let them rest. They've earned it, living in {home}." },
				new[] { "We have a guest from {from}.", "Good. I like hearing how the other side is doing." }
			},
			VisitedTalks = new[]
			{
				new[] { "{traveler} went home to {from}.", "Another will be along in a few days." },
				new[] { "{traveler} didn't want to leave.", "Would you, with {home} waiting?" }
			},
			VisitingAnswers = new[]
			{
				"{traveler} is here from {from} for the day, {player}. They came through the portal.",
				"We have a guest from {home}, {player}. Go and say hello to {traveler}."
			},
			VisitedAnswers = new[]
			{
				"{traveler} went home through the portal to {from}, {player}.",
				"You missed {traveler}, {player}. They only stayed for the day."
			},
			FarewellLines = new[]
			{
				"Thank you for the day. Home to {from}!",
				"Farewell, {village}! I'll miss the quiet.",
				"It's getting late. Time I went home.",
				"{fromfolk} will want to hear all about it. Farewell!"
			}
		};

		/// <summary>
		/// The talks a city's Jarl welcomes a traveler with, the Jarl first - one that came by the road or sea, and one
		/// that came through the portal hub
		/// </summary>
		internal static readonly string[][] JarlRoadWelcomes =
		{
			new[] { "Welcome to {village}, {name}. I'm the Jarl here.", "An honor. I've heard much of {village}.", "Then stay the night and see it for yourself." },
			new[] { "A traveler from {home}! Welcome, {name}.", "Thank you, Jarl. Your city is a marvel.", "Eat well. Our tavern has a bed for you." },
			new[] { "Welcome, {name}. Where are you bound?", "For {to}, Jarl.", "Then rest here first. The road will wait." },
			new[] { "Hail, {name}! Any news from {from}?", "Nothing that would trouble a city like this.", "Good. Welcome all the same." },
			new[] { "Welcome, {name}. Make yourself at home.", "Thank you, Jarl." }
		};
		internal static readonly string[][] JarlPortalWelcomes =
		{
			new[] { "Welcome through the portal, {name}. I'm the Jarl here.", "Thank you. {from} sends its greetings.", "Send ours back when you go home." },
			new[] { "A guest from {from}! Welcome to {village}, {name}.", "It's even grander than they said, Jarl." },
			new[] { "Welcome, {name}. How is {from} faring?", "Well enough, Jarl. We'll never have walls like these, though.", "With us so near, you won't need them." },
			new[] { "Welcome, {name}. Make yourself at home.", "Thank you, Jarl." }
		};

		/// <summary>
		/// Picks the talks a city's Jarl welcomes a viking traveler with
		/// </summary>
		/// <param name="portal">Whether it came through the city's portal hub</param>
		/// <param name="origin">The biome it comes from, by its index in VikingGear's tables, or -1</param>
		/// <returns>The talks</returns>
		internal static string[][] JarlWelcomes(bool portal, int origin)
		{
			if (portal)
			{
				return(JarlPortalWelcomes);
			}
			return(DeepNorthTravelerSpeech.From(origin) ? DeepNorthTravelerSpeech.JarlWelcomes : JarlRoadWelcomes);
		}

		/// <summary>
		/// Picks what a viking traveler says as it trades its food at a village chest
		/// </summary>
		/// <param name="origin">The biome it comes from, by its index in VikingGear's tables, or -1</param>
		/// <returns>The lines</returns>
		internal static string[] Trades(int origin)
		{
			return(DeepNorthTravelerSpeech.From(origin) ? DeepNorthTravelerSpeech.TradeLines : TradeLines);
		}

		/// <summary>
		/// Picks the lines a viking traveler says and is talked about with - one from the Deep North has more (see
		/// DeepNorthTravelerSpeech), unless it came through a portal
		/// </summary>
		/// <param name="city">Whether it's visiting a city</param>
		/// <param name="portal">Whether it came through the city's portal hub or the village's portal</param>
		/// <param name="origin">The biome it comes from, by its index in VikingGear's tables, or -1</param>
		/// <returns>The lines</returns>
		internal static LineSet Lines(bool city, bool portal, int origin)
		{
			if (portal)
			{
				return(city ? CityPortalLines : VillagePortalLines);
			}
			if (DeepNorthTravelerSpeech.From(origin))
			{
				return(city ? DeepNorthTravelerSpeech.CityLines : DeepNorthTravelerSpeech.VillageLines);
			}
			return(city ? CityRoadLines : VillageLines);
		}

		/// <summary>
		/// Picks the lines a traveler says and is talked about with - a viking's (see Lines), or a Dvergr's (see
		/// DvergrTravelerSpeech), which comes by the road whatever it visits, by the land it's from
		/// </summary>
		/// <param name="city">Whether it's visiting a city</param>
		/// <param name="portal">Whether it came through the city's portal hub</param>
		/// <param name="origin">The biome it comes from, by its index in VikingGear's tables, or -1</param>
		/// <param name="dvergr">Whether it's one of the game's Dvergr</param>
		/// <returns>The lines</returns>
		internal static LineSet Lines(bool city, bool portal, int origin, bool dvergr)
		{
			return(dvergr ? DvergrTravelerSpeech.Lines(city, PCDvergr.HomeOf(origin)) : Lines(city, portal, origin));
		}

		/// <summary>
		/// The tokens a line can have, for finding those it holds
		/// </summary>
		private static readonly Regex Tokens = new Regex("\\{(?:from|to|fromfolk|tofolk|home|traveler|village|player)\\}");

		/// <summary>
		/// Gathers what a traveler's lines are filled in with
		/// </summary>
		/// <param name="player">The player's name, or ""</param>
		/// <param name="village">The village's name, or ""</param>
		/// <param name="from">The village the traveler came from, or ""</param>
		/// <param name="to">The village it goes to, or ""</param>
		/// <param name="fromFolk">A viking of the village it came from, or ""</param>
		/// <param name="toFolk">A viking of the village it goes to, or ""</param>
		/// <param name="home">The biome it comes from, as a viking says it, or ""</param>
		/// <param name="traveler">Its name, or ""</param>
		/// <returns>The values, by token</returns>
		internal static Dictionary<string, string> Values(string player, string village, string from, string to, string fromFolk, string toFolk, string home, string traveler)
		{
			return(new Dictionary<string, string>
			{
				{ PlayerToken, player ?? "" },
				{ VillageToken, village ?? "" },
				{ FromToken, from ?? "" },
				{ ToToken, to ?? "" },
				{ FromFolkToken, fromFolk ?? "" },
				{ ToFolkToken, toFolk ?? "" },
				{ HomeToken, home ?? "" },
				{ TravelerToken, traveler ?? "" }
			});
		}

		/// <summary>
		/// Checks whether every token a line holds has something to fill it in
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="values">The values, by token</param>
		/// <returns>True when it does</returns>
		internal static bool Fits(string line, Dictionary<string, string> values)
		{
			foreach (Match token in Tokens.Matches(line))
			{
				if (!values.TryGetValue(token.Value, out string value) || value.Length == 0)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Fills in a line's tokens in one pass, so a name that reads like a token is said as it was given, with a capital
		/// where a value starts a sentence, as "the Mistlands" does in "{home} is home"
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="values">The values, by token</param>
		/// <returns>The line</returns>
		internal static string Fill(string line, Dictionary<string, string> values)
		{
			return(Tokens.Replace(line, (Match token) => (values.TryGetValue(token.Value, out string value) ? Capitalized(value, line, token.Index) : token.Value)));
		}

		/// <summary>
		/// Gives a token's value with a capital when it starts a sentence in its line
		/// </summary>
		/// <param name="value">The value</param>
		/// <param name="line">The line, before it's filled in</param>
		/// <param name="at">Where the token starts in the line</param>
		/// <returns>The value</returns>
		internal static string Capitalized(string value, string line, int at)
		{
			return((value.Length > 0 && VikingSpeech.StartsSentence(line, at)) ? char.ToUpperInvariant(value[0]) + value.Substring(1) : value);
		}

		/// <summary>
		/// Picks one of the lines that fit at random and fills it in
		/// </summary>
		/// <param name="lines">The lines</param>
		/// <param name="values">The values, by token</param>
		/// <returns>The line, or null when none fits</returns>
		internal static string Pick(string[] lines, Dictionary<string, string> values)
		{
			List<string> fitting = FittingLines(lines, values);
			return((fitting.Count > 0) ? LineMemory.Choose(fitting) : null);
		}

		/// <summary>
		/// Lists the lines that fit, filled in
		/// </summary>
		/// <param name="lines">The lines</param>
		/// <param name="values">The values, by token</param>
		/// <returns>The lines that fit</returns>
		internal static List<string> FittingLines(string[] lines, Dictionary<string, string> values)
		{
			List<string> fitting = new List<string>(RemovedLines.All.Kept(lines)).FindAll((string line) => Fits(line, values));
			return(fitting.ConvertAll((string line) => Fill(line, values)));
		}

		/// <summary>
		/// Lists the talks every line of which fits, filled in
		/// </summary>
		/// <param name="talks">The talks</param>
		/// <param name="values">The values, by token</param>
		/// <returns>The talks that fit</returns>
		internal static List<string[]> Fitting(string[][] talks, Dictionary<string, string> values)
		{
			List<string[]> fitting = new List<string[]>();
			foreach (string[] talk in RemovedLines.All.Kept(talks))
			{
				if (System.Array.TrueForAll(talk, (string line) => Fits(line, values)))
				{
					fitting.Add(System.Array.ConvertAll(talk, (string line) => Fill(line, values)));
				}
			}
			return(fitting);
		}

		/// <summary>
		/// Picks one of the talks that fit at random, filled in
		/// </summary>
		/// <param name="talks">The talks</param>
		/// <param name="values">The values, by token</param>
		/// <returns>The talk, or null when none fits</returns>
		internal static string[] PickTalk(string[][] talks, Dictionary<string, string> values)
		{
			List<string[]> fitting = Fitting(talks, values);
			return((fitting.Count > 0) ? LineMemory.Choose(fitting, VikingSpeech.FirstLine) : null);
		}

		/// <summary>
		/// Picks a traveler's greeting for a player - by name for one it knows, and as a stranger otherwise, giving its own
		/// name (see VikingSpeech.Introduce)
		/// </summary>
		/// <param name="lines">The traveler's lines (see Lines)</param>
		/// <param name="night">Whether it's night</param>
		/// <param name="known">Whether it knows the player</param>
		/// <param name="self">Its own name, or ""</param>
		/// <param name="values">The values, by token</param>
		/// <returns>The line</returns>
		internal static string Greeting(LineSet lines, bool night, bool known, string self, Dictionary<string, string> values)
		{
			if (known)
			{
				return(Pick(night ? lines.NightGreetings : lines.DayGreetings, values) ?? "");
			}
			return(VikingSpeech.Introduce(Pick(night ? lines.NightFirstGreetings : lines.DayFirstGreetings, values) ?? "", self));
		}
	}
}
