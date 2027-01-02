using System.Collections.Generic;
using Profession = VikingVillages.CityProfessions.Profession;

namespace VikingVillages
{
	/// <summary>
	/// What a city's vikings say of their profession's work, to players and to each other (see VillageLife.WorkAnswer and
	/// WorkTalk) - every profession but the Jarl's, who has no work of the kind
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them. "{0}" is the player's name, and
	/// "{name}" the viking spoken to in a talk, which the viking of the profession starts. Anyone of the city may answer
	/// one, whatever their profession, so an answer suits them all. Those about fighting and adventuring are in
	/// NPCSpeech.PCOnlyLines too
	/// </remarks>
	internal static class CityWorkSpeech
	{
		/// <summary>
		/// The share of the talks two of a city's vikings have that the one starting it talks of its work in, when they
		/// talk of nothing newer nor their Jarl, and the share of the times a player talks to one that it does
		/// </summary>
		internal const float TalkChance = 0.1f;
		internal const float ChatChance = 0.15f;

		/// <summary>
		/// What a viking says to a player about its work, by its profession - the Merchant has none, since talking to them
		/// opens their shop
		/// </summary>
		internal static readonly Dictionary<Profession, string[]> Chat = new Dictionary<Profession, string[]>
		{
			{
				Profession.Watch, new[]
				{
					"If you see me staring at nothing, {0}, that's the job. Nothing is how we like it.",
					"Twelve hours to a watch, {0}. By the end, I know every cloud by name.",
					"The posts change every day, {0}. I always hope for a tower. Nobody asks a tower to open the gates.",
					"Let something try these walls, {0}. I could use the exercise."
				}
			},
			{
				Profession.Hunter, new[]
				{
					"The trick with a lox, {0}, is to be somewhere else when it turns around.",
					"The Chef never asks how the hunt went, {0}. Only how much it weighed.",
					"The lox at the farms have nothing to fear from me, {0}. The ones out in the wild do.",
					"When the Brewer runs short of bloodbags, {0}, we're sent to the Swamp for leeches. I've never liked mead less."
				}
			},
			{
				Profession.Adventurer, new[]
				{
					"Crypts for iron, {0}, burial chambers for mushrooms. Someone has to keep the city stocked.",
					"I've seen more of sunken crypts than of taverns, {0}. The taverns smell better. Slightly.",
					"The Merchant never sets out without one of us along, {0}. I do the fighting, the Merchant does the haggling.",
					"The Weaver lends us lox capes for the frost caves, {0}, and wants them back clean. We do our best."
				}
			},
			{
				Profession.Woodcutter, new[]
				{
					"Every fire in this city starts with me, {0}. Not like that.",
					"I'll share my wood with anyone, {0}. Not my axe.",
					"The wood chest in the Storage Hall is never full for long, {0}. Everyone loves a warm hearth.",
					"Nobody thanks a Woodcutter in summer, {0}. I just wait for the first cold night."
				}
			},
			{
				Profession.FarmGuard, new[]
				{
					"I plant, and the Farmers harvest, {0}. They say I've heavy hands.",
					"Nothing gets near the Farmers while I'm out there, {0}. That's my whole job, and the onions are extra.",
					"Half my work is watching for deathsquitos, {0}. The other half is planting barley while I do it.",
					"When the Farmers work late, so do I, {0}. You'd be surprised how long a field gets in the dark."
				}
			},
			{
				Profession.Forager, new[]
				{
					"Everyone asks where I find the best berries, {0}. I always point at the wrong hill.",
					"The Brewer needs honey, the Baker needs cloudberries, {0}, and my back needs a rest.",
					"The bees know me by now, {0}. They sting me anyway.",
					"Give me deep pockets over silver any day, {0}. Berries don't carry themselves."
				}
			},
			{
				Profession.Farmer, new[]
				{
					"I'm up at five every day, {0}. The onions have never once thanked me for it.",
					"The fields go around every four days, {0}. There's always a quarter waiting for me.",
					"I can tell onions from barley in the dark, {0}. I've had the practice.",
					"If you see the lox at the farm, {0}, give the big one a scratch behind the ear. It expects it."
				}
			},
			{
				Profession.MaintenanceWorker, new[]
				{
					"If something in this city's broken, {0}, I've either fixed it or I'm on my way.",
					"Someone keeps putting stone in the wood chest, {0}. I'm not saying who. I'm just looking at you.",
					"Nobody notices the lights until one goes out, {0}. Then everybody knows my name.",
					"I fuel the lights in everyone's bedroom, {0}. I've seen how this city keeps its floors."
				}
			},
			{
				Profession.Tavernkeeper, new[]
				{
					"I mind the tavern until two in the morning, {0}. Nobody wakes me before ten twice.",
					"I've heard every story in this city, {0}. They get louder each time, and no truer.",
					"There's a bed here if you need one, {0}. Ten coins a night, and I don't mention the snoring.",
					"I make the Tankards myself, over at the Smith's, {0}. People still find ways to lose them."
				}
			},
			{
				Profession.Baker, new[]
				{
					"I'm up before the sun, {0}. The dough doesn't care how late I went to bed.",
					"Cloudberries in a lox meat pie, {0}. People laughed, until they tried it.",
					"Barley to the mill, flour to the oven, bread to the table, {0}. Then all over again.",
					"The windmills are out at the farms, {0}. Nobody warned me how far a baker has to walk."
				}
			},
			{
				Profession.Brewer, new[]
				{
					"Mead takes its time, {0}. I've learned to take mine too.",
					"There's bloodbag in the healing mead, {0}. I never say so until the cup's empty.",
					"Two barrels one day, two the next, {0}. Keep to that and the city never goes thirsty.",
					"The bees do half my work, {0}. They've never asked for wages."
				}
			},
			{
				Profession.Chef, new[]
				{
					"Onion soup and cooked lox meat, {0}. Feed a whole city, and you learn to do two things well.",
					"Onions stopped making me cry years ago, {0}. Some days I miss it.",
					"I send soup to every corner of this city, {0}. The bowls never find their way back.",
					"If you hear sizzling from the Cookhouse, {0}, that's the lox meat. If you hear shouting, that's the lox meat too."
				}
			},
			{
				Profession.Smith, new[]
				{
					"The Watch shoot arrows faster than I can make them, {0}. I've asked them to aim more.",
					"Arrows, scythes, hammers, hoes, {0}. One day someone will ask me for something pretty.",
					"Everyone visits the Smithy when it's cold, {0}. Nobody visits when there's ore to haul.",
					"I know every blade in the barracks, {0}. Better than their owners do, by the look of the edges."
				}
			},
			{
				Profession.Weaver, new[]
				{
					"Flax, thread, cape, {0}. People only ever see the cape.",
					"The Adventurers bring my lox capes back covered in who knows what, {0}. I've stopped asking.",
					"I've two chests of caps ready for the next celebration, {0}. No, you can't have one early.",
					"I hear the spinning wheel in my sleep, {0}. It's rather soothing."
				}
			}
		};

