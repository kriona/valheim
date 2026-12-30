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
		/// What a wandering trader says to a player it knows talking to it, and besides them, one wearing Haldor's model and
		/// one wearing Hildir's. Traders never go anywhere easier than home, so they're only ever in the Deep North's own
		/// villages and cities, coming by the road with their cart
		/// </summary>
		internal static readonly string[] TraderAnswers =
		{
			"The snow's never too deep to get to {village}, {player}. I said I'd come.",
			"I ask what a thing is worth, {player}, and not a coin more. I have to look you in the eye next winter.",
			"If it breaks, tell me, {player}. I'll be sorry about it for years.",
			"{guard} digs the cart out, and I make the soup. It's a good arrangement.",
			"Old treasure, {player}? I'll give it a good home, and give you good coin.",
			"I don't sell to strangers, {player}. By the second cup, there aren't any.",
			"I go from fire to fire, {player}, all across the north. Somebody has to carry the greetings."
		};
		internal static readonly string[] HaldorAnswers =
		{
			"Haldor? We built a snow fort together once, {player}. He charged me to get in.",
			"They say I look like Haldor, {player}. He'd want a coin for saying so."
		};
		internal static readonly string[] HildirAnswers =
		{
			"Hildir taught me to sew, {player}. The dress is mine. The patience was hers.",
			"If you ever find a chest of Hildir's, {player}, do take it back to her. She worries."
		};

		/// <summary>
		/// What the trader says to a player talking to it while it's in danger
		/// </summary>
		internal static readonly string[] TraderDangerAnswers =
		{
			"Never mind the wares, {player}! Are you hurt?",
			"Get somewhere safe, {player}! I'll still be selling after!"
		};

		/// <summary>
		/// What the guard says to a player it knows talking to it
		/// </summary>
		internal static readonly string[] GuardAnswers =
		{
			"The cart got stuck four times today, {player}. Each time, somebody came out to help. I love it up here.",
			"I promised {trader}'s mother I'd bring them home safe. You don't break a promise to a mother.",
			"If you hear stomping, {player}, tell me first. I'd rather know.",
			"Nine winters I've guarded traders, {player}. Two thieves in all that time. Both stayed for supper.",
			"Stand on this side, {player}. I'll keep the wind off you."
		};

		/// <summary>
		/// What the trader and the guard say to a player they know talking to them at a city low on food
		/// </summary>
		internal static readonly string[] LowFoodTraderAnswers =
		{
			"A hungry winter, {player}? We've all had one. What food I brought is yours.",
			"Nobody pays for food in a hungry hall, {player}. That rule's older than coins."
		};
		internal static readonly string[] LowFoodGuardAnswers =
		{
			"I've eaten enough for two today, {player}. Give my share to whoever's hungriest.",
			"We'll get you through it, {player}. That's what neighbors are for."
		};

		/// <summary>
		/// What the trader says as it puts the first of the food it gives a city low on food in a chest, and on the Harvest
		/// Festival's day
		/// </summary>
		internal static readonly string[] FoodGift =
		{
			"Here. Eat first. There's no need for thanks.",
			"It's all yours. Someone did the same for us once."
		};
		internal static readonly string[] FestivalGift =
		{
			"For the table. Save a seat for whoever comes late.",
			"You don't come to a feast empty-handed. My mother would know."
		};

		/// <summary>
		/// What the trader and the guard say to a player they know on the Harvest Festival's day, with the city's stores full
		/// and with them low
		/// </summary>
		internal static readonly string[] FestivalStockedAnswers =
		{
			"Full stores, this far north! You've earned every bite, {player}.",
			"A good harvest, a big fire and everyone in one place. I could stay all winter, {player}."
		};
		internal static readonly string[] FestivalLowAnswers =
		{
			"It isn't the food that makes a feast, {player}. Look who's here.",
			"We've had thinner tables than this, {player}, and sung all the louder."
		};

		/// <summary>
		/// The talks the trader and the guard start with one of the village's vikings, a line each in turn, the Dvergr first
		/// </summary>
		internal static readonly string[][] TraderTalks =
		{
			new[] { "Is your roof holding, {name}?", "So far.", "Come and find me if it changes its mind." },
			new[] { "I've set something aside for you, {name}.", "For me? Why?", "You looked at it twice." },
			new[] { "How deep was the snow this winter, {name}?", "Up to the windows.", "Ah. A mild one." }
		};
		internal static readonly string[][] GuardTalks =
		{
			new[] { "Which way did the last jotunn go, {name}?", "North.", "It's all north, {name}. Which part of it?" },
			new[] { "Shall I help you clear that snow, {name}?", "You've been pulling a cart all day.", "Yes. My arms are nice and warm." },
			new[] { "Do you know any songs, {name}?", "A few. Why?", "It's a long way home, and we've worn ours out." }
		};

		/// <summary>
		/// The talks the trader and the guard have with each other when both are Dvergr, a line each in turn, the one who
		/// starts it first - the trader's, then the guard's
		/// </summary>
		internal static readonly string[][] TraderPartyTalks =
		{
			new[] { "Have you eaten?", "I have.", "Have you truly?" },
			new[] { "I've no blanket for tonight.", "Did you sell it?", "Someone looked cold." },
			new[] { "Have I told you you're good company?", "Every morning.", "Good. I'd hate to forget." }
		};
		internal static readonly string[][] GuardPartyTalks =
		{
			new[] { "Did we make any coin today?", "Some.", "You gave it back, didn't you?" },
			new[] { "The wheel's frozen again.", "Breathe on it.", "I've been breathing on it since yesterday." },
			new[] { "Are we stopping at your sister's on the way home?", "I said we would.", "Then we'd better save her some cheese." }
		};

		/// <summary>
		/// The talks two of a trader's guards have with each other when both are Dvergr, a line each in turn
		/// </summary>
		internal static readonly string[][] FellowGuardTalks =
		{
			new[] { "Here, take my dry socks.", "What will you wear?", "Yours. They'll dry." },
			new[] { "Did you hear stomping?", "That was my stomach.", "Then let's find you some soup." },
			new[] { "I'll take the first watch.", "You had it last night. Go and sit down." }
		};

		/// <summary>
		/// The talks one of the village's vikings starts with the trader and with the guard, a line each in turn, the viking
		/// first
		/// </summary>
		internal static readonly string[][] VillagerTraderTalks =
		{
			new[] { "You came through all that snow, {name}?", "I said I would." },
			new[] { "What's good today, {name}?", "The company. But the wares aren't bad either." },
			new[] { "Is that your best price, {name}?", "It was my best price before you asked." }
		};
		internal static readonly string[][] VillagerGuardTalks =
		{
			new[] { "Any jotnar on the road, {name}?", "One. We let it go first." },
			new[] { "Come and get warm, {name}.", "In a moment. I like to see everyone else settled first." }
		};

		/// <summary>
		/// The talks a city's Jarl welcomes the trader with, the Jarl first
		/// </summary>
		internal static readonly string[][] TraderJarlWelcomes =
		{
			new[] { "The road's brought us good company. I'm the Jarl of {village}, {name}.", "And good wares, Jarl. A few of them are presents.", "Then you'll have one back before you go." },
			new[] { "You came all this way through the snow, {name}?", "My guards pulled the cart, Jarl. I told them how well they were doing.", "Then there's mead for all of you." }
		};

		/// <summary>
		/// What the trader and the guard say as they set off
		/// </summary>
		internal static readonly string[] TraderFarewells =
		{
			"Good trading, {village}. I'll be back. You have my word.",
			"That's us away. If I've missed anyone, shout, and I'll turn around."
		};
		internal static readonly string[] GuardFarewells =
		{
			"All loaded, and everyone's counted. Keep your fires high, {village}.",
			"Thank you for the soup. I've washed the bowl."
		};

		/// <summary>
		/// What the trader says mourning a guard, and a guard mourning the trader or another guard
		/// </summary>
		internal static readonly string[] TraderMourning =
		{
			"You always walked on the windy side, {partner}. I noticed. I always noticed.",
			"I'll set out your bowl tonight, {partner}, and every night after."
		};
		internal static readonly string[] GuardMourning =
		{
			"I gave my word I'd bring you home, {partner}. Forgive me.",
			"Your fire won't go out, {partner}. I'll see to it."
		};
		internal static readonly string[] FellowGuardMourning =
		{
			"I'll take your watch from here, {partner}. You rest.",
			"Save me a place by the fire, {partner}."
		};

		/// <summary>
		/// What the trader and the guard say now and then by day, and how each greets a player they've never met
		/// </summary>
		internal static readonly string[] TraderIdleTalk =
		{
			"Fine wares, fair prices, warm hands!",
			"Who looks cold? Come and stand by me. You needn't buy anything.",
			"I know half of {village} by name now. I'll have the rest by supper.",
			"The coins can wait. How is everyone?"
		};
		internal static readonly string[] GuardIdleTalk =
		{
			"Wheels greased, crates tied down, everyone warm. A good day.",
			"No stomping. No howling. Somebody's laughing. That'll do.",
			"That's good soft snow over there. You could sleep in that.",
			"One more walk around. Just to be sure of everyone."
		};
		internal static readonly string[] TraderGreets =
		{
			"Come in out of the wind, friend! Well, stand beside me. It's nearly the same.",
			"Welcome, welcome! Look all you like. Looking's free."
		};
		internal static readonly string[] GuardGreets =
		{
			"You're among friends here. The wares are that way, if you want them.",
			"Hello, friend. Don't mind the weapons. They're for jotnar."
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
			{ DvergrTravelerSpeech.Greets, TravelerGreets },
			{ DvergrMerchantSpeech.MerchantAnswers, TraderAnswers },
			{ DvergrMerchantSpeech.HaldorAnswers, HaldorAnswers },
			{ DvergrMerchantSpeech.HildirAnswers, HildirAnswers },
			{ DvergrMerchantSpeech.MerchantDangerAnswers, TraderDangerAnswers },
			{ DvergrMerchantSpeech.GuardAnswers, GuardAnswers },
			{ DvergrMerchantSpeech.LowFoodMerchantAnswers, LowFoodTraderAnswers },
			{ DvergrMerchantSpeech.LowFoodGuardAnswers, LowFoodGuardAnswers },
			{ DvergrMerchantSpeech.FoodGift, FoodGift },
			{ DvergrMerchantSpeech.FestivalGift, FestivalGift },
			{ DvergrMerchantSpeech.FestivalStockedAnswers, FestivalStockedAnswers },
			{ DvergrMerchantSpeech.FestivalLowAnswers, FestivalLowAnswers },
			{ DvergrMerchantSpeech.MerchantFarewells, TraderFarewells },
			{ DvergrMerchantSpeech.GuardFarewells, GuardFarewells },
			{ DvergrMerchantSpeech.MerchantMourning, TraderMourning },
			{ DvergrMerchantSpeech.GuardMourning, GuardMourning },
			{ DvergrMerchantSpeech.FellowGuardMourning, FellowGuardMourning },
			{ DvergrMerchantSpeech.MerchantIdleTalk, TraderIdleTalk },
			{ DvergrMerchantSpeech.GuardIdleTalk, GuardIdleTalk },
			{ DvergrMerchantSpeech.MerchantGreets, TraderGreets },
			{ DvergrMerchantSpeech.GuardGreets, GuardGreets }
		};

		/// <summary>
		/// The Deep North's talks, by the Mistlands' talks they take the place of
		/// </summary>
		internal static readonly Dictionary<string[][], string[][]> Talks = new Dictionary<string[][], string[][]>
		{
			{ DvergrTravelerSpeech.JarlWelcomes, JarlWelcomes },
			{ MerchantSpeech.JarlWelcomes, TraderJarlWelcomes },
			{ DvergrMerchantSpeech.MerchantTalks, TraderTalks },
			{ DvergrMerchantSpeech.GuardTalks, GuardTalks },
			{ DvergrMerchantSpeech.MerchantPartyTalks, TraderPartyTalks },
			{ DvergrMerchantSpeech.GuardPartyTalks, GuardPartyTalks },
			{ DvergrMerchantSpeech.FellowGuardTalks, FellowGuardTalks },
			{ DvergrMerchantSpeech.VillagerMerchantTalks, VillagerTraderTalks },
			{ DvergrMerchantSpeech.VillagerGuardTalks, VillagerGuardTalks }
		};
	}
}
