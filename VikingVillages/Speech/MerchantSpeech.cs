using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a wandering merchant and its guard say, apart from what a village's own vikings say - greeting and answering
	/// players about their travels, the merchant's trade, Haldor, Hildir and the Bog Witch, talking with the village's
	/// vikings, mourning one another and saying goodbye - and what the village's vikings say about them, to each other
	/// and to players, while they're there and for a while after (see Merchant)
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them. "{trader}" is the merchant's
	/// name, "{guard}" its guard's, "{partner}" the one of the party mourned, "{home}" the biome they come from,
	/// "{village}" the village they visit and "{player}" the player spoken to - a line with one of them that has nothing to fill it in
	/// is left out. "{name}" in a talk is the viking spoken to (see VikingSpeech.Address)
	/// </remarks>
	internal static class MerchantSpeech
	{
		/// <summary>
		/// The tokens a line is filled in at
		/// </summary>
		internal const string TraderToken = "{trader}";
		internal const string GuardToken = "{guard}";
		internal const string PartnerToken = "{partner}";
		internal const string HomeToken = "{home}";
		internal const string VillageToken = "{village}";
		internal const string PlayerToken = "{player}";

		/// <summary>
		/// How likely a talk two of the village's vikings have is about the merchant, and what a viking of the village
		/// says to a player talking to it
		/// </summary>
		internal const float VillageTalkChance = 0.4f;
		internal const float VillageAnswerChance = 0.3f;

		/// <summary>
		/// What the merchant says greeting a player it doesn't know yet, and one it knows
		/// </summary>
		internal static readonly string[] MerchantFirstGreetings =
		{
			"Hail! Wares from far and wide - come and have a look.",
			"Well met, stranger! A trader never forgets a new face.",
			"Hail, traveler. If you need it, I might just have it.",
			"Welcome! Coins or treasure, I trade for either."
		};
		internal static readonly string[] MerchantGreetings =
		{
			"Back again, {player}? I kept the best for you.",
			"Hail, {player}! Come and see what's new.",
			"{player}! My favorite customer. Don't tell the others."
		};

		/// <summary>
		/// What the guard says greeting a player it doesn't know yet, and one it knows
		/// </summary>
		internal static readonly string[] GuardFirstGreetings =
		{
			"Hail. I guard the trader - mind your manners and we'll get along.",
			"Well met. The trading's done over there - I only keep the wolves off the wares.",
			"Hail, stranger. {trader} does the talking. I do the rest."
		};
		internal static readonly string[] GuardGreetings =
		{
			"Hail, {player}. All quiet so far.",
			"{player}. Good to see a friendly face on the road."
		};

		/// <summary>
		/// What the merchant says to a player talking to it while it's in danger, in place of opening its wares
		/// </summary>
		internal static readonly string[] MerchantDangerAnswers =
		{
			"Not now, {player}! Trade can wait until it's safe.",
			"Later, {player}! I'm not opening my wares with danger about."
		};

		/// <summary>
		/// What the merchant says to a player it knows talking to it - about its travels, its trade, Haldor, Hildir and the
		/// Bog Witch
		/// </summary>
		internal static readonly string[] MerchantAnswers =
		{
			"I've come all the way from {home} with that cart. My back remembers every stone of the road.",
			"A trader's life is the road, {player}. Every village a new market.",
			"Buy low, sell high, and never trade with a troll.",
			"Everything's priced fair, {player} - I pay what I ask, whichever way it goes.",
			"Treasure? I'll take it at its worth. No haggling.",
			"From {home} to {village} - a long way to come with a cart full of crates.",
			"{guard} keeps the wolves off the cart. And the customers who haggle.",
			"Haldor has fine wares, but he keeps them all to himself in that forest of his.",
			"Haldor and I go back a long way. He still owes me for a barrel of mead.",
			"Hildir sells the finest clothes in the land. I'd carry them myself if they didn't crease so.",
			"If you're ever by Hildir's camp, ask her about her lost chests. She'll talk your ear off.",
			"The Bog Witch? Strange woman. Stranger spices. Fair prices, though.",
			"I traded with the Bog Witch once. I'm still not sure what I bought."
		};

		/// <summary>
		/// What the guard says to a player it knows talking to it - about the road, the cart, the merchant it guards,
		/// Haldor, Hildir and the Bog Witch
		/// </summary>
		internal static readonly string[] GuardAnswers =
		{
			"I've pulled that cart all the way from {home}. My arms will never be the same.",
			"{trader} pays me in coins and stories. Mostly stories.",
			"Bandits, trolls, wolves - I've seen them all off. The cart's still in one piece.",
			"Keep your hands off the cart, friend. The crates are counted.",
			"We'll be off by the afternoon. A trader waits for no one.",
			"Haldor's camp is a good place to rest. Nobody fights near Haldor.",
			"We stopped at Hildir's camp once. {trader} bought half her hats.",
			"The Bog Witch gave me a look I won't forget. Next time I'm guarding from farther off."
		};

		/// <summary>
		/// The talks the merchant and the guard start with one of the village's vikings, a line each in turn, the
		/// merchant's party first
		/// </summary>
		internal static readonly string[][] MerchantTalks =
		{
			new[] { "Need anything, {name}? I have it, or I can get it.", "What have you got?", "Come and see." },
			new[] { "My prices are the same both ways, {name}.", "That's fair.", "Fair keeps customers." },
			new[] { "Hildir sends her greetings, {name}.", "Hildir? The one with all the clothes?", "The very same." },
			new[] { "Ever been to {home}, {name}?", "Never.", "Then you haven't seen half of what I sell." },
			new[] { "I came by Haldor's camp on the way, {name}.", "Did he have anything good?", "Nothing he'd sell cheap." }
		};
		internal static readonly string[][] GuardTalks =
		{
			new[] { "Quiet village you have here, {name}.", "Mostly. Until the trolls come.", "Then I'll earn my pay." },
			new[] { "That cart weighs more than a troll, {name}.", "What's in it?", "Ask {trader}. I only pull it." },
			new[] { "Any trouble on the road here, {name}?", "Not that I've heard.", "Good. I'd like one easy day." }
		};

		/// <summary>
		/// The talks the merchant and the guard have with each other, who came the whole way together, a line each in turn,
		/// the one who starts it first - the merchant's, then the guard's
		/// </summary>
		internal static readonly string[][] MerchantPartyTalks =
		{
			new[] { "Keep an eye on the cart, {name}.", "I always do." },
			new[] { "Good village, this {village}. Don't you think, {name}?", "Fewer trolls than the last one." },
			new[] { "Stay close, {name}. These folk have a hungry look for a bargain.", "I'll keep them honest." },
			new[] { "Did you see how they eyed my wares, {name}?", "I saw how they eyed the cart. I'm watching them." }
		};
		internal static readonly string[][] GuardPartyTalks =
		{
			new[] { "Selling much today, {name}?", "Enough to pay you.", "That's all I ask." },
			new[] { "My arms still ache from that cart, {name}.", "You'll have the whole road back to stretch them." },
			new[] { "Where to after {village}, {name}?", "Wherever the coin is.", "So, somewhere far." },
			new[] { "Glad we made it here before dark, {name}.", "So am I. I don't like that road at night." }
		};

		/// <summary>
		/// The talks two of a merchant's guards have with each other, a line each in turn
		/// </summary>
		internal static readonly string[][] FellowGuardTalks =
		{
			new[] { "You watch the left, {name}. I'll watch the right.", "And behind us?", "That's what the shield's for." },
			new[] { "Quiet day so far, {name}.", "Quiet pays the same." },
			new[] { "How many guards does one trader need, {name}?", "One more than there are trolls." },
			new[] { "Would {trader} notice if we sat down a while, {name}?", "{trader} notices everything.", "Then I'll stand." }
		};

		/// <summary>
		/// The talks one of the village's vikings starts with the merchant and with the guard, a line each in turn, the
		/// village's viking first
		/// </summary>
		internal static readonly string[][] VillagerMerchantTalks =
		{
			new[] { "Welcome to {village}, {name}!", "Thank you! I'm here until the afternoon." },
			new[] { "What do you sell, {name}?", "A bit of everything. Come and look." },
			new[] { "Where are you headed next, {name}?", "Wherever there's trade." },
			new[] { "Do you buy treasure, {name}?", "At its worth, and gladly." }
		};
		internal static readonly string[][] VillagerGuardTalks =
		{
			new[] { "Welcome to {village}, {name}.", "Thanks. Keep an eye out for me, would you?" },
			new[] { "Long road, {name}?", "Long enough. The cart doesn't pull itself." }
		};

		/// <summary>
		/// The talks two of the village's vikings have about the merchant while it's there, and once it has left
		/// </summary>
		internal static readonly string[][] VisitingTalks =
		{
			new[] { "A trader has come to {village}!", "I saw. {trader}, from {home}." },
			new[] { "Have you seen {trader}'s wares?", "I have. Fair prices, too." },
			new[] { "{guard} watches that cart like a dragon over its gold.", "Best not get too close, then." },
			new[] { "Did you sell anything to {trader}?", "Some old trophies. Got good coins for them." }
		};
		internal static readonly string[][] VisitedTalks =
		{
			new[] { "I wonder where {trader} went next.", "Wherever there's coin to be made." },
			new[] { "We could use another visit from {trader}.", "I spent all my coins last time." }
		};

		/// <summary>
		/// What one of the village's vikings says to a player talking to it about the merchant while it's there, and once
		/// it has left
		/// </summary>
		internal static readonly string[] VisitingAnswers =
		{
			"A trader's here, {player} - {trader}, in the middle of the village.",
			"{trader} buys and sells, {player}. Go and see.",
			"Have you met {trader}, {player}? They came all the way from {home}."
		};
		internal static readonly string[] VisitedAnswers =
		{
			"{trader} left in the afternoon, {player}. You just missed them.",
			"{trader} was here a day or two ago, {player}. Good trading."
		};

		/// <summary>
		/// What the merchant and the guard say as they set off
		/// </summary>
		internal static readonly string[] MerchantFarewells =
		{
			"That's all for today! Safe roads, {village}!",
			"Time to pack up. Until next time!",
			"The road calls, and so does the next market. Farewell!"
		};
		internal static readonly string[] GuardFarewells =
		{
			"Cart's hooked up. We're off.",
			"Farewell, {village}. Keep your fires burning."
		};

		/// <summary>
		/// The lines above only said at a village - of leaving in the afternoon, or the village's middle - which a merchant's
		/// party at a city, staying the night and trading from the Merchant's shop, says the city's lines below in place of
		/// (see ForCity). A talk with one of them is left out whole
		/// </summary>
		internal static readonly HashSet<string> VillageOnly = new HashSet<string>
		{
			"We'll be off by the afternoon. A trader waits for no one.",
			"Quiet village you have here, {name}.",
			"Thank you! I'm here until the afternoon.",
			"A trader's here, {player} - {trader}, in the middle of the village.",
			"{trader} left in the afternoon, {player}. You just missed them.",
			"That's all for today! Safe roads, {village}!"
		};

		/// <summary>
		/// What the merchant and the guard say to a player they know talking to them at a city, besides their other answers
		/// </summary>
		internal static readonly string[] CityMerchantAnswers =
		{
			"A city's a trader's dream, {player}. More mouths, more coins.",
			"I brought twice the bread for {village}. Cities eat like trolls."
		};
		internal static readonly string[] CityGuardAnswers =
		{
			"We'll be off in the morning. A tavern bed beats sleeping under the cart.",
			"Walls all around, and I'm still on guard. Old habits."
		};

		/// <summary>
		/// What the merchant and the guard say to a player they know talking to them at a city low on food, in place of
		/// their other answers LowFoodAnswerChance of the time - their sympathy for its hard times
		/// </summary>
		internal static readonly string[] CityLowFoodMerchantAnswers =
		{
			"Lean times in {village}, {player}. We've some food to spare for you.",
			"I've seen hungry towns before. They always come back. {village} will too.",
			"Bread's the one thing I'd rather give than sell. Today, anyway."
		};
		internal static readonly string[] CityLowFoodGuardAnswers =
		{
			"Hard to watch a city go hungry, {player}. We'll help where we can.",
			"I've been hungry on the road plenty. Nobody should be hungry at home."
		};
		internal const float LowFoodAnswerChance = 0.5f;

		/// <summary>
		/// What the merchant says as it leaves its gift of food in a chest of a city low on food, but on the Harvest
		/// Festival's day (see FestivalSpeech.TraderGift)
		/// </summary>
		internal static readonly string[] FoodGift =
		{
			"Some food for the city. No coin wanted - not while you're going hungry.",
			"Times are hard here, I can see. This one's on me.",
			"Take it, take it. You'd do the same for us.",
			"It isn't much, but it should keep a few bellies full."
		};

		/// <summary>
		/// The talks the guard starts with one of a city's vikings, and one of a city's vikings starts with the merchant,
		/// besides their other talks, a line each in turn
		/// </summary>
		internal static readonly string[][] CityGuardTalks =
		{
			new[] { "Busy city you have here, {name}.", "Busy, and safe behind those walls.", "Then I'll sleep well tonight." }
		};
		internal static readonly string[][] CityVillagerMerchantTalks =
		{
			new[] { "Welcome to {village}, {name}!", "Thank you! I'm here until tomorrow morning." },
			new[] { "Staying the night, {name}?", "In your tavern, and gladly. The road can wait." }
		};

		/// <summary>
		/// What one of a city's vikings says to a player talking to it about the merchant while it's there, and once it has
		/// left, besides their other answers
		/// </summary>
		internal static readonly string[] CityVisitingAnswers =
		{
			"A trader's here, {player} - {trader}, in the Merchant's shop."
		};
		internal static readonly string[] CityVisitedAnswers =
		{
			"{trader} left this morning, {player}. You just missed them."
		};

		/// <summary>
		/// What the merchant says as it sets off from a city, besides its other farewells
		/// </summary>
		internal static readonly string[] CityMerchantFarewells =
		{
			"A good night's rest and a good day's trade. Safe roads, {village}!"
		};

		/// <summary>
		/// The lines above only said by a party that came by the road - of its cart, the road behind it, or the city's
		/// Plains food it brings - which a party that came to a city through its portal hub, without a cart and with its
		/// own biome's wares, says the portal's lines below in place of (see ForPortal). A talk with one of them is left
		/// out whole
		/// </summary>
		internal static readonly HashSet<string> CartOnly = new HashSet<string>
		{
			"I've come all the way from {home} with that cart. My back remembers every stone of the road.",
			"From {home} to {village} - a long way to come with a cart full of crates.",
			"{guard} keeps the wolves off the cart. And the customers who haggle.",
			"I've pulled that cart all the way from {home}. My arms will never be the same.",
			"Bandits, trolls, wolves - I've seen them all off. The cart's still in one piece.",
			"Keep your hands off the cart, friend. The crates are counted.",
			"That cart weighs more than a troll, {name}.",
			"Keep an eye on the cart, {name}.",
			"I saw how they eyed the cart. I'm watching them.",
			"My arms still ache from that cart, {name}.",
			"Glad we made it here before dark, {name}.",
			"Long enough. The cart doesn't pull itself.",
			"{guard} watches that cart like a dragon over its gold.",
			"Cart's hooked up. We're off.",
			"We'll be off in the morning. A tavern bed beats sleeping under the cart.",
			"I brought twice the bread for {village}. Cities eat like trolls.",
			"A good night's rest and a good day's trade. Safe roads, {village}!"
		};

		/// <summary>
		/// What the merchant and the guard of a party that came to a city through its portal hub say to a player they
		/// know talking to them, besides their other answers
		/// </summary>
		internal static readonly string[] PortalMerchantAnswers =
		{
			"No cart fits through a portal, {player}. Lucky for me, my wares weigh nothing on the way.",
			"Straight from {home} through the portal. The freshest wares {village} will see."
		};
		internal static readonly string[] PortalGuardAnswers =
		{
			"No cart to pull this time. The portal spares my arms.",
			"We go back through the portal in the morning. Sooner, if trouble comes."
		};

		/// <summary>
		/// The talks one of a city's vikings starts with the guard of a party that came through the city's portal hub,
		/// besides its other talks
		/// </summary>
		internal static readonly string[][] PortalVillagerGuardTalks =
		{
			new[] { "Through the portal from {home}, {name}?", "The only way to travel. No road, no wolves." }
		};

		/// <summary>
		/// What the merchant and the guard of a party that came to a city through its portal hub say as they set off,
		/// besides their other farewells
		/// </summary>
		internal static readonly string[] PortalMerchantFarewells =
		{
			"Back through the portal to {home}. Farewell, {village}!"
		};
		internal static readonly string[] PortalGuardFarewells =
		{
			"Through the portal and home. Farewell, {village}."
		};

		/// <summary>
		/// Picks the lines a merchant's party says, or is talked about with - for one that came by the road, all of them,
		/// and for one that came through a city's portal hub, those but the CartOnly, with the portal's added
		/// </summary>
		/// <param name="lines">The lines</param>
		/// <param name="portalLines">The portal's lines, or null for none</param>
		/// <param name="portal">Whether the party came through a city's portal hub</param>
		/// <returns>The lines</returns>
		internal static string[] ForPortal(string[] lines, string[] portalLines, bool portal)
		{
			if (!portal)
			{
				return(lines);
			}
			List<string> kept = new List<string>(lines).FindAll((string line) => !CartOnly.Contains(line));
			if (portalLines != null)
			{
				kept.AddRange(portalLines);
			}
			return(kept.ToArray());
		}

		/// <summary>
		/// Picks the talks a merchant's party has, or is talked about in - for one that came by the road, all of them, and
		/// for one that came through a city's portal hub, those with none of the CartOnly, with the portal's added
		/// </summary>
		/// <param name="talks">The talks</param>
		/// <param name="portalTalks">The portal's talks, or null for none</param>
		/// <param name="portal">Whether the party came through a city's portal hub</param>
		/// <returns>The talks</returns>
		internal static string[][] ForPortal(string[][] talks, string[][] portalTalks, bool portal)
		{
			if (!portal)
			{
				return(talks);
			}
			List<string[]> kept = new List<string[]>(talks).FindAll((string[] talk) => !System.Array.Exists(talk, (string line) => CartOnly.Contains(line)));
			if (portalTalks != null)
			{
				kept.AddRange(portalTalks);
			}
			return(kept.ToArray());
		}

		/// <summary>
		/// The talks a city's Jarl welcomes a merchant new to the city with, the Jarl first and the merchant answering
		/// </summary>
		internal static readonly string[][] JarlWelcomes =
		{
			new[] { "Welcome to {village}, {name}. I'm the Jarl here.", "An honor, Jarl. I've brought wares fit for a city.", "Our Merchant will be glad of them." },
			new[] { "A trader from {home}! Welcome, {name}.", "Thank you, Jarl. I hear your city pays in good coin.", "And feeds its guests well. Stay the night." },
			new[] { "Welcome, {name}. Set up in our Merchant's shop.", "Generous, Jarl. I'll open my wares there." }
		};

		/// <summary>
		/// Picks the lines a merchant's party says, or is talked about with - at a village, its own, and at a city, those
		/// but the VillageOnly, with the city's added
		/// </summary>
		/// <param name="lines">The village's lines</param>
		/// <param name="cityLines">The city's lines, or null for none</param>
		/// <param name="city">Whether the party is at a city</param>
		/// <returns>The lines</returns>
		internal static string[] ForCity(string[] lines, string[] cityLines, bool city)
		{
			if (!city)
			{
				return(lines);
			}
			List<string> kept = new List<string>(lines).FindAll((string line) => !VillageOnly.Contains(line));
			if (cityLines != null)
			{
				kept.AddRange(cityLines);
			}
			return(kept.ToArray());
		}

		/// <summary>
		/// Picks the talks a merchant's party has, or is talked about in - at a village, its own, and at a city, those with
		/// none of the VillageOnly, with the city's added
		/// </summary>
		/// <param name="talks">The village's talks</param>
		/// <param name="cityTalks">The city's talks, or null for none</param>
		/// <param name="city">Whether the party is at a city</param>
		/// <returns>The talks</returns>
		internal static string[][] ForCity(string[][] talks, string[][] cityTalks, bool city)
		{
			if (!city)
			{
				return(talks);
			}
			List<string[]> kept = new List<string[]>(talks).FindAll((string[] talk) => !System.Array.Exists(talk, (string line) => VillageOnly.Contains(line)));
			if (cityTalks != null)
			{
				kept.AddRange(cityTalks);
			}
			return(kept.ToArray());
		}

		/// <summary>
		/// What the merchant says mourning a guard, and a guard mourning its merchant or another guard
		/// </summary>
		internal static readonly string[] MerchantMourning =
		{
			"Rest now, {partner}. The road was ours.",
			"You kept me safe all these years, {partner}."
		};
		internal static readonly string[] GuardMourning =
		{
			"I was meant to keep you safe, {partner}.",
			"Farewell, {partner}. Your last trade is done."
		};
		internal static readonly string[] FellowGuardMourning =
		{
			"You stood your ground to the end, {partner}.",
			"Save me a seat in Valhalla, {partner}."
		};

		/// <summary>
		/// The tokens a line can have, for finding those it holds
		/// </summary>
		private static readonly Regex Tokens = new Regex("\\{(?:trader|guard|partner|home|village|player)\\}");

		/// <summary>
		/// Gathers what the lines are filled in with
		/// </summary>
		/// <param name="player">The player's name, or ""</param>
		/// <param name="village">The village's name, or ""</param>
		/// <param name="merchant">The merchant's name, or ""</param>
		/// <param name="guard">The guard's name, or ""</param>
		/// <param name="partner">The other of the two's name, or ""</param>
		/// <param name="home">The biome they come from, as a viking says it, or ""</param>
		/// <returns>The values, by token</returns>
		internal static Dictionary<string, string> Values(string player, string village, string merchant, string guard, string partner, string home)
		{
			return(new Dictionary<string, string>
			{
				{ PlayerToken, player ?? "" },
				{ VillageToken, village ?? "" },
				{ TraderToken, merchant ?? "" },
				{ GuardToken, guard ?? "" },
				{ PartnerToken, partner ?? "" },
				{ HomeToken, home ?? "" }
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
		/// where a value starts a sentence (see TravelerSpeech.Capitalized)
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="values">The values, by token</param>
		/// <returns>The line</returns>
		internal static string Fill(string line, Dictionary<string, string> values)
		{
			return(Tokens.Replace(line, (Match token) => (values.TryGetValue(token.Value, out string value) ? TravelerSpeech.Capitalized(value, line, token.Index) : token.Value)));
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
		/// Picks one of the talks every line of which fits at random, filled in
		/// </summary>
		/// <param name="talks">The talks</param>
		/// <param name="values">The values, by token</param>
		/// <returns>The talk, or null when none fits</returns>
		internal static string[] PickTalk(string[][] talks, Dictionary<string, string> values)
		{
			List<string[]> fitting = new List<string[]>();
			foreach (string[] talk in RemovedLines.All.Kept(talks))
			{
				if (System.Array.TrueForAll(talk, (string line) => Fits(line, values)))
				{
					fitting.Add(System.Array.ConvertAll(talk, (string line) => Fill(line, values)));
				}
			}
			return((fitting.Count > 0) ? LineMemory.Choose(fitting, VikingSpeech.FirstLine) : null);
		}

		/// <summary>
		/// Picks a greeting of the merchant's or the guard's for a player - by name for one it knows, and as a stranger
		/// otherwise, giving its own name (see VikingSpeech.Introduce)
		/// </summary>
		/// <param name="merchant">Whether it's the merchant, rather than the guard</param>
		/// <param name="known">Whether it knows the player</param>
		/// <param name="self">Its own name, or ""</param>
		/// <param name="values">The values, by token</param>
		/// <returns>The line</returns>
		internal static string Greeting(bool merchant, bool known, string self, Dictionary<string, string> values)
		{
			if (known)
			{
				return(Pick(merchant ? MerchantGreetings : GuardGreetings, values) ?? "");
			}
			return(VikingSpeech.Introduce(Pick(merchant ? MerchantFirstGreetings : GuardFirstGreetings, values) ?? "", self));
		}
	}
}
