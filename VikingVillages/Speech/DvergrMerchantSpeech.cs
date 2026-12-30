using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What a wandering trader who's an NPC Dvergr or a guard who's a PC Dvergr says, chatting and grumbling the way the
	/// game's own Dvergr do - answering players about the road, the trade and the cart, and about a city's hard times and
	/// Harvest Festival, giving a city low on food its food, talking with the village's vikings and the other of its
	/// party, mourning it and saying goodbye (see VillageLife.DvergrOfParty). A trader hears about its likeness to Haldor
	/// or Hildir now and then. What the village's vikings say about the party is the same as for a
	/// party of vikings (see MerchantSpeech). One from the Ashlands or the Deep North says its own lines in place of these
	/// (see AshlandsDvergrSpeech and DeepNorthDvergrSpeech)
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them. The lines are filled in the way a
	/// viking merchant's are (see MerchantSpeech.Values), and "{name}" in a talk is the one spoken to, left out when
	/// that's one of the Dvergr, who goes by no name to the vikings (see EnvoySpeech.Address). It tells a player its name
	/// the first time they talk to it, as the game's Dvergr do anywhere (see DvergrTalk.Introduce)
	/// </remarks>
	internal static class DvergrMerchantSpeech
	{
		/// <summary>
		/// What the trader says to a player it knows talking to it, besides opening its wares
		/// </summary>
		internal static readonly string[] MerchantAnswers =
		{
			"All the way from {home} with that cart, {player}. My knees have opinions about it.",
			"Fair prices, {player}. I pay what I ask. The Dvergr don't haggle.",
			"Treasure? Bring it here. Shiny things deserve someone who appreciates them.",
			"{guard} keeps the wolves off the cart. And the hagglers. Mostly the hagglers.",
			"Wood walls, wood roofs, wood everything. And you wonder why I sell you stone.",
			"I trade with Vikings because you buy anything. And you pay. Eventually.",
			"Ale's the one thing I don't sell, {player}. I drink the stock."
		};

		/// <summary>
		/// What a trader wearing Haldor's model and one wearing Hildir's say to a player they know, now and then, besides
		/// the trader's other answers
		/// </summary>
		internal static readonly string[] HaldorAnswers =
		{
			"Haldor? Everyone says that. A cousin on my mother's side. Same nose.",
			"No, I don't live in a forest, {player}. That's Haldor."
		};
		internal static readonly string[] HildirAnswers =
		{
			"Hildir? Everyone says that. Second cousin. I keep better track of my chests.",
			"No, {player}, I haven't lost any chests. That's Hildir."
		};

		/// <summary>
		/// What the trader says to a player talking to it while it's in danger, in place of opening its wares
		/// </summary>
		internal static readonly string[] MerchantDangerAnswers =
		{
			"Not now, {player}! Wares are shut while things are biting.",
			"Later, {player}! I'm not counting coins with danger about."
		};

		/// <summary>
		/// What the guard says to a player it knows talking to it
		/// </summary>
		internal static readonly string[] GuardAnswers =
		{
			"I pulled that cart all the way from {home}, {player}. Me. With these knees.",
			"{trader} pays me in coins and ale. More ale than coins.",
			"Keep your hands off the cart, {player}. The crates are counted. I counted them twice.",
			"Wolves, trolls, Vikings who haggle - I've seen them all off.",
			"Back home, nobody shouts this much. Even the Gjall are quieter."
		};

		/// <summary>
		/// What the trader and the guard say to a player they know talking to them at a city low on food, in place of their
		/// other answers MerchantSpeech.LowFoodAnswerChance of the time
		/// </summary>
		internal static readonly string[] LowFoodMerchantAnswers =
		{
			"I looked in your food chests, {player}. Not much to count. So I'm not charging for food.",
			"Empty larders are bad for business, {player}. Worse for the belly.",
			"I'll sell you anything but food today. The food's a gift. Don't get used to it."
		};
		internal static readonly string[] LowFoodGuardAnswers =
		{
			"{trader}'s giving food away. For nothing! I had to sit down.",
			"This city's hungry, and still this loud. Where do you find the strength, {player}?",
			"I'd share my ale, {player}. But then we'd both be sad."
		};

		/// <summary>
		/// What the trader says as it puts the first of the food it gives a city low on food in a chest, and on the Harvest
		/// Festival's day
		/// </summary>
		internal static readonly string[] FoodGift =
		{
			"Food, and no charge. Don't tell the other traders.",
			"Eat, all of you. Hungry Vikings shout even louder.",
			"Keep your coins. This once. My knees are glad to be rid of the weight."
		};
		internal static readonly string[] FestivalGift =
		{
			"For your festival. It isn't much, but it beats an empty table.",
			"Food for the feast, no charge. The ale I'm keeping."
		};

		/// <summary>
		/// What the trader and the guard say to a player they know on the Harvest Festival's day, FestivalSpeech.AnswerChance
		/// of the time - congratulating the city with its stores full, and with them low on the food they gave it
		/// </summary>
		internal static readonly string[] FestivalStockedAnswers =
		{
			"A harvest like this calls for ale, {player}. Congratulations!",
			"Full chests, a big fire, and a feast. Well done, {player}. Even my knees want to dance."
		};
		internal static readonly string[] FestivalLowAnswers =
		{
			"We gave what food we had, {player}. It isn't much, but a feast is a feast.",
			"A thin harvest, this one. We've had those back home. Drink up, {player}. The next will be better."
		};

		/// <summary>
		/// The talks the trader and the guard start with one of the village's vikings, a line each in turn, the Dvergr
		/// first
		/// </summary>
		internal static readonly string[][] MerchantTalks =
		{
			new[] { "Need anything, {name}? I have it. Probably.", "What have you got?", "Come and look. Touch nothing you can't afford." },
			new[] { "Same price both ways, {name}. That's fair trade.", "That's fair.", "Fair keeps the customers coming back." },
			new[] { "Ever been to {home}, {name}?", "Never.", "Then you haven't seen half of what I sell." }
		};
		internal static readonly string[][] GuardTalks =
		{
			new[] { "Your village is loud, {name}.", "Is it?", "WHAT? Exactly." },
			new[] { "That cart weighs more than a troll, {name}.", "What's in it?", "Ask {trader}. I only pull it." },
			new[] { "Any ale in this village, {name}?", "We've mead.", "Mead! Even better." }
		};

		/// <summary>
		/// The talks the trader and the guard have with each other when both are Dvergr, a line each in turn, the one who
		/// starts it first - the trader's, then the guard's
		/// </summary>
		internal static readonly string[][] MerchantPartyTalks =
		{
			new[] { "Keep an eye on the cart.", "Always do." },
			new[] { "These Vikings like a bargain.", "These Vikings like everything. Loudly." },
			new[] { "Åtett, a good day's trade.", "Tettå. Now where's the ale?" }
		};
		internal static readonly string[][] GuardPartyTalks =
		{
			new[] { "Selling much?", "Enough to pay you.", "That's all I ask. And ale." },
			new[] { "My knees still ache from that cart.", "You'll have the whole road back to stretch them." },
			new[] { "Where to after {village}?", "Wherever the coin is.", "So, somewhere far." }
		};

		/// <summary>
		/// The talks two of a trader's guards have with each other when both are Dvergr, a line each in turn
		/// </summary>
		internal static readonly string[][] FellowGuardTalks =
		{
			new[] { "How many of us does it take to guard one trader?", "One to guard. The rest to complain." },
			new[] { "Quiet today.", "Quiet? With all these Vikings about?" },
			new[] { "Any ale left?", "There was." }
		};

		/// <summary>
		/// The talks one of the village's vikings starts with the trader and with the guard, a line each in turn, the
		/// village's viking first
		/// </summary>
		internal static readonly string[][] VillagerMerchantTalks =
		{
			new[] { "Welcome to {village}, {name}!", "Åtett! Mind the cart." },
			new[] { "What do you sell, {name}?", "A bit of everything. Come and look." },
			new[] { "Do you buy treasure, {name}?", "At its worth, and gladly. Shiny things are a weakness." },
			new[] { "I've never met a Dvergr trader before, {name}.", "We get about. Just not where you're looking." }
		};
		internal static readonly string[][] VillagerGuardTalks =
		{
			new[] { "Welcome to {village}, {name}.", "Åtett. Keep an eye out, would you? My eyes are tired." },
			new[] { "Long road, {name}?", "Long enough. The cart doesn't pull itself." }
		};

		/// <summary>
		/// What the trader and the guard say as they set off
		/// </summary>
		internal static readonly string[] MerchantFarewells =
		{
			"That's all for today! Tettå, {village}!",
			"Pack it up. Count it twice. Off we go.",
			"The road calls, and so does the next market. Farewell!"
		};
		internal static readonly string[] GuardFarewells =
		{
			"Cart's hooked up. Off we go, knees and all.",
			"Tettå, {village}. Try to shout less while we're gone."
		};

		/// <summary>
		/// What the trader says mourning a guard, and a guard mourning the trader or another guard
		/// </summary>
		internal static readonly string[] MerchantMourning =
		{
			"Rest well, {partner}. I'll take the cart home myself.",
			"{partner} kept me safe the whole road. Not this time. Tettå, old friend."
		};
		internal static readonly string[] GuardMourning =
		{
			"I was meant to keep you safe, {partner}. Tettå.",
			"No more trading for you, {partner}. I'll tell your kin."
		};
		internal static readonly string[] FellowGuardMourning =
		{
			"You guarded well, {partner}. Tettå, old friend.",
			"One less to share the ale with, {partner}. I'd rather have shared it."
		};

		/// <summary>
		/// What the trader and the guard say to themselves now and then, in the game's own talk, which a player near hears
		/// </summary>
		internal static readonly string[] MerchantIdleTalk =
		{
			"Wares! Fine wares from {home}! Come and look!",
			"Count the coins, count the crates, count the coins again...",
			"Nobody's buying. Maybe I should shout like a Viking.",
			"{village} is a busy place. Busy means buyers, I hope.",
			"Too much sky up here. Good for business, bad for my head."
		};
		internal static readonly string[] GuardIdleTalk =
		{
			"My knees want a word with whoever loaded that cart.",
			"Nothing's biting. Good. My arms are tired.",
			"{village} is a busy place. Do Vikings ever stop shouting?",
			"I could do with an ale. Or three.",
			"No mines anywhere. How do they live like this?"
		};

		/// <summary>
		/// How the trader and the guard greet a player they've never met, before giving their name
		/// </summary>
		internal static readonly string[] MerchantGreets =
		{
			"Åtett! Come and look, come and buy!",
			"Ah, a customer! You look like one with coins."
		};
		internal static readonly string[] GuardGreets =
		{
			"Åtett. The wares are that way.",
			"Hello there. Mind the trader, mind the cart."
		};

		/// <summary>
		/// The lines above only said by a party that came by the road - of its cart, or the road behind it - which a party
		/// that came to a city through its portal hub, without a cart, leaves out (see Keep). A talk with one of them is
		/// left out whole
		/// </summary>
		internal static readonly HashSet<string> CartOnly = new HashSet<string>
		{
			"All the way from {home} with that cart, {player}. My knees have opinions about it.",
			"{guard} keeps the wolves off the cart. And the hagglers. Mostly the hagglers.",
			"I pulled that cart all the way from {home}, {player}. Me. With these knees.",
			"Keep your hands off the cart, {player}. The crates are counted. I counted them twice.",
			"That cart weighs more than a troll, {name}.",
			"Keep an eye on the cart.",
			"My knees still ache from that cart.",
			"Åtett! Mind the cart.",
			"Long enough. The cart doesn't pull itself.",
			"Cart's hooked up. Off we go, knees and all.",
			"Rest well, {partner}. I'll take the cart home myself.",
			"My knees want a word with whoever loaded that cart.",
			"Hello there. Mind the trader, mind the cart."
		};

		/// <summary>
		/// Checks whether a line is only said by a party that came by the road - one of the CartOnly here, or of the
		/// Ashlands' Dvergr's
		/// </summary>
		/// <param name="line">The line</param>
		/// <returns>True when it is</returns>
		private static bool NeedsCart(string line)
		{
			return(CartOnly.Contains(line) || AshlandsDvergrSpeech.CartOnly.Contains(line));
		}

		/// <summary>
		/// Picks the lines a party says - all of them for one that came by the road, and for one that came to a city
		/// through its portal hub, those but the CartOnly
		/// </summary>
		/// <param name="lines">The lines</param>
		/// <param name="portal">Whether the party came through a city's portal hub</param>
		/// <returns>The lines</returns>
		internal static string[] Keep(string[] lines, bool portal)
		{
			return(portal ? new List<string>(lines).FindAll((string line) => !NeedsCart(line)).ToArray() : lines);
		}

		/// <summary>
		/// Picks the talks a party has - all of them for one that came by the road, and for one that came to a city through
		/// its portal hub, those with none of the CartOnly
		/// </summary>
		/// <param name="talks">The talks</param>
		/// <param name="portal">Whether the party came through a city's portal hub</param>
		/// <returns>The talks</returns>
		internal static string[][] Keep(string[][] talks, bool portal)
		{
			return(portal ? new List<string[]>(talks).FindAll((string[] talk) => !System.Array.Exists(talk, NeedsCart)).ToArray() : talks);
		}

		/// <summary>
		/// Picks what the trader answers a player it knows - its own answers, with the lines about its likeness to Haldor
		/// or Hildir when it wears their model
		/// </summary>
		/// <param name="mark">Its look (see PCDvergr.Key)</param>
		/// <param name="portal">Whether the party came through a city's portal hub</param>
		/// <param name="home">The index of the biome it's from (see PCDvergr.Home), whose own lines it says (see
		/// AshlandsDvergrSpeech and DeepNorthDvergrSpeech)</param>
		/// <returns>The lines</returns>
		internal static string[] MerchantAnswersFor(int mark, bool portal, int home)
		{
			List<string> lines = new List<string>(Keep(AshlandsDvergrSpeech.For(MerchantAnswers, home), portal));
			if (mark == PCDvergr.Haldor)
			{
				lines.AddRange(AshlandsDvergrSpeech.For(HaldorAnswers, home));
			}
			else if (mark == PCDvergr.Hildir)
			{
				lines.AddRange(AshlandsDvergrSpeech.For(HildirAnswers, home));
			}
			return(lines.ToArray());
		}
	}
}
