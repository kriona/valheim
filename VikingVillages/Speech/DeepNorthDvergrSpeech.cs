using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What the Dvergr of the Deep North say in place of the other Dvergr's lines - the Brownbeards, calm and kind, who keep
	/// their word and shrug off the cold. A set of lines or talks with none here falls back to the Ashlands' (see
	/// AshlandsDvergrSpeech), so they can be written a set at a time
	/// </summary>
	/// <remarks>
	/// What PC and NPC Dvergr say as villagers goes in the North lines of VillageDvergrSpeech instead. Every line here is
	/// listed in the mod's DIALOG.md, which changes along with them. Each list is filled in with the same tokens as the one
	/// it takes the place of
	/// </remarks>
	internal static class DeepNorthDvergrSpeech
	{
		/// <summary>
		/// What a traveler says as it trades its food at a village chest
		/// </summary>
		internal static readonly string[] TravelerTrades =
		{
			"You take the bigger share. I've eaten.",
			"Food from {home}. It's been cold since the day it was made.",
			"A fair swap, I think. If it isn't, tell me, and I'll come back."
		};

		/// <summary>
		/// What a traveler muses about by day when a player talks to it, in a village and in a city, and how it greets one it
		/// has never met
		/// </summary>
		internal static readonly string[] TravelerIdleTalk =
		{
			"Something around here creaks. I'll see to it before I go.",
			"No stomping anywhere. What a good place to live.",
			"I wonder who's minding my fire at home. Someone will be.",
			"Smoke from every chimney. Good. Nobody's cold.",
			"{to} next. I hope they like company."
		};
		internal static readonly string[] TravelerCityIdleTalk =
		{
			"All these people, and I haven't seen one of them eating alone.",
			"Someone's singing two streets over. Badly. It's lovely.",
			"I've been offered four suppers today. I said yes to them all.",
			"Smoke, bread and wet boots. It smells like home here.",
			"{to} next. I hope they like company."
		};
		internal static readonly string[] TravelerGreets =
		{
			"Well met, friend. Is anyone waiting up for you?",
			"Hello, stranger. There's room beside me.",
			"Good day from the far north!"
		};

		/// <summary>
		/// What one calls up to the guards, shut out of a city at night
		/// </summary>
		internal static readonly string[] GateCalls =
		{
			"Hello, up there! No hurry! I've waited out worse!",
			"Only a Brownbeard down here! No jotnar behind me!",
			"Friend below! Open when you can, and keep warm up there!",
			"If you need a hand with that gate, just say so!"
		};

		/// <summary>
		/// The talks a city's Jarl welcomes a traveler with, the Jarl first
		/// </summary>
		internal static readonly string[][] JarlWelcomes =
		{
			new[] { "You're a long way from {home}, {name}. I'm the Jarl of {village}.", "Then I've come to the right door, Jarl. Thank you for opening it.", "It's open to any friend." },
			new[] { "A Brownbeard! We don't see many of you, {name}.", "We don't like to leave a fire alone, Jarl.", "Then share ours tonight." },
			new[] { "Is there anything you need, {name}?", "Only a way to be useful, Jarl.", "You're our guest. Sit down." }
		};

		/// <summary>
		/// A traveler's lines in a village, and what the village says about it, who grumbles at nothing
		/// </summary>
		internal static readonly TravelerSpeech.LineSet VillageLines = new TravelerSpeech.LineSet
		{
			DayFirstGreetings = new string[0],
			NightFirstGreetings = new string[0],
			DayGreetings = new string[0],
			NightGreetings = new string[0],
			DayAnswers = new[]
			{
				"I gave {tofolk} my word I'd come to {to}, {player}. So I will.",
				"I came by way of {from}, {player}. I split their firewood before I left. It seemed right.",
				"{fromfolk} in {from} lent me a blanket. I'll walk it back when I'm done.",
				"I like {village}, {player}. People look up when you pass.",
				"Brownbeards don't travel much. But somebody has to check on the rest of you.",
				"It's mild here, {player}. I've undone my collar.",
				"They say {home} is empty, {player}. It isn't. It's only quiet.",
				"If you're ever lost in {home}, {player}, look for smoke. Whoever it is will let you in."
			},
			NightAnswers = new[]
			{
				"I'll sit up with the fire, {player}. It shouldn't be left alone.",
				"I go on to {to} in the morning. I'll put a log on before I leave.",
				"No green lights tonight. That's all right. The stars are doing their best.",
				"You sleep, {player}. I'm used to sitting up."
			},
			TravelerTalks = new[]
			{
				new[] { "You dropped a mitten, {name}.", "That was yesterday.", "I know. I've mended it." },
				new[] { "Who's the eldest here, {name}?", "Why do you ask?", "They should have the seat by the fire." },
				new[] { "{fromfolk} in {from} says hello, {name}.", "We've never met.", "Then it's a good start." },
				new[] { "Is this a cold day for you, {name}?", "Freezing.", "Ah. I was about to say how warm it was." },
				new[] { "I'm going on to {to}, {name}. Can I carry anything for you?", "You've enough to carry.", "That's not what I asked." },
				new[] { "What do you do when a jotunn comes by, {name}?", "We don't get jotnar here.", "Then how do you know when to go to bed?" }
			},
			VillagerTalks = new[]
			{
				new[] { "Aren't you cold, {name}?", "I took my gloves off for this." },
				new[] { "What's {home} like, {name}?", "White. Quiet. Kinder than it looks." },
				new[] { "Was it a hard road from {from}, {name}?", "Hard roads have jotnar on them. This one had a puddle." },
				new[] { "Can I get you anything, {name}?", "Sit down with me. That's what I'd like." },
				new[] { "Is it true some of your kin are locked up in the north, {name}?", "In Mörkhalla. We keep their beds made." }
			},
			VisitingTalks = new[]
			{
				new[] { "Have you met {traveler}, the Dvergr?", "Met them? They carried in my firewood.", "Mine too." },
				new[] { "A Brownbeard by our fire tonight.", "I thought all Dvergr grumbled.", "Not this one. It's unsettling." },
				new[] { "{traveler} came all the way from {home}.", "And then asked if I was warm enough." },
				new[] { "{traveler} says they're bound for {to}.", "Then they're in luck over there." }
			},
			VisitedTalks = new[]
			{
				new[] { "I wonder if {traveler} made it to {to}.", "They gave their word, didn't they?" },
				new[] { "{traveler} mended my stool before they left.", "Did you ask them to?", "I didn't know it was broken." },
				new[] { "It's been colder since {traveler} left.", "It's the same weather.", "You know what I mean." }
			},
			VisitingAnswers = new[]
			{
				"We have a Brownbeard with us, {player} - {traveler}, all the way from {home}.",
				"{traveler} is passing through on the way to {to}, {player}. Don't lift anything heavy near them, or they'll take it off you."
			},
			VisitedAnswers = new[]
			{
				"{traveler} left for {to}, {player}. Stacked our firewood on the way out.",
				"We had a Brownbeard by our fire, {player}. They said they'd be back, so they will."
			},
			FarewellLines = new[]
			{
				"Thank you for the fire, {village}. You'll always have a place at ours.",
				"{to} is waiting, and I said I'd come.",
				"Be good to one another. I'll ask, next time."
			}
		};

		/// <summary>
		/// A traveler's lines in a city, and what the city says about it
		/// </summary>
		internal static readonly TravelerSpeech.LineSet CityLines = new TravelerSpeech.LineSet
		{
			DayFirstGreetings = new string[0],
			NightFirstGreetings = new string[0],
			DayGreetings = new string[0],
			NightGreetings = new string[0],
			DayAnswers = new[]
			{
				"I carried a basket for someone this morning. Now I know nine people.",
				"I'm going on to {to}, once I've had a cup with everyone I promised. It may take a while.",
				"Walls this thick in {home} are mostly snow, {player}. These won't melt.",
				"{village} is loud, {player}. It's a happy sort of loud, though.",
				"I told {fromfolk} in {from} I'd remember every street here for them. I'm on the sixth."
			},
			NightAnswers = new[]
			{
				"They gave me the chair by the hearth, {player}. I've moved it back twice.",
				"There's always one more seat in this tavern. I like that in a place.",
				"I leave for {to} in the morning. Tonight, I'll see that everyone gets home."
			},
			TravelerTalks = new[]
			{
				new[] { "Does everyone here know each other, {name}?", "Not everyone.", "Then I'll introduce them." },
				new[] { "Whose roof needs clearing of snow, {name}?", "Nobody's.", "Then I don't know what to do with my morning." },
				new[] { "I'm off to {to} tomorrow, {name}.", "So soon?", "I gave my word. I'll be back, though. That's my word too." },
				new[] { "Someone gave me a honey cake, {name}.", "Was it good?", "I couldn't say. I gave it to someone who looked hungry." }
			},
			VillagerTalks = new[]
			{
				new[] { "Have you seen much of {village}, {name}?", "Not the buildings. The people, though." },
				new[] { "We can find you a blanket for tonight, {name}.", "Give it to someone who'll use it. But thank you." },
				new[] { "What should I know about Brownbeards, {name}?", "If we say we're coming, leave the door open." }
			},
			VisitingTalks = new[]
			{
				new[] { "Have you met {traveler}?", "The Dvergr from the north? They know the whole street by name already." },
				new[] { "A Brownbeard in the tavern tonight.", "Good. Someone will see us all home." },
				new[] { "{traveler} says they're bound for {to}.", "Couldn't we keep them?" }
			},
			VisitedTalks = VillageLines.VisitedTalks,
			VisitingAnswers = VillageLines.VisitingAnswers,
			VisitedAnswers = new[]
			{
				"{traveler} went on to {to}, {player}. It took them an hour to say goodbye to everyone.",
				"{traveler} sat up in our tavern all night, {player}, and saw every last one of us home."
			},
			FarewellLines = new[]
			{
				"Farewell, {village}. I've left the chair as I found it.",
				"On to {to}. Look in on each other while I'm gone.",
				"Keep warm, all of you."
			}
		};

		/// <summary>
		/// The Deep North's lines, by the Mistlands' lines they take the place of
		/// </summary>
		internal static readonly Dictionary<string[], string[]> Lines = new Dictionary<string[], string[]>
		{
			{ EnvoySpeech.DvergrGateCalls, GateCalls },
			{ DvergrTravelerSpeech.TradeLines, TravelerTrades },
			{ DvergrTravelerSpeech.IdleTalk, TravelerIdleTalk },
			{ DvergrTravelerSpeech.CityIdleTalk, TravelerCityIdleTalk },
			{ DvergrTravelerSpeech.Greets, TravelerGreets }
		};

		/// <summary>
		/// The Deep North's talks, by the Mistlands' talks they take the place of
		/// </summary>
		internal static readonly Dictionary<string[][], string[][]> Talks = new Dictionary<string[][], string[][]>
		{
			{ DvergrTravelerSpeech.JarlWelcomes, JarlWelcomes }
		};
	}
}
