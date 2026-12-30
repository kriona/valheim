using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What the Ashlands' Dvergr say - the Redbeards of the game's own lines, bold explorers who brag about their finds,
	/// bet on anything, and think the Mistlands' Whitebeards dull - each list in place of the one a Mistlands Dvergr says
	/// at the same time (see For), sharing no line with it
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them. Each list is filled in with the
	/// same tokens as the one it stands in for (see EnvoySpeech, DvergrTravelerSpeech and DvergrMerchantSpeech). The talks
	/// the Ambassador has with the Jarl are in AshlandsCouncilSpeech
	/// </remarks>
	internal static class AshlandsDvergrSpeech
	{
		/// <summary>
		/// What one says the first time a player talks to it, telling them its name, and what a city's Ambassador does
		/// </summary>
		internal static readonly string[] Introductions =
		{
			"{self}! Redbeard, explorer, and the best dice player in the south. And you are?",
			"The name's {self}. Remember it, it'll be on a map one day.",
			"A new face that isn't on fire! I'm {self}.",
			"{self}'s the name. I'd shake your hand, but mine's all sulfur."
		};
		internal static readonly string[] AmbassadorIntroductions =
		{
			"{self} of the Redbeards. My expedition sent its best talker, {player}, and here I stand.",
			"You may call me {self}. I carry the word of the southern camps to {village}.",
			"{player}, is it? I am {self}, Ambassador of the Redbeards. I never forget a brave face."
		};

		/// <summary>
		/// What one out in the world says to a player it knows talking to it
		/// </summary>
		internal static readonly string[] Answers =
		{
			"{player}! Not cooked yet? Good, good.",
			"The Charred are everywhere. Kill a few for me, would you?",
			"I've sweated out half my beard today. The other half is thinking about it.",
			"The tower still stands. The Charred keep trying, though.",
			"Mind the lava, {player}. It doesn't give anything back.",
			"Found a bloodstone the size of my thumb yesterday. Don't ask me where.",
			"Us Redbeards go where the map ends. Then we draw some more map.",
			"I bet my boots we'd find flametal today. Now my feet are burning.",
			"Don't fish here, {player}. The sea boils. Saves time cooking, mind.",
			"An asksvin looked at me kindly this morning. I'm going to name it.",
			"A Whitebeard would've turned back at the beach. Not us.",
			"The Brownbeards live as far north as we do south, {player}. One day I'll go and ask which of us is madder.",
			"There's a whole fallen fortress over there, {player}, and nobody's drawn it yet. Nobody!"
		};

		/// <summary>
		/// What one says to a player talking to it in a fight, and what the Ambassador does
		/// </summary>
		internal static readonly string[] Busy =
		{
			"Hold that thought - something needs hitting!",
			"Ha! Can't talk, winning!"
		};
		internal static readonly string[] AmbassadorBusy =
		{
			"One moment, {player}. This will not take long.",
			"Blades first, {player}. Words when they are down."
		};

		/// <summary>
		/// What they say about the vikings now and then, mixed in with the game's own lines (see TraderSpeech)
		/// </summary>
		internal static readonly string[] AboutVikings =
		{
			"We hired a Viking who walked right up to the lava to see if it was hot. Fit right in, that one.",
			"Your Vikings set out for lands they've never seen, just to look. You'd make fine Redbeards.",
			"I lost a week's pay at dice to one of our hired Vikings. Never play a Viking who's smiling.",
			"They say you Vikings are building villages again. Any of them near something worth digging up?"
		};

		/// <summary>
		/// What one of an envoy says as a player's Staff of Protection shields it, and what the Ambassador does, with
		/// "{0}" for the player's name
		/// </summary>
		internal static readonly string[] ShieldThanks =
		{
			"Ha! I could walk on lava in this. I won't. But I could.",
			"A shield of light! Do you sell these?",
			"Oh, I'm writing this one down. Glowing, warm, smells of nothing.",
			"Now I feel lucky. Who's got dice?"
		};
		internal static readonly string[] AmbassadorShieldThanks =
		{
			"I have cast wards in fire and in storm, {0}. This one is finely made.",
			"You guard a stranger, {0}. The Redbeards will hear of it.",
			"Well cast, {0}. You must show me how you shape it."
		};

		/// <summary>
		/// What one of an envoy says to a player it knows talking to it, and in a city low on food
		/// </summary>
		internal static readonly string[] EnvoyAnswers =
		{
			"There you are, {player}! Seen anything worth exploring around here?",
			"Keep your blade sharp, {player}. The Charred won't stay south forever.",
			"They told me envoys only talk. I brought my pick anyway.",
			"{village} has shade, {player}. Shade! You people don't know how rich you are.",
			"I touched your water and it was cold. I've been smiling ever since.",
			"Care to bet on when we leave, {player}? I've got ten coins on the afternoon.",
			"I've been from the boiling sea to the Charred's own gates. This is the first place that offered me a seat.",
			"What's past those hills, {player}? And past the ones after that?",
			"The Whitebeards would send a letter. We come ourselves.",
			"I'm drawing a map of {village}. You're on it. You're the dot."
		};
		internal static readonly string[] EnvoyLowFoodAnswers =
		{
			"We've crossed the ash on one strip of asksvin tail between six, {player}. You'll come through this too.",
			"Empty shelves in {village}? I'd dig you up a supper if I knew where to dig.",
			"Nobody goes hungry on a Redbeard expedition while another has bread, {player}. Same goes for our friends.",
			"I bet you'll be feasting before the moon turns, {player}. And I only bet to win."
		};

		/// <summary>
		/// What the Ambassador says to a player they know talking to them, and in a city low on food
		/// </summary>
		internal static readonly string[] AmbassadorAnswers =
		{
			"The Charred will not stay in the south forever, {player}. Be ready.",
			"I led three expeditions before they gave me this post, {player}. I miss the maps. Not the burns.",
			"Jarl {jarl} asks good questions. An explorer notices such things.",
			"A Redbeard's word is like flametal, {player}. Hard to come by, and it does not bend.",
			"I have studied every craft of magic I could find. {village} has a kind of its own, I think.",
			"The Whitebeards guard what they have. We go and see what there is. Both have their uses.",
			"You have the look of one who has seen the far shores, {player}. We should compare scars."
		};
		internal static readonly string[] AmbassadorLowFoodAnswers =
		{
			"I have led hungry crews, {player}. They remember who shared. So will {village}.",
			"Jarl {jarl} told me of the empty stores. My people will not sit and watch.",
			"Hard ground makes strong roots, {player}. {village} will stand."
		};

		/// <summary>
		/// What one of an envoy says now and then as a player stands near, as it greets one and as one walks off
		/// </summary>
		internal static readonly string[] EnvoyIdleTalk =
		{
			"Ah, cool air! My beard could weep.",
			"No ash, no Charred, no lava. What do they even do for fun around here?",
			"Grass! Actual grass! And it isn't on fire!",
			"I wonder if anyone's ever dug under {village}. I'm only wondering.",
			"I should bring back a souvenir. A cold one.",
			"Two coins says it rains before supper. Rain! Imagine that.",
			"The Whitebeards never told us it was this nice up here. Typical.",
			"I call this cool. A Brownbeard would call it a heat wave.",
			"My boots have stopped smoking. I hardly know what to do with myself.",
			"Note for the journal: the chickens here do not breathe fire.",
			"I'll need a bigger map."
		};
		internal static readonly string[] EnvoyGreets =
		{
			"Ho there! A living face!",
			"Well, look at you! Not charred in the slightest.",
			"A Viking! Quick, somebody write this down.",
			"Ha! Good day to you!"
		};
		internal static readonly string[] EnvoyGoodbyes =
		{
			"Go and find something!",
			"Watch your step. Habit of mine, saying that.",
			"See you around. Or on the map.",
			"May your boots stay cool!"
		};

		/// <summary>
		/// The same for the Ambassador
		/// </summary>
		internal static readonly string[] AmbassadorIdleTalk =
		{
			"The air is cool here. My beard is grateful.",
			"Not one ruin inside the walls. {village} must be younger than it looks.",
			"I should like to see what lies beyond the horizon here. After the talks. Perhaps.",
			"Jarl {jarl} listens well. It is a rare gift in any hall.",
			"I have stood before the gates of the Charred. This is a much warmer welcome, in the good sense.",
			"Water that does not boil. My crew will never believe it."
		};
		internal static readonly string[] AmbassadorGreets =
		{
			"The Redbeards greet you.",
			"Ah, a friend of the city. Good day.",
			"Come closer, Viking. I do not burn."
		};
		internal static readonly string[] AmbassadorGoodbyes =
		{
			"May your road lead somewhere new.",
			"Until our paths cross, Viking.",
			"Walk boldly."
		};

		/// <summary>
		/// What one of an envoy and the Ambassador say as the envoy sets off
		/// </summary>
		internal static readonly string[] EnvoyFarewells =
		{
			"Back to the heat! Somebody has to find it all.",
			"Farewell, {village}! I'll put you on the map with a star.",
			"Tettå, friends! Next time, I'm bringing dice."
		};
		internal static readonly string[] AmbassadorFarewells =
		{
			"The south calls us back. Farewell, {village}, and thank you.",
			"Tell Jarl {jarl} the Redbeards will speak well of this hall by every fire.",
			"We go to see what the ash has uncovered. Fare well."
		};

		/// <summary>
		/// What one and the Ambassador call up to the guards, shut out of a city at night
		/// </summary>
		internal static readonly string[] GateCalls =
		{
			"Ho, the wall! Friendly Redbeards down here! Not on fire!",
			"I've walked through Charred country to get here! It'd be silly to stop at a gate!",
			"Let us in and I'll tell you about the time I outran a morgen!",
			"I bet you ten coins you can't open that gate before I count to twenty!"
		};
		internal static readonly string[] AmbassadorGateCalls =
		{
			"Watchers of {village}! The Redbeards of the south stand below. Will you open?",
			"Jarl {jarl} knows my name, and my beard. Look closely, and let us pass.",
			"We bring no fire with us, guards. Only tired feet and good news."
		};

		/// <summary>
		/// The talks one of an envoy starts with one of the village's vikings, a line each in turn
		/// </summary>
		internal static readonly string[][] EnvoyTalks =
		{
			new[] { "Your walls look a bit thin to me. The Charred would have them down in an afternoon.", "They've kept us safe so far.", "So far. Mark my words." },
			new[] { "Is that wind? Cold wind? On purpose?", "It's just the wind.", "Just the wind, says the lucky Viking." },
			new[] { "What's the strangest thing you've ever dug up?", "A turnip with a face, once.", "Ha! I'd have paid good coin for that." },
			new[] { "I'll bet you five coins I can guess your trade.", "Go on, then.", "You... stand near fires. Am I close?" },
			new[] { "Have you met any Whitebeards? Pale, gloomy, never leave their mines?", "They seemed nice enough.", "Oh, they're nice. They're just never anywhere." },
			new[] { "Ever met a Brownbeard? They live on the ice, up in the Deep North.", "Don't they freeze?", "I asked one that once. They gave me a blanket." },
			new[] { "I rode an asksvin once. For about a heartbeat.", "What threw you off?", "The second heartbeat." },
			new[] { "Anyone here ever wonder what's across the sea?", "Some of us sail out to look.", "Knew it! There's Redbeard in you somewhere." }
		};

		/// <summary>
		/// The talks one of the village's vikings starts with one of an envoy, and with the Ambassador, a line each in turn
		/// </summary>
		internal static readonly string[][] VillagerEnvoyTalks =
		{
			new[] { "How are things at your tower?", "Hot. Always hot. I've forgotten what shivering feels like." },
			new[] { "Good to have you in {village}!", "Good to be somewhere that doesn't melt!" },
			new[] { "Is it true the sea boils down there?", "It does! Handy for soup. Terrible for swimming.", "I'll stay ashore, thanks." },
			new[] { "Why is your beard so red?", "All the best explorers have one. The Whitebeards say it's rust." },
			new[] { "Aren't you afraid of the Charred?", "Terrified! That's how you know you're somewhere interesting." },
			new[] { "Can I get you something to drink?", "Is it cold? Then yes. Whatever it is, yes." }
		};
		internal static readonly string[][] VillagerAmbassadorTalks =
		{
			new[] { "How goes it at your tower?", "Hot, and the Charred are many. But we hold." },
			new[] { "An Ambassador from the Ashlands, in {village}!", "And glad of it. Your shade alone was worth the voyage." },
			new[] { "What are the Redbeards looking for, down there?", "Whatever no one has found yet. We are rarely disappointed.", "And when you are?", "We dig deeper." },
			new[] { "Does the Jarl treat you well?", "Jarl {jarl} gave me the seat farthest from the fire. I nearly wept." }
		};

		/// <summary>
		/// The talks one of an envoy has with one of the village's vikings as it hands over the gift
		/// </summary>
		internal static readonly string[][] GiftTalks =
		{
			new[] { "Hold out your hands! Fresh from the Ashlands, this. It's cooled down by now.", "For {village}? Thank you!", "Nearly lost an eyebrow getting it. Worth it." },
			new[] { "We drew lots for who'd give you this. I won. I may have cheated.", "What a fine gift!", "Isn't it? Go on, show everyone." }
		};

		/// <summary>
		/// The talks a mage or rogue of an envoy starts with a city's Merchant, a line each in turn
		/// </summary>
		internal static readonly string[][] MerchantTalks =
		{
			new[] { "What would you give me for a bloodstone? A real one.", "Let me see it first.", "Ah. I'd have to go back and get it." },
			new[] { "Got anything that keeps cold?", "A cellar.", "How much for the cellar?" },
			new[] { "Toss you for it. Heads, I pay half.", "And tails?", "Tails, you forget I asked." },
			new[] { "Does anyone here buy sulfur?", "Does it always smell like that?", "You get to like it. Your neighbors don't." },
			new[] { "I'll trade you a story for that knife.", "I take coins.", "It's a very good story. There's a morgen in it." },
			new[] { "Who sells you all this?", "People from all over.", "Then I want to meet all of them. And see all over." },
			new[] { "Is there a map of these parts for sale?", "Only an old one.", "Old ones are the best. That's where the mistakes are." }
		};

		/// <summary>
		/// What a mage and the city's Merchant say as they strike their deal - when the Dvergr bought and sold, only bought,
		/// only sold, when there was nothing to trade, and when the Dvergr gave their food to a city low on food, having
		/// bought its excess and having bought nothing
		/// </summary>
		internal static readonly string[][] DealBoth =
		{
			new[] { "Everything on the table! Yours, ours, all of it. Now let's swap.", "I've never traded this fast.", "Things catch fire if you dawdle where I'm from." },
			new[] { "Some of yours, some of ours. Shall we call it even?", "Let me count it first.", "Count away. I counted it on the boat, four times." }
		};
		internal static readonly string[][] DealBought =
		{
			new[] { "I'll take the lot. An expedition eats like a pack of asksvin.", "That's a good sum of coin.", "And every coin of it was dug up by hand." },
			new[] { "Provisions! Lovely, boring provisions. Load them up.", "Going far?", "Farther than last time. That's the rule." }
		};
		internal static readonly string[][] DealSold =
		{
			new[] { "Have a look at this lot! Hauled out from under the Charred's noses.", "They don't have noses.", "Which is how we got away with it." },
			new[] { "Best goods in the south, and only slightly singed.", "I'll take them, singed or not.", "A buyer with vision! At last." }
		};
		internal static readonly string[][] DealNone =
		{
			new[] { "Nothing you need, nothing we need. Dice, then?", "I'm working.", "So am I. Allegedly." }
		};
		internal static readonly string[][] DealGiftBought =
		{
			new[] { "Coin for your goods, and our provisions on top, free. You need them more.", "What about your crew?", "We'll fish on the way home. It comes out of the water cooked." },
			new[] { "I heard about the empty stores. So: we buy yours, and you eat ours.", "That's no way to make a profit.", "I've got a chest of gemstones, friend. What I don't have is friends to spare." }
		};
		internal static readonly string[][] DealGift =
		{
			new[] { "Put your purse away. The food's a gift from the southern camps.", "I don't know what to say.", "Say you'll feed us when we turn up starving. We will, one day." },
			new[] { "On an expedition, the last loaf gets split. This is us splitting it.", "The city won't forget this.", "Good. I'm terrible at remembering who owes me." }
		};

		/// <summary>
		/// What a traveler says to a player it knows talking to it in a village, by day and at night, and in a city
		/// </summary>
		private static readonly string[] TravelerDayAnswers =
		{
			"I could've gone home from {from}, {player}. But I'd never seen {village}!",
			"{to} next. I don't know a thing about it. Wonderful, isn't it?",
			"I asked {fromfolk} what was worth seeing around {from}. They're still talking, I expect.",
			"I've a message for {tofolk} in {to}. I've only opened it twice.",
			"Everything's so green here, {player}. I keep checking it isn't painted.",
			"They say no Redbeard ever stayed in one place a month. I've never managed a week.",
			"I left {home} to cool my feet, {player}. Best idea I ever had.",
			"See this scar? Morgen. And this one? Also morgen. I'm a slow learner.",
			"Is there a cave around {village}? A ruin? A suspicious hole?"
		};
		private static readonly string[] TravelerNightAnswers =
		{
			"Look at all those stars, {player}! In {home}, it's smoke from one end to the other.",
			"A chill in the air! I'm staying up for this.",
			"I'll sit the night out by the fire. Not too near. I've had enough of near.",
			"First light, and I'm off to {to}. If I don't spot something shiny on the way."
		};
		private static readonly string[] TravelerCityDayAnswers =
		{
			"I got lost in {village} twice this morning, {player}. Loved it both times.",
			"In {home}, walls this good would have Charred behind them. These have bakers!",
			"{from} was fine, but it didn't have a tavern on every corner.",
			"I'm off to {to} soon, once I've seen every street here. Every one, {player}.",
			"Someone sold me a honey cake. I've bought four more."
		};
		private static readonly string[] TravelerCityNightAnswers =
		{
			"I've got a tavern chair and a cold mug, {player}. Don't tell my crew, they'd all come.",
			"I've won six coins at dice tonight and lost nine. A fine evening.",
			"{to} in the morning. Tonight, I'm studying this mead."
		};

		/// <summary>
		/// The talks a traveler starts with one of the village's vikings, and with one of a city's, a line each in turn, the
		/// Dvergr first
		/// </summary>
		private static readonly string[][] TravelerTalks =
		{
			new[] { "Guess how many times I've been on fire, {name}.", "Once?", "Once! Ha! Once this month." },
			new[] { "{from}'s behind me and {to}'s ahead. That's how I like it, {name}.", "Don't you ever get homesick?", "For {home}? It's hard to miss a place that singes you." },
			new[] { "What's in those woods, {name}?", "Trees, mostly.", "Mostly! That's the word I like." },
			new[] { "I'll race you to that fence and back, {name}.", "With those legs?", "These legs have outrun the Charred." },
			new[] { "I found this pebble on the road, {name}. Isn't it something?", "It's a pebble.", "It's a pebble that isn't hot. Do you know how rare that is?" },
			new[] { "{fromfolk} in {from} told me you'd have good mead, {name}.", "Did they now?", "No. But it was worth a try." }
		};
		private static readonly string[][] TravelerCityTalks =
		{
			new[] { "Who built all this, {name}?", "We did. Took us years.", "You should've left some of it buried. For the next lot to find." },
			new[] { "Which tavern's the best one, {name}?", "Depends who you ask.", "Then I'll have to ask in all of them." },
			new[] { "Is there anything under the city, {name}?", "Cellars.", "And under the cellars?" },
			new[] { "I'm bound for {to}, {name}. Any advice?", "Stay on the road.", "I've never once taken that advice." }
		};

		/// <summary>
		/// The talks one of the village's vikings starts with a traveler, and one of a city's does, a line each in turn, the
		/// viking first
		/// </summary>
		private static readonly string[][] TravelerVillagerTalks =
		{
			new[] { "You came all this way from {home}?", "All this way! And I'd have gone farther if you hadn't had a fire lit." },
			new[] { "What brings you to {village}, {name}?", "I'd never been. Best reason there is." },
			new[] { "Did you see anything on the way from {from}, {name}?", "Everything! I had to stop looking or I'd never have got here." },
			new[] { "Is that ash in your beard, {name}?", "Probably. It's been in there three years. We're used to each other." },
			new[] { "Where will you go after {to}, {name}?", "Wherever the road looks worst." }
		};
		private static readonly string[][] TravelerCityVillagerTalks =
		{
			new[] { "First time in {village}, {name}?", "First, and I've already filled a page about the gate." },
			new[] { "What do they eat in {home}, {name}?", "Whatever was trying to eat us. It's only fair." },
			new[] { "Will you be warm enough tonight, {name}?", "I'm hoping not. I came here to be cold." }
		};

		/// <summary>
		/// What a traveler says as it trades its food at a village chest
		/// </summary>
		internal static readonly string[] TravelerTrades =
		{
			"I'll have some of that, and you have some of this. It only bites if it's undercooked.",
			"Food from {home}! Pre-smoked. Everything there is.",
			"A swap's a swap. I got the better end, but I won't tell you why."
		};

		/// <summary>
		/// What a traveler says as it sets off from a village, and from a city
		/// </summary>
		private static readonly string[] TravelerFarewells =
		{
			"Right! {to} won't discover itself!",
			"Farewell, {village}! You're in my journal now. Good parts only.",
			"Off I go. If I'm not back in a year, I've found something good."
		};
		private static readonly string[] TravelerCityFarewells =
		{
			"Farewell, {village}! I've still three streets to see. Next time!",
			"Onward to {to}! Somebody finish my mead for me."
		};

		/// <summary>
		/// What a traveler muses about by day when a player talks to it, in a village and in a city, and how it greets one it
		/// has never met
		/// </summary>
		internal static readonly string[] TravelerIdleTalk =
		{
			"Dear journal: {village}. Friendly. No lava. Will visit again.",
			"Something out there has never been found, and here I am sitting down.",
			"What a breeze! They should bottle this and sell it in {home}.",
			"Is that a bird? Just a bird? Not on fire, or anything?",
			"Now, which way was {to}... No, don't tell me."
		};
		internal static readonly string[] TravelerCityIdleTalk =
		{
			"Dear journal: a city. An actual city. With people in it.",
			"I've counted nine chimneys, and nobody running from any of them.",
			"What a breeze! And it only smells of bread.",
			"I wonder where that alley goes...",
			"Now, which way was {to}... No, don't tell me."
		};
		internal static readonly string[] TravelerGreets =
		{
			"Ho, friend! Which way have you come from? Was it good?",
			"Another wanderer! I can always tell by the boots.",
			"Good day from the far south!"
		};

		/// <summary>
		/// The talks a city's Jarl welcomes a traveler with, the Jarl first
		/// </summary>
		internal static readonly string[][] JarlWelcomes =
		{
			new[] { "I'm told you've come from {home}, {name}. I'm the Jarl of {village}.", "A Jarl, and you came out to meet me? That's going in the journal, Jarl.", "Then write that you were welcome." },
			new[] { "A Redbeard in our streets! Come in, {name}, come in.", "Gladly, Jarl! May I look at everything?", "Nearly everything." },
			new[] { "You'll have stories to tell, {name}.", "Hundreds, Jarl. Some of them happened.", "Then the tavern will be glad of you." }
		};

		/// <summary>
		/// A traveler's lines in a village - what the village says about it is the same as for one from the Mistlands
		/// </summary>
		internal static readonly TravelerSpeech.LineSet VillageLines = new TravelerSpeech.LineSet
		{
			DayFirstGreetings = new string[0],
			NightFirstGreetings = new string[0],
			DayGreetings = new string[0],
			NightGreetings = new string[0],
			DayAnswers = TravelerDayAnswers,
			NightAnswers = TravelerNightAnswers,
			TravelerTalks = TravelerTalks,
			VillagerTalks = TravelerVillagerTalks,
			VisitingTalks = DvergrTravelerSpeech.VillageLines.VisitingTalks,
			VisitedTalks = DvergrTravelerSpeech.VillageLines.VisitedTalks,
			VisitingAnswers = DvergrTravelerSpeech.VillageLines.VisitingAnswers,
			VisitedAnswers = DvergrTravelerSpeech.VillageLines.VisitedAnswers,
			FarewellLines = TravelerFarewells
		};

		/// <summary>
		/// A traveler's lines in a city - what the city says about it is the same as for one from the Mistlands
		/// </summary>
		internal static readonly TravelerSpeech.LineSet CityLines = new TravelerSpeech.LineSet
		{
			DayFirstGreetings = new string[0],
			NightFirstGreetings = new string[0],
			DayGreetings = new string[0],
			NightGreetings = new string[0],
			DayAnswers = TravelerCityDayAnswers,
			NightAnswers = TravelerCityNightAnswers,
			TravelerTalks = TravelerCityTalks,
			VillagerTalks = TravelerCityVillagerTalks,
			VisitingTalks = DvergrTravelerSpeech.CityLines.VisitingTalks,
			VisitedTalks = DvergrTravelerSpeech.CityLines.VisitedTalks,
			VisitingAnswers = DvergrTravelerSpeech.CityLines.VisitingAnswers,
			VisitedAnswers = DvergrTravelerSpeech.CityLines.VisitedAnswers,
			FarewellLines = TravelerCityFarewells
		};

		/// <summary>
		/// What a wandering trader says to a player it knows talking to it, and besides them, one wearing Haldor's model and
		/// one wearing Hildir's
		/// </summary>
		internal static readonly string[] TraderAnswers =
		{
			"Everything on this cart came out of a ruin, {player}. Some of it was even empty at the time.",
			"Out of {home} and onto the road! You won't find a wider selection, {player}, or a braver one.",
			"I'll buy your treasure. And if there's a story with it, I'll pay for that too. In nods.",
			"{guard} once threw a rock at a morgen for me. I pay them double now.",
			"Prices are fair, {player}. The danger's included at no charge.",
			"I could've been a Whitebeard and counted cores in a cellar. Look at me now!"
		};
		internal static readonly string[] HaldorAnswers =
		{
			"Haldor's my hero, {player}. I grew the belly to match.",
			"People keep asking where my lox is. I don't have one. Yet."
		};
		internal static readonly string[] HildirAnswers =
		{
			"I modeled myself on Hildir, {player}. The braids took me a year.",
			"Hildir went looking for her chests. I went looking for everyone else's."
		};

		/// <summary>
		/// What the trader says to a player talking to it while it's in danger
		/// </summary>
		internal static readonly string[] TraderDangerAnswers =
		{
			"Shop's closed, {player}! Running's open!",
			"Buy later, {player}! Duck now!"
		};

		/// <summary>
		/// What the guard says to a player it knows talking to it
		/// </summary>
		internal static readonly string[] GuardAnswers =
		{
			"I used to fight the Charred, {player}. Now I fight cart wheels. The wheels are winning.",
			"{trader} said there'd be adventure. So far there's been mud. I like mud. It's cool.",
			"Nothing up here has tried to set me on fire, {player}. I'm starting to feel ignored.",
			"I've a bet on with {trader} that we'll see a troll. I'm rooting for the troll.",
			"Touch the wares and I'll tell you about my feet, {player}. All ten toes. Well, eight."
		};

		/// <summary>
		/// What the trader and the guard say to a player they know talking to them at a city low on food
		/// </summary>
		internal static readonly string[] LowFoodTraderAnswers =
		{
			"I've been hungry in {home}, {player}, where even the berries fight back. Take what food I've got.",
			"No coin for bread today, {player}. I'll make it back on somebody rich."
		};
		internal static readonly string[] LowFoodGuardAnswers =
		{
			"I gave my lunch to one of your lot, {player}. I'd do it again. I'm starving, but I'd do it again.",
			"Tell them to hold on, {player}. Bad days end. I've seen the end of a lot of them."
		};

		/// <summary>
		/// What the trader says as it puts the first of the food it gives a city low on food in a chest, and on the Harvest
		/// Festival's day
		/// </summary>
		internal static readonly string[] FoodGift =
		{
			"There! Food for the whole street. Some of it's spicy. All of it's spicy.",
			"Help yourselves! What's the use of finding things if you can't give them away?"
		};
		internal static readonly string[] FestivalGift =
		{
			"A feast! Put this out with the rest. If it smokes, that's normal.",
			"My share for the table. In {home}, we'd call this a banquet."
		};

		/// <summary>
		/// What the trader and the guard say to a player they know on the Harvest Festival's day, with the city's stores full
		/// and with them low
		/// </summary>
		internal static readonly string[] FestivalStockedAnswers =
		{
			"All this grew out of the ground, {player}? By itself? Astonishing!",
			"Fireworks, on purpose, that aren't aimed at anyone! I love this city, {player}."
		};
		internal static readonly string[] FestivalLowAnswers =
		{
			"A thin table and good company, {player}. I've had it the other way around. This is better.",
			"Next year you'll need more tables, {player}. I'd put money on it."
		};

		/// <summary>
		/// The talks the trader and the guard start with one of the village's vikings, a line each in turn, the Dvergr first
		/// </summary>
		internal static readonly string[][] TraderTalks =
		{
			new[] { "Pick a crate, {name}. Any crate.", "What have I picked?", "No idea! That's the fun of it." },
			new[] { "This one's from a tomb, {name}. Barely cursed.", "Barely?", "I'd call it a discount." },
			new[] { "Do you know what they'd give for snow in {home}, {name}?", "Nothing. It'd melt.", "I'm working on that part." }
		};
		internal static readonly string[][] GuardTalks =
		{
			new[] { "Anything dangerous live around here, {name}?", "A few things.", "Oh, good. I was getting rusty." },
			new[] { "I pushed that cart through a river, {name}.", "Why not take the bridge?", "There was a bridge?" },
			new[] { "Arm wrestle you for a mead, {name}?", "You'd need a taller bench.", "I'd need a taller everything. Come on!" }
		};

		/// <summary>
		/// The talks the trader and the guard have with each other when both are Dvergr, a line each in turn, the one who
		/// starts it first - the trader's, then the guard's
		/// </summary>
		internal static readonly string[][] TraderPartyTalks =
		{
			new[] { "Did you lock the crates?", "I sat on them. It's the same thing." },
			new[] { "Double or nothing on yesterday's bet?", "You already owe me your boots." },
			new[] { "I heard there's a ruin two valleys over.", "We've got wares to sell.", "The wares can come too." }
		};
		internal static readonly string[][] GuardPartyTalks =
		{
			new[] { "Do you miss the heat?", "Not once.", "Me neither. Not even a bit." },
			new[] { "Next time, you pull the cart.", "Next time, I'll buy a lox.", "You said that last time." },
			new[] { "What do we do if it snows?", "Stand in it, and laugh." }
		};

		/// <summary>
		/// The talks two of a trader's guards have with each other when both are Dvergr, a line each in turn
		/// </summary>
		internal static readonly string[][] FellowGuardTalks =
		{
			new[] { "Race you to that roof.", "Up or down?", "Up. Down's the easy part." },
			new[] { "Has anything tried to bite you yet?", "Not once. Slow day." },
			new[] { "Bet you I spot the first troll.", "I'll take that. What's the stake?", "Loser wrestles it." }
		};

		/// <summary>
		/// The talks one of the village's vikings starts with the trader and with the guard, a line each in turn, the viking
		/// first
		/// </summary>
		internal static readonly string[][] VillagerTraderTalks =
		{
			new[] { "Have you got anything rare, {name}?", "Rare? I've got things that don't have names yet." },
			new[] { "A trader all the way from {home}!", "The only one daft enough! Come and see." },
			new[] { "Where do you find all this, {name}?", "Under things. Behind things. Once, inside a thing." }
		};
		internal static readonly string[][] VillagerGuardTalks =
		{
			new[] { "Have you seen much fighting, {name}?", "Every morning, before breakfast. It's nice to have a lie-in." },
			new[] { "Sit down, {name}, you must be worn out.", "From that cart? It's downhill compared to {home}." }
		};

		/// <summary>
		/// The talks a city's Jarl welcomes the trader with, the Jarl first
		/// </summary>
		internal static readonly string[][] TraderJarlWelcomes =
		{
			new[] { "So you're the trader from {home}. I'm the Jarl of {village}, {name}.", "Jarl! I've got something here that glows. I'll save it for you.", "Is it safe?", "It glows, Jarl." },
			new[] { "Our gates are open to you, {name}. What have you brought us?", "The best of the south, Jarl, and a few things I can't explain.", "Our Merchant will want a look at those." }
		};

		/// <summary>
		/// What the trader and the guard say as they set off
		/// </summary>
		internal static readonly string[] TraderFarewells =
		{
			"Sold a lot, saw a lot! Farewell, {village}!",
			"On we go! I hear there's a village out there I've never been to."
		};
		internal static readonly string[] GuardFarewells =
		{
			"Wheels turning, axe sharp. Come and get us, trolls!",
			"Farewell, {village}! Nobody tried to eat me. Five stars."
		};

		/// <summary>
		/// What the trader says mourning a guard, and a guard mourning the trader or another guard
		/// </summary>
		internal static readonly string[] TraderMourning =
		{
			"All that fire, and it was here you fell, {partner}. I'll name a mountain after you.",
			"You won the last bet, {partner}. I'll pay it by your fire."
		};
		internal static readonly string[] GuardMourning =
		{
			"One more unknown land, {partner}. You always did go first.",
			"I should've been quicker, {partner}. Rest where it's cool."
		};
		internal static readonly string[] FellowGuardMourning =
		{
			"Nobody ran at trouble faster than you, {partner}.",
			"We had one more mountain to climb, {partner}. I'll climb it for you."
		};

		/// <summary>
		/// What the trader and the guard say now and then as a player stands near, as each greets one, and as one walks off
		/// from either
		/// </summary>
		internal static readonly string[] TraderIdleTalk =
		{
			"Curiosities! Relics! Things I found in a hole!",
			"Hot goods from {home}! Well, they were hot when I packed them.",
			"If nobody buys this, I'm keeping it. I half hope nobody buys it.",
			"{village}... I had a good feeling about {village}."
		};
		internal static readonly string[] GuardIdleTalk =
		{
			"All quiet. Suspiciously quiet. Delightfully quiet.",
			"One axle, two wheels, and somehow three of them squeak.",
			"I spy something green. Everything. Everything's green.",
			"I'd give a gemstone for a swim in a cold lake."
		};
		internal static readonly string[] TraderGreets =
		{
			"Step up, step up! No Charred, no refunds!",
			"A shopper! Or a thief. Either way, have a look!"
		};
		internal static readonly string[] GuardGreets =
		{
			"Ho there! You look like you've hit a few things. I like that.",
			"Friend or foe? Say friend, it's been a long day."
		};

		/// <summary>
		/// The lines above only said by a party that came by the road with its cart, which one that came through a city's
		/// portal hub leaves out (see DvergrMerchantSpeech.Keep)
		/// </summary>
		internal static readonly HashSet<string> CartOnly = new HashSet<string>
		{
			"Everything on this cart came out of a ruin, {player}. Some of it was even empty at the time.",
			"Out of {home} and onto the road! You won't find a wider selection, {player}, or a braver one.",
			"I used to fight the Charred, {player}. Now I fight cart wheels. The wheels are winning.",
			"{trader} said there'd be adventure. So far there's been mud. I like mud. It's cool.",
			"I pushed that cart through a river, {name}.",
			"Next time, you pull the cart.",
			"From that cart? It's downhill compared to {home}.",
			"Wheels turning, axe sharp. Come and get us, trolls!",
			"One axle, two wheels, and somehow three of them squeak."
		};

		/// <summary>
		/// The lists above, by the Mistlands Dvergr's list each stands in for
		/// </summary>
		internal static readonly Dictionary<string[], string[]> Lines = new Dictionary<string[], string[]>
		{
			{ GameDvergrSpeech.Introductions, Introductions },
			{ GameDvergrSpeech.AmbassadorIntroductions, AmbassadorIntroductions },
			{ GameDvergrSpeech.Answers, Answers },
			{ TraderSpeech.DvergrTalk, AboutVikings },
			{ ShieldSpeech.DvergrThanks, ShieldThanks },
			{ ShieldSpeech.Thanks, AmbassadorShieldThanks },
			{ EnvoySpeech.DvergrBusy, Busy },
			{ EnvoySpeech.DvergrAnswers, EnvoyAnswers },
			{ EnvoySpeech.DvergrLowFoodAnswers, EnvoyLowFoodAnswers },
			{ EnvoySpeech.DvergrIdleTalk, EnvoyIdleTalk },
			{ EnvoySpeech.DvergrGreets, EnvoyGreets },
			{ EnvoySpeech.DvergrGoodbyes, EnvoyGoodbyes },
			{ EnvoySpeech.DvergrFarewells, EnvoyFarewells },
			{ EnvoySpeech.DvergrGateCalls, GateCalls },
			{ EnvoySpeech.AmbassadorBusy, AmbassadorBusy },
			{ EnvoySpeech.AmbassadorAnswers, AmbassadorAnswers },
			{ EnvoySpeech.AmbassadorLowFoodAnswers, AmbassadorLowFoodAnswers },
			{ EnvoySpeech.AmbassadorIdleTalk, AmbassadorIdleTalk },
			{ EnvoySpeech.AmbassadorGreets, AmbassadorGreets },
			{ EnvoySpeech.AmbassadorGoodbyes, AmbassadorGoodbyes },
			{ EnvoySpeech.AmbassadorFarewells, AmbassadorFarewells },
			{ EnvoySpeech.AmbassadorGateCalls, AmbassadorGateCalls },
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
		/// The talks above, by the Mistlands Dvergr's talks each stands in for
		/// </summary>
		internal static readonly Dictionary<string[][], string[][]> Talks = new Dictionary<string[][], string[][]>
		{
			{ EnvoySpeech.DvergrTalks, EnvoyTalks },
			{ EnvoySpeech.VillagerDvergrTalks, VillagerEnvoyTalks },
			{ EnvoySpeech.VillagerAmbassadorTalks, VillagerAmbassadorTalks },
			{ EnvoySpeech.DvergrGiftTalks, GiftTalks },
			{ EnvoySpeech.MerchantTalks, MerchantTalks },
			{ EnvoySpeech.DealBoth, DealBoth },
			{ EnvoySpeech.DealBought, DealBought },
			{ EnvoySpeech.DealSold, DealSold },
			{ EnvoySpeech.DealNone, DealNone },
			{ EnvoySpeech.DealGiftBought, DealGiftBought },
			{ EnvoySpeech.DealGift, DealGift },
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

		/// <summary>
		/// Gets the lines a Dvergr picks from - the Ashlands' in place of the Mistlands' for one of the Ashlands' Dvergr
		/// </summary>
		/// <param name="lines">The Mistlands Dvergr's lines, or any others, which are left as they are</param>
		/// <param name="ashlands">Whether it's one of the Ashlands' Dvergr (see DvergrNames.IsAshlandsPrefab)</param>
		/// <returns>The lines</returns>
		internal static string[] For(string[] lines, bool ashlands)
		{
			return((ashlands && lines != null && Lines.TryGetValue(lines, out string[] own)) ? own : lines);
		}

		/// <summary>
		/// Gets the talks a Dvergr picks from - the Ashlands' in place of the Mistlands' for one of the Ashlands' Dvergr
		/// </summary>
		/// <param name="talks">The Mistlands Dvergr's talks, or any others, which are left as they are</param>
		/// <param name="ashlands">Whether it's one of the Ashlands' Dvergr (see DvergrNames.IsAshlandsPrefab)</param>
		/// <returns>The talks</returns>
		internal static string[][] For(string[][] talks, bool ashlands)
		{
			return((ashlands && talks != null && Talks.TryGetValue(talks, out string[][] own)) ? own : talks);
		}

		/// <summary>
		/// Gets the lines a PC or NPC Dvergr picks from - the Deep North's for one from there, or the Ashlands' while there
		/// are none (see DeepNorthDvergrSpeech)
		/// </summary>
		/// <param name="lines">The Mistlands Dvergr's lines, or any others, which are left as they are</param>
		/// <param name="home">The index of the biome it's from (see PCDvergr.Home)</param>
		/// <returns>The lines</returns>
		internal static string[] For(string[] lines, int home)
		{
			if (lines != null && PCDvergr.OfDeepNorth(home) && DeepNorthDvergrSpeech.Lines.TryGetValue(lines, out string[] own))
			{
				return(own);
			}
			return(For(lines, PCDvergr.PastMistlands(home)));
		}

		/// <summary>
		/// Gets the talks a PC or NPC Dvergr picks from, the same way
		/// </summary>
		/// <param name="talks">The Mistlands Dvergr's talks, or any others, which are left as they are</param>
		/// <param name="home">The index of the biome it's from (see PCDvergr.Home)</param>
		/// <returns>The talks</returns>
		internal static string[][] For(string[][] talks, int home)
		{
			if (talks != null && PCDvergr.OfDeepNorth(home) && DeepNorthDvergrSpeech.Talks.TryGetValue(talks, out string[][] own))
			{
				return(own);
			}
			return(For(talks, PCDvergr.PastMistlands(home)));
		}
	}
}