		/// <summary>
		/// The talks a viking starts about its work, by its profession
		/// </summary>
		internal static readonly Dictionary<Profession, string[][]> Talks = new Dictionary<Profession, string[][]>
		{
			{ Profession.Watch, new[] { new[] { "My relief was late again, {name}.", "How late?", "Late enough that I counted the stones in the wall. Twice." } } },
			{ Profession.Hunter, new[] { new[] { "Everything I own smells of lox, {name}.", "We'd noticed.", "You could have said something." } } },
			{ Profession.Adventurer, new[] { new[] { "There's dust on my bed, {name}. That's how you know I've been busy.", "Or that you never sweep." } } },
			{ Profession.Woodcutter, new[] { new[] { "Do you know how many trees it takes to keep this city warm, {name}?", "How many?", "I stopped counting. The trees haven't." } } },
			{ Profession.FarmGuard, new[] { new[] { "One of the lox at the farm has taken a liking to me, {name}.", "Don't get attached.", "I know. That's the hard part of the job." } } },
			{ Profession.Forager, new[] { new[] { "My basket's never as full as it should be, {name}.", "How much do you eat on the way home?", "That's between me and the berries." } } },
			{ Profession.Farmer, new[] { new[] { "My back aches, {name}.", "Is that the onions or the barley?", "It's always both." } } },
			{ Profession.MaintenanceWorker, new[] { new[] { "Was that wall always leaning like that, {name}?", "Which wall?", "Never mind. I'll get my hammer." } } },
			{ Profession.Tavernkeeper, new[] { new[] { "Someone left a boot in the tavern, {name}.", "Whose is it?", "Nobody's asked for it. That's what worries me." } } },
			{ Profession.Baker, new[] { new[] { "Do I smell of bread, {name}?", "Always.", "Good. I was worried it was the lox meat." } } },
			{ Profession.Brewer, new[] { new[] { "Everyone asks me when the next mead is ready, {name}.", "So when is it ready?", "In two days. It's always two days." } } },
			{ Profession.Chef, new[] { new[] { "What does my soup need, {name}? Be honest.", "Less onion?", "It's onion soup." } } },
			{
				Profession.Merchant, new[]
				{
					new[] { "Everyone wants a discount, {name}.", "Can I have a discount?", "There it is." },
					new[] { "I counted the city's coins again, {name}.", "And?", "Same as last time. I was hoping for more." },
					new[] { "People will buy anything if you smile, {name}. Even resin.", "And if they don't buy?", "Then I smile less." },
					new[] { "I keep five hundred coins back for food, {name}, whatever anyone asks for.", "Even new boots?", "You can't eat boots. I'd know, I've priced them." },
					new[] { "Haldor never lets me win, {name}.", "Win what?", "The haggling. One day, though." }
				}
			},
			{ Profession.Smith, new[] { new[] { "What was that, {name}? I can't hear you over the hammering.", "You're not hammering.", "Ah. Habit." } } },
			{ Profession.Weaver, new[] { new[] { "There's a loose thread on your sleeve, {name}.", "Shall I pull it?", "Don't you dare." } } }
		};

