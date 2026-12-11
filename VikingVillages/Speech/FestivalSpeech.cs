using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What's said about a city's Harvest Festival - by its vikings to players and to each other while it prepares and
	/// on the day, by its guests on the day, and in the plaza on its evening: the Jarl's speech, a line for each part of
	/// it in turn (see CityFestival.SpeechLineAt), the crowd's answer to the toast, and the Jarl's call as the fireworks
	/// go up
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them. "{player}" is the player spoken
	/// to
	/// </remarks>
	internal static class FestivalSpeech
	{
		/// <summary>
		/// The token a line is filled in at with the player spoken to
		/// </summary>
		internal const string PlayerToken = "{player}";

		/// <summary>
		/// How likely a city viking talking to a player, or a guest on the festival's day, is to talk about the festival,
		/// how likely a city viking with lines about its work for it says one of them rather than another, and how likely
		/// a talk two of the city's vikings have is about it
		/// </summary>
		internal const float AnswerChance = 0.4f;
		internal const float WorkChance = 0.5f;
		internal const float TalkChance = 0.3f;

		/// <summary>
		/// What a city viking says to a player while the city prepares - excited about the festival, and with its stores
		/// full or low
		/// </summary>
		internal static readonly string[] PrepareExcited =
		{
			"The Harvest Festival's coming, {player}! I can hardly wait.",
			"Have you heard? We're holding the Harvest Festival. Fireworks and all!",
			"The whole city's getting ready for the festival. You'll stay for it, won't you?"
		};
		internal static readonly string[] PrepareStocked =
		{
			"The stores are full this year. We've a lot to be thankful for at the festival.",
			"A good harvest this year, {player}. The festival will be a proper feast.",
			"With larders like ours, the festival will be one to remember."
		};
		internal static readonly string[] PrepareLow =
		{
			"The stores are low, but we'll hold the festival all the same. Here's hoping the next harvest is kinder.",
			"It's been a thin year. Maybe the festival will bring us luck with the next harvest.",
			"We'll tighten our belts for the feast. The next harvest has to be better."
		};

		/// <summary>
		/// What a city viking says to a player about its work for the festival while the city prepares, by its
		/// profession
		/// </summary>
		internal static readonly Dictionary<CityProfessions.Profession, string[]> PrepareWork = new Dictionary<CityProfessions.Profession, string[]>
		{
			{ CityProfessions.Profession.Farmer, new[] { "I've been in the fields since dawn, bringing in the last of the barley for the festival.", "Every row's weeded and every sheaf's in. The festival can come." } },
			{ CityProfessions.Profession.Brewer, new[] { "Barrels and barrels of mead for the festival. I've barely slept.", "The festival drinks a lot, {player}. I've had every vat going all day." } },
			{ CityProfessions.Profession.Baker, new[] { "I've baked more bread today than in the whole of last week, all for the festival.", "My ovens haven't cooled since this morning. The festival wants its bread." } },
			{ CityProfessions.Profession.Chef, new[] { "Soup, pies, roast lox - the festival will want it all, and I'm making it all.", "My pots are full and my feet are sore. Worth it for the festival." } },
			{ CityProfessions.Profession.Hunter, new[] { "I've been after lox since dawn. The festival needs its meat.", "Brought down a big lox for the festival this morning. Took three arrows." } },
			{ CityProfessions.Profession.Forager, new[] { "I've picked every berry from here to the river for the festival.", "Berries, mushrooms, onions - baskets of them for the feast." } }
		};

		/// <summary>
		/// What a city viking says to a player on the festival's day - grateful and thanking the gods with its stores
		/// full, hoping for a better harvest and praying to the gods with them low
		/// </summary>
		internal static readonly string[] FestivalStocked =
		{
			"Happy Harvest Festival, {player}! The gods were good to us this year.",
			"Full stores and a full tankard. What more could anyone ask?",
			"We thank the gods for this harvest. Tonight we drink to them.",
			"I'm grateful for every sheaf and every lox this year. It was a good one."
		};
		internal static readonly string[] FestivalLow =
		{
			"Happy Harvest Festival, {player}. A lean year, but we're celebrating all the same.",
			"We'll pray to the harvest gods tonight. Freyr, send us a better year.",
			"Not much in the stores, but we've each other. And mead.",
			"The next harvest will be better. It has to be."
		};

		/// <summary>
		/// What a city viking says to a player about its work on the festival's day, by its profession
		/// </summary>
		internal static readonly Dictionary<CityProfessions.Profession, string[]> FestivalWork = new Dictionary<CityProfessions.Profession, string[]>
		{
			{ CityProfessions.Profession.Hunter, new[] { "The lox gave us a good run this year. Tonight I rest my bow.", "You should have seen the lox I brought down last week, {player}. Fed half the city." } },
			{ CityProfessions.Profession.Farmer, new[] { "Festival or not, the onions and barley wanted tending this morning. Two Adventurers helped, so I was done early.", "The barley's coming along well. Next season I'll sow the far field too." } },
			{ CityProfessions.Profession.Baker, new[] { "Every loaf tonight came from our own fields. I'm grateful for that.", "Thank the gods for the barley. Without it, no bread." } },
			{ CityProfessions.Profession.Chef, new[] { "To think all this food came from our own farms. I'm grateful, truly.", "I've cooked for this city every day this year. Tonight I just eat." } }
		};

		/// <summary>
		/// What a traveler visiting says to a player on the festival's day - congratulating the city with its stores full,
		/// encouraging it with them low
		/// </summary>
		internal static readonly string[] TravelerStocked =
		{
			"A Harvest Festival, and a fine one! Congratulations on the harvest.",
			"I picked a good day to visit, {player}. These stores put my village's to shame."
		};
		internal static readonly string[] TravelerLow =
		{
			"Lean years come and go. This city will see better ones, I'm sure of it.",
			"Don't let the stores worry you, {player}. I've seen thinner years turn to fat ones."
		};

		/// <summary>
		/// What a wandering merchant and their guard say to a player on the festival's day - congratulating the city with
		/// its stores full, and with them low owning that the food they gave it isn't much
		/// </summary>
		internal static readonly string[] TraderStocked =
		{
			"Congratulations on the harvest! Good for the city, and good for trade.",
			"A festival, {player}! We came on the right day."
		};
		internal static readonly string[] TraderLow =
		{
			"We left the city some bread and meat. It isn't much, but it's something.",
			"A lean harvest here this year. We gave what food we could spare."
		};

		/// <summary>
		/// What a wandering merchant says as it leaves its gift of food in a chest of a city low on food on the festival's
		/// day
		/// </summary>
		internal static readonly string[] TraderGift =
		{
			"Some bread and meat for the festival. It isn't much, but it's yours.",
			"A little something for your feast. I wish it were more.",
			"For the festival - not much, but given gladly."
		};

		/// <summary>
		/// The talks two of a city's vikings have about the festival while it prepares, and on its day with the stores
		/// full or low, a line each in turn
		/// </summary>
		internal static readonly string[][] PrepareTalks =
		{
			new[] { "Are you ready for the festival?", "Nearly. I've still got to find a cap.", "The Weaver has plenty. Hurry, before they're gone." },
			new[] { "Will there be fireworks this year?", "The Merchant's off to Hildir for them.", "Then it'll be a festival to remember!" },
			new[] { "Everyone's working so hard for the festival.", "It'll be worth it. It always is." }
		};
		internal static readonly string[][] FestivalStockedTalks =
		{
			new[] { "A good harvest this year.", "The best I remember. The gods smiled on us.", "Then we'll drink to them tonight." },
			new[] { "Have you seen the stores? Full to the rafters!", "No one will go hungry this winter.", "Skål to that!" }
		};
		internal static readonly string[][] FestivalLowTalks =
		{
			new[] { "The stores are low this year.", "They are. But the next harvest will be better.", "May the gods hear you." },
			new[] { "Will we have enough for the winter?", "We'll manage. We always do.", "Then let's enjoy tonight, at least." }
		};

		/// <summary>
		/// Picks the lines a city viking says to a player about the festival - about its work for it now and then, when
		/// its profession has lines for it, and otherwise about the festival and the city's stores
		/// </summary>
		/// <param name="preparing">True while the city prepares, false on the festival's day</param>
		/// <param name="low">Whether the city is low on food</param>
		/// <param name="profession">The viking's profession</param>
		/// <param name="aboutWork">Whether it talks about its work, when it can</param>
		/// <returns>The lines</returns>
		internal static string[] AnswersFor(bool preparing, bool low, CityProfessions.Profession profession, bool aboutWork)
		{
			if (aboutWork && (preparing ? PrepareWork : FestivalWork).TryGetValue(profession, out string[] work))
			{
				return(work);
			}
			if (!preparing)
			{
				return(low ? FestivalLow : FestivalStocked);
			}
			List<string> lines = new List<string>(PrepareExcited);
			lines.AddRange(low ? PrepareLow : PrepareStocked);
			return(lines.ToArray());
		}

		/// <summary>
		/// Picks the lines a guest says to a player on the festival's day
		/// </summary>
		/// <param name="trader">Whether it's of a wandering merchant's party</param>
		/// <param name="low">Whether the city is low on food</param>
		/// <returns>The lines</returns>
		internal static string[] GuestAnswersFor(bool trader, bool low)
		{
			if (trader)
			{
				return(low ? TraderLow : TraderStocked);
			}
			return(low ? TravelerLow : TravelerStocked);
		}

		/// <summary>
		/// Picks the talks two of a city's vikings have about the festival
		/// </summary>
		/// <param name="preparing">True while the city prepares, false on the festival's day</param>
		/// <param name="low">Whether the city is low on food</param>
		/// <returns>The talks</returns>
		internal static string[][] TalksFor(bool preparing, bool low)
		{
			if (preparing)
			{
				return(PrepareTalks);
			}
			return(low ? FestivalLowTalks : FestivalStockedTalks);
		}

		/// <summary>
		/// Fills in a line with the player spoken to
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="player">The player's name</param>
		/// <returns>The line filled in</returns>
		internal static string Fill(string line, string player)
		{
			return(line.Replace(PlayerToken, player));
		}
		/// <summary>
		/// The speech's first line, greeting the city
		/// </summary>
		internal static readonly string[] JarlOpening =
		{
			"Friends! Gather close, all of you.",
			"Everyone, listen! Come closer to the fire.",
			"People of the city! A few words, then the mead."
		};

		/// <summary>
		/// The speech's second line, on the harvest - with the city's stores full, or low
		/// </summary>
		internal static readonly string[] JarlGoodHarvest =
		{
			"The fields were kind to us this year. Our stores are full, and no one here will go hungry.",
			"What a harvest! The barley stands tall, the lox are fat, and the larders are bursting.",
			"Every chest in the city is full of bread and meat. That's the work of your hands."
		};
		internal static readonly string[] JarlLowHarvest =
		{
			"It's been a lean season, I won't pretend otherwise. But we're still here, and still together.",
			"The stores are thinner than I'd like. Next season's harvest will be better, I promise you that.",
			"We've had leaner years than this, and we came through them. We'll come through this one too."
		};

		/// <summary>
		/// The speech's third line, thanking the city and the gods - or praying to them, with the stores low
		/// </summary>
		internal static readonly string[] JarlThanks =
		{
			"Thanks to our farmers, our hunters, our bakers and brewers - and to the gods, who smiled on our fields.",
			"Freyr gave us sun and rain in their seasons, and you did the rest. I'm proud of every one of you.",
			"We owe this to the gods, and to every one of you who worked from dawn to dusk."
		};
		internal static readonly string[] JarlPrayer =
		{
			"Freyr, hear us tonight. Bless our fields, and send us a better harvest.",
			"We ask the gods for sun and rain, and full fields when the barley comes in.",
			"Let the gods see us gathered here, and grant us plenty in the season to come."
		};

		/// <summary>
		/// The speech's last line, raising the Jarl's horn for the toast
		/// </summary>
		internal static readonly string[] JarlToast =
		{
			"Raise your tankards! To the harvest, and to the city! Skål!",
			"Drink with me! To our fields, our hearths and our people! Skål!",
			"Tankards up! To the harvest - and to the next one! Skål!"
		};

		/// <summary>
		/// What some of the crowd say as they drink to the toast
		/// </summary>
		internal static readonly string[] CrowdToast =
		{
			"Skål!",
			"To the harvest!",
			"To the city!",
			"Skål! Skål!"
		};

		/// <summary>
		/// What the Jarl says as they set off the fireworks
		/// </summary>
		internal static readonly string[] JarlFireworks =
		{
			"Now, watch the sky!",
			"And now, the fireworks!",
			"Eyes up, everyone!"
		};
	}
}
