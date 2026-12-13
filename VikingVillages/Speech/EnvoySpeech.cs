using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a Dvergr envoy says (see Envoy) - its Dvergr vikings greeting and answering players and talking with the
	/// village's vikings by their background, its Dvergr chatting and grumbling as the game's Dvergr do, the gift it
	/// leaves and its goodbyes - and
	/// what the village's vikings say about it, to each other and to players, while it's there and for a while after
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them. "{village}" is the village
	/// visited, "{player}" the player spoken to, "{other}" one of the village's vikings who isn't in the talk, and
	/// "{envoy}" one of the envoy's Dvergr vikings, "{jarl}" the first name of the city's Jarl the Ambassador keeps with
	/// - a line with one of them that has nothing to fill it in is left out.
	/// "{name}" in a talk is the one spoken to, and is left out, with the comma before or after it, when that's one of
	/// the Dvergr, who go by no name (see Address). A line starting with "{mistlands}" or "{ashlands}" - a talk's first
	/// line, for the whole talk - is only said by or about an envoy from that biome, and one starting with "{firemage}",
	/// "{icemage}" or "{supportmage}" only by a mage of that kind (see WithMage), and the mark is left out of it
	/// </remarks>
	internal static class EnvoySpeech
	{
		/// <summary>
		/// The tokens a line is filled in at as it's picked, and the one a talk's line is filled in at as it's said
		/// </summary>
		internal const string VillageToken = "{village}";
		internal const string PlayerToken = "{player}";
		internal const string OtherToken = "{other}";
		internal const string EnvoyToken = "{envoy}";
		internal const string JarlToken = "{jarl}";
		internal const string NameToken = "{name}";

		/// <summary>
		/// The marks of a line only said by or about an envoy from the Mistlands, and from the Ashlands
		/// </summary>
		internal const string MistlandsMark = "{mistlands}";
		internal const string AshlandsMark = "{ashlands}";

		/// <summary>
		/// The marks of a line only said by a fire, an ice and a support mage, and the prefab of each
		/// </summary>
		internal const string FireMageMark = "{firemage}";
		internal const string IceMageMark = "{icemage}";
		internal const string SupportMageMark = "{supportmage}";
		private const string FireMagePrefab = "DvergerMageFire";
		private const string IceMagePrefab = "DvergerMageIce";
		private const string SupportMagePrefab = "DvergerMageSupport";

		/// <summary>
		/// How likely a talk two of the village's vikings have is about the envoy, and what a viking of the village says
		/// to a player talking to it
		/// </summary>
		internal const float VillageTalkChance = 0.4f;
		internal const float VillageAnswerChance = 0.3f;

		/// <summary>
		/// The tokens filled in as a line is picked, and the marks of the biome and the mage it's said for, left out
		/// </summary>
		private static readonly Regex Tokens = new Regex("\\{(?:village|player|other|envoy|jarl|mistlands|ashlands|firemage|icemage|supportmage)\\}");

		/// <summary>
		/// What a Dvergr viking of the envoy says greeting a player it doesn't know yet, by its background - a former
		/// villager, an old friend, and one back among vikings - its name given after it (see VikingSpeech.Introduce)
		/// </summary>
		internal static readonly string[][] FirstGreetings =
		{
			new[]
			{
				"Hail, stranger! I used to live here, you know. Before your time.",
				"Hail! Back in {village} at last. And who are you?",
				"Well met! Don't mind me - I'm only home for the day."
			},
			new[]
			{
				"Hail, stranger! I come along whenever the Dvergr visit {village}.",
				"Well met! A friend of the village, me. And you?",
				"Hail! New to {village}? I've been coming here for years."
			},
			new[]
			{
				"{mistlands}Hail! Viking faces, at last. Years in the mist, you know.",
				"{ashlands}Hail! Viking faces, at last. Years at the Dvergr's tower, you know.",
				"Well met, stranger! Forgive me - I've not seen this many Vikings in an age.",
				"Hail! The Dvergr brought me along. They grumble a lot, but they mean well."
			}
		};

		/// <summary>
		/// What a Dvergr viking of the envoy says greeting a player it knows
		/// </summary>
		internal static readonly string[] Greetings =
		{
			"{player}! Good to see you in {village}.",
			"Hail, {player}! The Dvergr brought me along this time.",
			"{player}! Still here? Good, good."
		};

		/// <summary>
		/// What a Dvergr viking of the envoy says to a player it knows talking to it, by its background
		/// </summary>
		internal static readonly string[][] Answers =
		{
			new[]
			{
				"It's good to be back, {player}. {village} hasn't changed a bit.",
				"I left {village} to work for the Dvergr. Best pay, worst food.",
				"How is {other} doing, {player}? We go back a long way.",
				"Ah, I've missed a good mead. The Dvergr brew theirs from mushrooms.",
				"My old bed's still in one of these houses. Someone else sleeps in it now."
			},
			new[]
			{
				"Every time the Dvergr come to {village}, I come along. Wouldn't miss it, {player}.",
				"How is {other} doing, {player}? I meant to ask last time.",
				"Ah, I've missed a good mead. Don't tell the Dvergr.",
				"The Dvergr say {village} bakes the best bread they've had. They only say it once a visit."
			},
			new[]
			{
				"It's good to be among Vikings again, {player}. The Dvergr only laugh at their own jokes.",
				"Ah, I've missed a good mead. Years of mushroom brew, {player}.",
				"I've heard of {other}. How is {other} doing?",
				"I'd almost forgotten how loud a village fire is. I like it.",
				"The Dvergr can grumble about the damp for an hour, {player}. I've grown to like it."
			}
		};

		/// <summary>
		/// The talks a Dvergr viking of the envoy starts with one of the village's vikings, by its background, a line each
		/// in turn
		/// </summary>
		internal static readonly string[][][] VikingTalks =
		{
			new[]
			{
				new[] { "It's good to be back, {name}!", "{name}? Is that really you?", "Older and grayer, but it's me." },
				new[] { "How is {other} doing, {name}?", "Same as ever. Still snores through the watch.", "Ha! Some things never change." },
				new[] { "Ah, I've missed a good mead, {name}.", "There's a barrel with your name on it.", "Then I'll stay till the afternoon." },
				new[] { "Does {other} still burn the bread, {name}?", "Every morning.", "Ha! It's good to be home." }
			},
			new[]
			{
				new[] { "Good to see you again, {name}!", "And you, {name}! Back with the Dvergr?", "Wherever they go, I go." },
				new[] { "How is {other} doing, {name}?", "Well enough. Ask for yourself.", "I will, before we go." },
				new[] { "Ah, I've missed a good mead, {name}.", "We saved some for you, like last time.", "That's why I keep coming back." }
			},
			new[]
			{
				new[] { "{mistlands}It's good to be back among Vikings, {name}.", "How long were you in the mist?", "Long enough to forget the taste of mead." },
				new[] { "{ashlands}It's good to be back among Vikings, {name}.", "How long were you at the Dvergr's tower?", "Long enough to forget the taste of mead." },
				new[] { "I've heard of {other}. How is {other} doing, {name}?", "Fine, last I saw.", "Good. I'd like to meet {other} before we go." },
				new[] { "Ah, I've missed a good mead, {name}.", "Then you've come to the right village.", "So I hear." }
			}
		};

		/// <summary>
		/// The talks one of the village's vikings starts with a Dvergr viking of the envoy, by the Dvergr viking's
		/// background, a line each in turn
		/// </summary>
		internal static readonly string[][][] VillagerVikingTalks =
		{
			new[]
			{
				new[] { "{name}! You came back!", "Only for the day, {name}. The Dvergr keep me busy." },
				new[] { "Do you miss {village}, {name}?", "Every day. Mostly the mead." },
				new[] { "{other} will want to see you, {name}.", "And I want to see {other}!" }
			},
			new[]
			{
				new[] { "Back again, {name}?", "I wouldn't miss it, {name}." },
				new[] { "Still working for the Dvergr, {name}?", "Still. They pay in black metal now." }
			},
			new[]
			{
				new[] { "Welcome to {village}, {name}!", "Thank you, {name}. It's good to see Vikings again." },
				new[] { "{mistlands}What's it like, living with the Dvergr?", "Misty. And they complain about everything." },
				new[] { "{ashlands}What's it like, living with the Dvergr?", "Hot. Their forges never cool, and they complain about the heat all day." }
			}
		};

		/// <summary>
		/// The talks one of the envoy's Dvergr starts with one of the village's vikings, a line each in turn
		/// </summary>
		internal static readonly string[][] DvergrTalks =
		{
			new[] { "That's a good fire you keep. Warm as a forge, nearly.", "Thank you! We keep it going all day.", "Good. A cold hearth is a sad thing." },
			new[] { "Is there any mead about? Asking for the whole envoy.", "In the house - help yourself!", "Ha! Later, maybe. Business first, apparently." },
			new[] { "Wooden houses... Don't they burn down rather easily?", "We keep water handy.", "Keep a lot of it, if I were you." },
			new[] { "You've got strong arms. Ever thought about taking up mining?", "Thank you? I think?", "It was a compliment. Mostly." },
			new[] { "Got any copper to spare? We'd pay you fairly.", "Not to spare, sorry.", "Pity. Ask me again next visit." },
			new[] { "The forges of Nidavellir never cooled, you know. I miss them some days.", "Is that where the Dvergr come from?", "Long ago. Before the way home was lost." },
			new[] { "Is it always this loud in your village?", "You get used to it.", "I very much doubt that." },
			new[] { "{mistlands}I do miss the mist. You can't see a thing in it, but that's half the charm.", "We like seeing where we're going.", "Strange folk, you Vikings." },
			new[] { "{ashlands}Your walls look a bit thin to me. The Charred would have them down in an afternoon.", "They've kept us safe so far.", "So far. Mark my words." }
		};

		/// <summary>
		/// The talks a city's envoy's mages start with the Jarl in the Jarl's house, and with the Merchant in their shop, a
		/// line each in turn
		/// </summary>
		internal static readonly string[][] JarlTalks =
		{
			new[] { "Your walls are good stone, Jarl. Not bad at all, for Vikings.", "We built them to last.", "Last? Give them a few centuries, then we'll talk." },
			new[] { "{mistlands}The mist keeps growing, and the seekers with it. We could use a few friends.", "Then our gates are open to you, if you need them.", "Good. I'll tell the others. They'll grumble, but they'll be glad." },
			new[] { "This mead of yours is strong stuff. My head's spinning already.", "The finest in the land.", "The second finest. But don't tell your Brewer I said so." },
			new[] { "We could use more copper, Jarl. A great deal more copper.", "We'll send what we can spare.", "Spare a bit more than that, and we'll get along fine." },
			new[] { "Your city's grown since I was here last. Must be all the shouting.", "And growing, with friends like the Dvergr.", "Friends, is it? Well. I suppose we are." }
		};

		/// <summary>
		/// The talks the envoy's Ambassador starts with the Jarl in the Jarl's house - formally, as the one who speaks for
		/// the Dvergr, where the other mages chat as the game's Dvergr do
		/// </summary>
		internal static readonly string[][] AmbassadorTalks =
		{
			new[] { "Your walls are good stone, Jarl {name}. Well laid, too.", "We built them to last.", "So do we. Some of ours have stood a thousand years. Give yours time." },
			new[] { "{mistlands}The mist spreads, Jarl {name}, and the seekers with it. We lost a mine to them not long ago.", "Then our gates are open to you, if you need them.", "The Dvergr will remember that." },
			new[] { "{ashlands}The Charred grow bolder, Jarl {name}. Our tower stands, but it takes work to keep it.", "Then our gates are open to you, if you need them.", "The Dvergr will remember that." },
			new[] { "Your mead is strong, Jarl {name}. Stronger than I was warned.", "The finest in the land.", "The second finest. But I would gladly drink it again." },
			new[] { "Trade between us does well, Jarl {name}. More copper would do better.", "We'll send what we can spare.", "Good. Then we will send more of ours in return." },
			new[] { "Your city has grown since we last came, Jarl {name}.", "And growing, with friends like the Dvergr.", "Friends. Yes. My elders would agree, though they would not say it." },
			new[] { "The treaty holds, Jarl {name}. My elders send their greetings.", "Send ours back to them, with our thanks.", "I will. They will pretend not to be pleased." }
		};

		/// <summary>
		/// The talks about the cold a city's envoy's mages start with the Jarl when the Jarl is an Elsa, besides the others
		/// - the Ambassador's formal, the other mage's chattier (see JarlTalksFor)
		/// </summary>
		internal static readonly string[][] AmbassadorElsaTalks =
		{
			new[] { "{firemage}I am a fire mage, Jarl {name}, and still my hands are cold in your hall.", "The cold never bothered me anyway.", "It bothers me. I will wear my furs next time." },
			new[] { "{icemage}I work with ice myself, Jarl {name}, and even I find your hall cold.", "The cold never bothered me anyway.", "Then we have that in common. My elders will be surprised." },
			new[] { "{supportmage}I can mend a wound, Jarl {name}, but not frostbite. Your hall worries me.", "The cold never bothered me anyway.", "Good. Then I will save my craft for your guards." },
			new[] { "There is frost on your windows, Jarl {name}, and the sun is high. Is that your doing?", "Sometimes it gets away from me.", "Then I will stand nearer the fire." },
			new[] { "{mistlands}Our mist is damp, Jarl {name}. Your cold is something else again.", "You get used to it.", "The Dvergr do not get used to things. We endure them." },
			new[] { "{ashlands}After the Ashlands, I thought I would welcome the cold. I was wrong.", "You get used to it.", "The Dvergr do not get used to things. We endure them." }
		};
		internal static readonly string[][] ElsaJarlTalks =
		{
			new[] { "Is it just me, or is it cold in here?", "Is it? I hadn't noticed.", "We noticed. Our beards noticed." },
			new[] { "Is that snow? Indoors?", "Sorry. It happens sometimes.", "Well, could it happen a bit less, please?" },
			new[] { "Could someone throw another log on the fire? Or five?", "The cold never bothered me anyway.", "It bothers us. Very much." }
		};

		/// <summary>
		/// Gets the talks a city's envoy's mage starts with the Jarl - the Ambassador's own or the other mage's, with
		/// those about the cold among them when the Jarl is an Elsa
		/// </summary>
		/// <param name="ambassador">Whether it's the Ambassador</param>
		/// <param name="elsa">Whether the Jarl is an Elsa (see VikingNames.IsElsa)</param>
		/// <returns>The talks</returns>
		internal static string[][] JarlTalksFor(bool ambassador, bool elsa)
		{
			string[][] talks = (ambassador ? AmbassadorTalks : JarlTalks);
			if (!elsa)
			{
				return(talks);
			}
			List<string[]> all = new List<string[]>(talks);
			all.AddRange(ambassador ? AmbassadorElsaTalks : ElsaJarlTalks);
			return(all.ToArray());
		}

		internal static readonly string[][] MerchantTalks =
		{
			new[] { "Your prices are a bit steep, aren't they?", "For the Dvergr, a fair price. Always.", "Now that's more like it." },
			new[] { "How much copper and tin could you sell us?", "As much as you can carry.", "Careful. We can carry a great deal." },
			new[] { "Would you buy black metal, if we brought some?", "Gladly, at a good price.", "We'll see what the elders say." },
			new[] { "Are those scales honest? Only asking.", "Weighed true, every one.", "We'll check anyway. No offense." }
		};

		/// <summary>
		/// What a mage keeping with a city's Merchant and the Merchant say as they strike their deal (see
		/// CityEnvoyTrade), a line each in turn, the mage first - when the Dvergr bought and sold, only bought, only sold,
		/// and when there was nothing to trade
		/// </summary>
		internal static readonly string[][] DealBoth =
		{
			new[] { "We'll buy your wood and food, and you'll buy ours. Fair?", "A trade both ways. I like it.", "Good. The elders will be pleased." },
			new[] { "Our goods for yours, then. That's how it's done.", "Done. Shake on it?", "We usually just nod. But go on, then." }
		};
		internal static readonly string[][] DealBought =
		{
			new[] { "You've got plenty here. We'll take it off your hands.", "Then let's weigh it out.", "Fairly, mind. We'll be watching." },
			new[] { "Good stuff, this. Here's your coin.", "Pleasure doing business.", "The pleasure's ours. Mostly." }
		};
		internal static readonly string[][] DealSold =
		{
			new[] { "We've brought arrows, food and marble. Interested?", "We'll take all we need.", "Coin first, if you don't mind." },
			new[] { "Dvergr goods are the best you'll find anywhere.", "And priced like it. Still, I'll take them.", "Wise. Very wise." }
		};
		internal static readonly string[][] DealNone =
		{
			new[] { "Nothing to trade this time?", "Not today, I'm afraid.", "Ah, well. Next time, then." }
		};

		/// <summary>
		/// What a city's Jarl says waiting at the gate on the morning a Dvergr envoy is expected
		/// </summary>
		internal static readonly string[] JarlAwaits =
		{
			"The Dvergr are expected today. I'll greet them myself.",
			"An envoy from the Dvergr comes this morning. Keep the gate clear.",
			"The Dvergr should be here soon. Best not keep them waiting."
		};

		/// <summary>
		/// The talks one of the village's vikings starts with one of the envoy's Dvergr, a line each in turn
		/// </summary>
		internal static readonly string[][] VillagerDvergrTalks =
		{
			new[] { "Welcome to {village}, friend!", "Thank you kindly. Åtett, as we say." },
			new[] { "{mistlands}How are things in the mist?", "Damp. And the seekers are worse than ever." },
			new[] { "{ashlands}How are things at your tower?", "Hot. Always hot. I've forgotten what shivering feels like." },
			new[] { "Is it true you live underground?", "Most of us. It's cozy down there, once you get used to the dark.", "Fair enough." },
			new[] { "Would you like some bread?", "I wouldn't say no... Oh, that's good bread." },
			new[] { "That's a fine lantern you have.", "It is, isn't it? And no, it's not for sale." },
			new[] { "What brings the Dvergr to {village}?", "Talk, trade, and your mead, if I'm honest.", "Mostly the mead?", "Mostly the mead." }
		};

		/// <summary>
		/// The talks one of the village's vikings starts with the envoy's Ambassador, who answers formally
		/// </summary>
		internal static readonly string[][] VillagerAmbassadorTalks =
		{
			new[] { "Welcome to {village}, friend!", "Thank you. Jarl {jarl} has made us very welcome." },
			new[] { "{mistlands}How are things in the mist?", "Damp, and the seekers are many. But we hold." },
			new[] { "{ashlands}How are things at your tower?", "Hot, and the Charred are many. But we hold." },
			new[] { "Is it true you live underground?", "Most of us. Stone keeps out the cold and the noise.", "Fair enough." },
			new[] { "What brings the Dvergr to {village}?", "Trade, and the treaty with Jarl {jarl}. And your mead, I will admit." }
		};

		/// <summary>
		/// The talks the envoy's giver has with one of the village's vikings as it hands over the gift - a Dvergr
		/// viking's, and one of the Dvergr's
		/// </summary>
		internal static readonly string[][] VikingGiftTalks =
		{
			new[] { "A gift from the Dvergr, {name}. For {village}.", "From the Dvergr? We're honored.", "Put it somewhere safe." },
			new[] { "The Dvergr want you to have this, {name}.", "Thank them for us!", "I'll try. They don't like thanks." }
		};
		internal static readonly string[][] DvergrGiftTalks =
		{
			new[] { "Here, this is for you. A gift from the Dvergr.", "For us? Thank you, friend!", "Don't make a fuss, now. It's only polite." },
			new[] { "Take this, with the elders' compliments.", "That's very kind!", "Kind? You'll owe us mead next time." }
		};

		/// <summary>
		/// What a Dvergr viking of the envoy and one of its Dvergr say as the envoy sets off
		/// </summary>
		internal static readonly string[] VikingFarewells =
		{
			"Time to go. Farewell, {village}!",
			"The Dvergr are leaving, so I'm leaving. Farewell!",
			"Save me some mead for next time!"
		};
		internal static readonly string[] DvergrFarewells =
		{
			"Right, that's us off. Farewell!",
			"Time to head home. Thanks for the mead!",
			"Tettå! We'll be back, mark my words."
		};

		/// <summary>
		/// What the envoy's Ambassador says as the envoy sets off
		/// </summary>
		internal static readonly string[] AmbassadorFarewells =
		{
			"Our business is done. Farewell, {village}.",
			"Tell Jarl {jarl} the Dvergr are pleased. Farewell.",
			"Until the next visit. Keep the mead waiting for us."
		};

		/// <summary>
		/// What one of the envoy's Dvergr says to a player talking to it, and when it's in a fight
		/// </summary>
		internal static readonly string[] DvergrAnswers =
		{
			"Oh, hello again, {player}.",
			"What is it, {player}? I'm on envoy business, you know. Very important.",
			"{village} isn't half bad. Loud, mind you, but not half bad.",
			"Your fires burn nice and hot here. Good for the knees.",
			"Is there any mead left? Asking for the whole envoy.",
			"Got any copper to spare? Tin, maybe? We'd pay fairly. Fairly-ish.",
			"You lot have strong arms. Ever thought of mining for a living?",
			"Don't mind me, I'm only admiring your woodwork. Odd stuff, wood.",
			"We'll be gone by the afternoon. Don't look so relieved.",
			"Ever heard of Nidavellir, {player}? Finest halls in all the realms. Not that any of us will see them again.",
			"{mistlands}I do miss the mist. Everything here is so... visible.",
			"{ashlands}Keep your blade sharp, {player}. The Charred won't stay south forever."
		};
		internal static readonly string[] DvergrBusy =
		{
			"Not now, can't you see we're fighting?",
			"Later! Fight first, chat after!"
		};

		/// <summary>
		/// What the envoy's Ambassador says to a player talking to it, and when it's in a fight - formally, as the one who
		/// speaks for the Dvergr
		/// </summary>
		internal static readonly string[] AmbassadorAnswers =
		{
			"Greetings, {player}. I speak for the Dvergr in {village}.",
			"Jarl {jarl} and I have much to discuss, {player}. Another time, perhaps.",
			"{village} treats us well. I will tell my elders so.",
			"You want to know what the Dvergr think of you? Ask me again in a hundred years.",
			"Jarl {jarl} drives a hard bargain. I respect that.",
			"Hm. You hold that weapon like you know how to use it. Good.",
			"My elders still keep the old maps of Nidavellir, {player}. Whether they hope to use them, they will not say.",
			"{mistlands}The mist grows, {player}. Your people should be ready for it.",
			"{ashlands}The Charred will not stay in the south forever, {player}. Be ready."
		};
		internal static readonly string[] AmbassadorBusy =
		{
			"Not now, {player} - stand with us!",
			"Later! First we deal with this."
		};

		/// <summary>
		/// What one of the envoy's Dvergr says now and then to a player standing near, as it greets one coming close and as
		/// one walks off - in place of the game's own lines, which are for the Dvergr's mines and the wilds (see
		/// DvergrTalk)
		/// </summary>
		internal static readonly string[] DvergrIdleTalk =
		{
			"So many wooden walls. Does nobody here worry about fire?",
			"That was a long walk. I hope the mead is worth it.",
			"Something smells good. Someone's cooking, and I want to know who.",
			"{village} is a busy place. Do Vikings ever stop shouting?",
			"There's too much sky up here. It makes my head spin.",
			"Envoy work is slow work. Lots of nodding.",
			"No mines anywhere? How do they live like this?",
			"I wonder what the elders will make of this place...",
			"A bit of sun on my face... Don't tell the others I liked it.",
			"Nidavellir had halls like these. Well, bigger. And stone. And underground. So not much like these at all.",
			"I wonder if anyone in Nidavellir still remembers us...",
			"{mistlands}No mist at all here. I feel like everyone can see me.",
			"{mistlands}The air's so clear you can see for miles. Unsettling, really.",
			"{ashlands}Ah, cool air! My beard could weep.",
			"{ashlands}No ash, no Charred, no lava. What do they even do for fun around here?"
		};
		internal static readonly string[] DvergrGreets =
		{
			"Åtett! Hello there, Viking.",
			"Oh, hello. Do you live here?",
			"Greetings from the Dvergr!",
			"Who goes there? Oh, it's just a Viking."
		};
		internal static readonly string[] DvergrGoodbyes =
		{
			"Off you go, then.",
			"Farewell, Viking.",
			"Tettå. Until next visit.",
			"Mind how you go out there."
		};

		/// <summary>
		/// The same for the envoy's Ambassador, said formally
		/// </summary>
		internal static readonly string[] AmbassadorIdleTalk =
		{
			"{village} has grown since our last visit.",
			"Jarl {jarl} keeps a fine hall. My elders will want to hear of it.",
			"Wood burns. I would have built in stone. Still, it is a fine city.",
			"A long road from home, but a friendly one at the end of it.",
			"So many Vikings, and all of them talking at once.",
			"In Nidavellir, an envoy was met with horns and banners. Here, with mead. I find I prefer the mead.",
			"{mistlands}No mist here. I can see every roof in the city. Strange.",
			"{ashlands}The air is cool here. My beard is grateful."
		};
		internal static readonly string[] AmbassadorGreets =
		{
			"Greetings. I am the Dvergr Ambassador.",
			"Well met, Viking.",
			"Ah, one of the city's folk. Greetings."
		};
		internal static readonly string[] AmbassadorGoodbyes =
		{
			"Safe roads to you.",
			"Farewell. We will speak again.",
			"Go well."
		};

		/// <summary>
		/// What a Dvergr viking of the envoy says as it leaves at once, another of the envoy having died
		/// </summary>
		internal static readonly string[] LostLines =
		{
			"We're leaving. The Dvergr won't stay where one of theirs fell.",
			"{mistlands}Back to the mist. This visit is over.",
			"{ashlands}Back to the tower. This visit is over."
		};

		/// <summary>
		/// The talks two of the village's vikings have about the envoy while it's there, and once it has left
		/// </summary>
		internal static readonly string[][] VisitingTalks =
		{
			new[] { "{mistlands}The Dvergr have come to {village}!", "I saw. An envoy, all the way from the mist." },
			new[] { "{ashlands}The Dvergr have come to {village}!", "I saw. An envoy, all the way from their tower." },
			new[] { "{envoy} came with the Dvergr!", "I saw. Looks well, too." },
			new[] { "What do you think the Dvergr want?", "Mead, by the look of them." },
			new[] { "Keep your voice down - the Dvergr don't like noise.", "In our own village?" }
		};
		internal static readonly string[][] VisitedTalks =
		{
			new[] { "It's quiet without the Dvergr.", "Quiet is how they'd like it." },
			new[] { "I miss {envoy} already.", "Maybe next time the Dvergr come." },
			new[] { "Do you think the Dvergr liked {village}?", "They only grumbled about the noise twice. I think that's good." }
		};

		/// <summary>
		/// What one of the village's vikings says to a player about the envoy while it's there, and once it has left
		/// </summary>
		internal static readonly string[] VisitingAnswers =
		{
			"The Dvergr have sent an envoy, {player}. Mind your manners.",
			"{envoy} came with the Dvergr, {player}. Go and say hello.",
			"The Dvergr are visiting, {player}. Grumpy folk, but friendly enough."
		};
		internal static readonly string[] VisitedAnswers =
		{
			"You missed the Dvergr envoy, {player}. Grumblers, the lot of them, but good company.",
			"{envoy} was here with the Dvergr, {player}. I hope they come back soon."
		};

		/// <summary>
		/// Gathers what the lines are filled in with as they're picked
		/// </summary>
		/// <param name="player">The player's name, or ""</param>
		/// <param name="village">The village's name, or ""</param>
		/// <param name="other">One of the village's vikings who isn't in the talk, or ""</param>
		/// <param name="envoy">One of the envoy's Dvergr vikings, or ""</param>
		/// <param name="ashlands">Whether the envoy comes from the Ashlands rather than the Mistlands</param>
		/// <returns>The values, by token, with the mark of the envoy's biome given something so its lines fit</returns>
		internal static Dictionary<string, string> Values(string player, string village, string other, string envoy, bool ashlands)
		{
			return(new Dictionary<string, string>
			{
				{ PlayerToken, player ?? "" },
				{ VillageToken, village ?? "" },
				{ OtherToken, other ?? "" },
				{ EnvoyToken, envoy ?? "" },
				{ MistlandsMark, (ashlands ? "" : MistlandsMark) },
				{ AshlandsMark, (ashlands ? AshlandsMark : "") }
			});
		}

		/// <summary>
		/// Adds the mark of the kind of mage saying the lines to the values they're filled in with, so lines marked for it
		/// fit and those marked for the other kinds don't
		/// </summary>
		/// <param name="values">The values, by token</param>
		/// <param name="prefab">The prefab of the one saying them</param>
		/// <returns>The same values</returns>
		internal static Dictionary<string, string> WithMage(Dictionary<string, string> values, string prefab)
		{
			values[FireMageMark] = ((prefab == FireMagePrefab) ? FireMageMark : "");
			values[IceMageMark] = ((prefab == IceMagePrefab) ? IceMageMark : "");
			values[SupportMageMark] = ((prefab == SupportMagePrefab) ? SupportMageMark : "");
			return(values);
		}

		/// <summary>
		/// Checks whether a token is the mark of the biome or the kind of mage a line is said for, which is left out of
		/// it
		/// </summary>
		/// <param name="token">The token</param>
		/// <returns>True when it is</returns>
		private static bool IsMark(string token)
		{
			return(token == MistlandsMark || token == AshlandsMark || token == FireMageMark || token == IceMageMark || token == SupportMageMark);
		}

		/// <summary>
		/// Checks whether every token a line holds has something to fill it in
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="values">The values, by token</param>
		/// <returns>True when it does</returns>
		internal static bool Fits(string line, Dictionary<string, string> values)
		{
			foreach (string token in TokensOf(line))
			{
				if (!values.TryGetValue(token, out string value) || value.Length == 0)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// The tokens each line holds, found once for each - the lines are the same few written ones every time
		/// </summary>
		private static readonly Dictionary<string, string[]> lineTokens = new Dictionary<string, string[]>();

		/// <summary>
		/// Finds the tokens a line holds, remembering them for the next time it's looked at
		/// </summary>
		/// <param name="line">The line, as it's written</param>
		/// <returns>The tokens, in the order they come in</returns>
		internal static string[] TokensOf(string line)
		{
			if (lineTokens.TryGetValue(line, out string[] known))
			{
				return(known);
			}
			MatchCollection matches = Tokens.Matches(line);
			string[] tokens = new string[matches.Count];
			for (int i = 0; i < matches.Count; i++)
			{
				tokens[i] = matches[i].Value;
			}
			lineTokens[line] = tokens;
			return(tokens);
		}

		/// <summary>
		/// Fills in a line's tokens in one pass, so a name that reads like a token is said as it was given, leaving
		/// "{name}" for Address and leaving out the mark of the biome or the mage it's said for
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="values">The values, by token</param>
		/// <returns>The line</returns>
		internal static string Fill(string line, Dictionary<string, string> values)
		{
			return(Tokens.Replace(line, (Match token) => (IsMark(token.Value) ? "" : (values.TryGetValue(token.Value, out string value) ? value : token.Value))));
		}

		/// <summary>
		/// Picks one of the lines that fit at random and fills it in
		/// </summary>
		/// <param name="lines">The lines</param>
		/// <param name="values">The values, by token</param>
		/// <returns>The line, or null when none fits</returns>
		internal static string Pick(string[] lines, Dictionary<string, string> values)
		{
			List<string> fitting = new List<string>(lines).FindAll((string line) => Fits(line, values));
			return((fitting.Count > 0) ? Fill(LineMemory.Choose(fitting), values) : null);
		}

		/// <summary>
		/// Fills in every line that fits, for a list the game picks from itself
		/// </summary>
		/// <param name="lines">The lines</param>
		/// <param name="values">The values, by token</param>
		/// <returns>The lines that fit, filled in</returns>
		internal static List<string> FillAll(string[] lines, Dictionary<string, string> values)
		{
			List<string> filled = new List<string>();
			foreach (string line in lines)
			{
				if (Fits(line, values))
				{
					filled.Add(Fill(line, values));
				}
			}
			return(filled);
		}

		/// <summary>
		/// Picks one of the talks every line of which fits at random, by its lines as they're written, and fills in only
		/// that one, but for "{name}"
		/// </summary>
		/// <param name="talks">The talks</param>
		/// <param name="values">The values, by token</param>
		/// <returns>The talk, or null when none fits</returns>
		internal static string[] PickTalk(string[][] talks, Dictionary<string, string> values)
		{
			List<string[]> fitting = new List<string[]>();
			foreach (string[] talk in talks)
			{
				if (System.Array.TrueForAll(talk, (string line) => Fits(line, values)))
				{
					fitting.Add(talk);
				}
			}
			if (fitting.Count == 0)
			{
				return(null);
			}
			string[] picked = LineMemory.Choose(fitting, VikingSpeech.FirstLine);
			return(System.Array.ConvertAll(picked, (string line) => Fill(line, values)));
		}

		/// <summary>
		/// Fills in "{name}" in a talk's line with the name of the one spoken to - or leaves it out, with the comma before
		/// or after it, for one with no name, starting the line with a capital
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="listener">The name of the one spoken to, or ""</param>
		/// <returns>The line</returns>
		internal static string Address(string line, string listener)
		{
			if (listener.Length > 0)
			{
				return(line.Replace(NameToken, listener));
			}
			line = line.Replace(", " + NameToken, "").Replace(NameToken + ", ", "").Replace(NameToken + "? ", "").Replace(NameToken + "! ", "").Replace(NameToken, "").Trim();
			if (line.Length > 0)
			{
				line = char.ToUpperInvariant(line[0]) + line.Substring(1);
			}
			return(line);
		}

		/// <summary>
		/// Picks a list by a Dvergr viking's background, the first for one out of range
		/// </summary>
		/// <param name="lists">The lists, one for each background</param>
		/// <param name="background">The background (see Envoy.FormerVillager, OldFriend and BackAmongVikings)</param>
		/// <returns>The list</returns>
		internal static T ByBackground<T>(T[] lists, int background)
		{
			return(lists[Mathf.Clamp(background, 0, lists.Length - 1)]);
		}

		/// <summary>
		/// Picks a greeting of a Dvergr viking of the envoy for a player - by name for one it knows, and by its background
		/// as a stranger otherwise, giving its own name
		/// </summary>
		/// <param name="background">Its background</param>
		/// <param name="known">Whether it knows the player</param>
		/// <param name="self">Its own name, or ""</param>
		/// <param name="values">The values, by token</param>
		/// <returns>The line</returns>
		internal static string Greeting(int background, bool known, string self, Dictionary<string, string> values)
		{
			if (known)
			{
				return(Pick(Greetings, values) ?? "");
			}
			return(VikingSpeech.Introduce(Pick(ByBackground(FirstGreetings, background), values) ?? "", self));
		}

		/// <summary>
		/// Picks what a Dvergr viking of the envoy says to a player it knows talking to it, by its background
		/// </summary>
		/// <param name="background">Its background</param>
		/// <param name="values">The values, by token</param>
		/// <returns>The line, or null when none fits</returns>
		internal static string Answer(int background, Dictionary<string, string> values)
		{
			return(Pick(ByBackground(Answers, background), values));
		}
	}
}