		/// <summary>
		/// Lists what a viking says to a player about its work
		/// </summary>
		/// <param name="profession">Its profession</param>
		/// <returns>The lines, or null for a profession with none</returns>
		internal static string[] ChatOf(Profession profession)
		{
			return(Chat.TryGetValue(profession, out string[] lines) ? lines : null);
		}

		/// <summary>
		/// Lists the talks a viking starts about its work
		/// </summary>
		/// <param name="profession">Its profession</param>
		/// <returns>The talks, or null for a profession with none</returns>
		internal static string[][] TalksOf(Profession profession)
		{
			return(Talks.TryGetValue(profession, out string[][] talks) ? talks : null);
		}

		/// <summary>
		/// Joins what's said of a work in any city that suits a kind of city with what's only said there
		/// </summary>
		/// <param name="anywhere">What's said in any city, or null</param>
		/// <param name="here">What's only said there, by profession</param>
		/// <param name="profession">The profession</param>
		/// <param name="linesOf">Gets the lines of one of them</param>
		/// <param name="notThere">The words that leave one out, for what that kind of city doesn't have</param>
		/// <returns>All of them, or null when there are none</returns>
		internal static T[] Joined<T>(T[] anywhere, Dictionary<Profession, T[]> here, Profession profession, System.Func<T, string[]> linesOf, string[] notThere)
		{
			List<T> all = new List<T>();
			foreach (T said in anywhere ?? new T[0])
			{
				if (System.Array.TrueForAll(linesOf(said), (string line) => Suits(line, notThere)))
				{
					all.Add(said);
				}
			}
			if (here.TryGetValue(profession, out T[] own))
			{
				all.AddRange(own);
			}
			return((all.Count > 0) ? all.ToArray() : null);
		}

		/// <summary>
		/// Checks whether a line said in any city suits a kind of city
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="notThere">The words for what that kind of city doesn't have</param>
		/// <returns>False when it has one of them</returns>
		private static bool Suits(string line, string[] notThere)
		{
			return(!System.Array.Exists(notThere, (string word) => line.IndexOf(word, System.StringComparison.OrdinalIgnoreCase) >= 0));
		}
	}
}
