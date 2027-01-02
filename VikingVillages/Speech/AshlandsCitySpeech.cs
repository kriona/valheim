using System.Collections.Generic;
using Profession = VikingVillages.CityProfessions.Profession;

namespace VikingVillages
{
	/// <summary>
	/// What the vikings of an Ashlands city say of their work and of living there, to players and to each other (see
	/// CityKind.Ashlands) - the lines of CityWorkSpeech less those about what the city doesn't have, like lox, bread and
	/// cold nights, with more about what it does
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them. "{0}" is the player's name, and
	/// "{name}" the viking spoken to in a talk. Those about fighting and adventuring are in NPCSpeech.PCOnlyLines too
	/// </remarks>
	internal static class AshlandsCitySpeech
	{
		/// <summary>
		/// The share of the talks two of the city's vikings have that are about living there, when they talk of nothing
		/// newer nor their work, and the share of the times a player talks to one that it speaks of it
		/// </summary>
		internal const float TalkChance = 0.1f;
		internal const float ChatChance = 0.15f;

		/// <summary>
		/// The words that leave a line or talk of CityWorkSpeech out - of food, drink and places the city doesn't have, and
		/// of the cold
		/// </summary>
		private static readonly string[] NotThere = { "lox", "barley", "berries", "bees", "bloodbag", "dough", "bread", "fields", "barrels", "crypts", "cold", "warm" };

		/// <summary>
		/// What a viking says to a player about its work there, by its profession, besides what's left of
		/// CityWorkSpeech.Chat
		/// </summary>
		internal static readonly Dictionary<Profession, string[]> WorkChat = new Dictionary<Profession, string[]>
		{
			{
				Profession.Watch, new[]
				{
					"There's lava one way from the wall, {0}, and lava the other. At least I always know where I am.",
					"The Charred look up at these walls and think better of it, {0}. Most nights."
				}
			},
			{
				Profession.Hunter, new[]
				{
					"An asksvin has the tail I'm after at one end, {0}, and the teeth at the other. Mind which end you meet.",
					"A volture sees you long before you see it, {0}. Look up now and then."
				}
			},
			{
				Profession.Adventurer, new[]
				{
					"I bring back bones for the shield generators, {0}. The Charred never hand them over gladly.",
					"I've been inside a charred fortress, {0}. The same walls as ours, and much worse company."
				}
			},
			{ Profession.Woodcutter, new[] { "Every tree out here has burned already, {0}. Somehow it still makes firewood." } },
			{
				Profession.Forager, new[]
				{
					"Fiddleheads and smoke puffs, {0}. Everything here burns, and I still come home with supper.",
					"Smoke puffs look like smoke, {0}, and there's smoke everywhere. It makes for a long day.",
					"I look for anything green, {0}. Out here, that's rarer than silver."
				}
			},
			{
				Profession.Farmer, new[]
				{
					"Onions under a dome, in a land on fire, {0}. My grandmother wouldn't believe a word of it.",
					"The vineberries climb the walls by themselves, {0}. All I have to do is reach."
				}
			},
			{ Profession.MaintenanceWorker, new[] { "The shield generators eat bones, {0}. I feed them, and I try not to wonder whose." } },
			{
				Profession.Baker, new[]
				{
					"It's all feasts here, {0}. I haven't baked a loaf since I came, and I still wake before the sun.",
					"There's fiery spice in our feasts, {0}, all the way from the Bog Witch. Have some water ready."
				}
			},
			{
				Profession.Brewer, new[]
				{
					"Nobody has ever asked me to warm their mead here, {0}. Not once.",
					"My honey comes a long way to get here, {0}. No bee with any sense would follow it."
				}
			},
			{
				Profession.Chef, new[]
				{
					"Onion soup and asksvin tails, {0}. Feed a whole city, and you learn to do two things well.",
					"If you hear sizzling from the Cookhouse, {0}, that's the volture meat. If you hear shouting, that's the volture meat too."
				}
			},
			{ Profession.Smith, new[] { "My forge is the second hottest thing here, {0}. The first is everything outside." } }
		};

		/// <summary>
		/// The talks a viking starts about its work there, by its profession, besides what's left of CityWorkSpeech.Talks
		/// </summary>
		internal static readonly Dictionary<Profession, string[][]> WorkTalks = new Dictionary<Profession, string[][]>
		{
			{ Profession.Hunter, new[] { new[] { "Everything I own smells of asksvin, {name}.", "We'd noticed.", "You could have said something." } } },
			{ Profession.Woodcutter, new[] { new[] { "Half the trees I cut are charcoal already, {name}.", "That saves us the trouble of burning them." } } },
			{ Profession.Forager, new[] { new[] { "I picked smoke puffs all morning, {name}.", "How many did you get?", "Two. The rest was smoke." } } },
			{ Profession.Farmer, new[] { new[] { "My back aches, {name}.", "Is that the onions or the vines?", "It's always both." } } },
			{ Profession.Baker, new[] { new[] { "I burned my tongue on the feast, {name}.", "Was it too hot?", "Too much spice. Then too hot." } } }
		};

		/// <summary>
		/// What any of the city's vikings says to a player about living there
		/// </summary>
		internal static readonly string[] LifeChat =
		{
			"Not sure why we need a bonfire, {0}. It's hot enough here already.",
			"You get used to the heat, {0}. It's the ash in my bed I mind.",
			"See that shimmer overhead, {0}? That's the dome. It keeps the cinders off our roofs, and off us.",
			"I haven't seen snow in years, {0}. I think about it every day.",
			"The sea boils out there, {0}. It's no good for a swim, but you can't beat it for soup.",
			"Nothing but ash for miles, {0}, and then our walls, with green vines climbing up them.",
			"Our walls are the same stone the Charred build with, {0}. They've better masons than manners.",
			"I swept my doorstep this morning, {0}. The ash was back by noon."
		};

		/// <summary>
		/// The talks two of the city's vikings have about living there, a line each in turn
		/// </summary>
		internal static readonly string[][] LifeTalks =
		{
			new[] { "Why do we keep the bonfire lit, {name}?", "Every city has one.", "Every city isn't on fire already." },
			new[] { "Is it hotter today, {name}?", "You ask that every day.", "And every day, I'm right." },
			new[] { "What do you miss most, {name}?", "Rain.", "The wet kind?", "The wet kind." },
			new[] { "Do you trust the dome, {name}?", "I trust whoever feeds it.", "So do I. I only wish I hadn't asked what it eats." },
			new[] { "You left the door open last night, {name}.", "It was too hot to sleep.", "Now there's ash in the soup." },
			new[] { "I need new soles on my boots again, {name}.", "Already?", "The ground's hot." }
		};

		/// <summary>
		/// Lists what a viking of the city says to a player about its work
		/// </summary>
		/// <param name="profession">Its profession</param>
		/// <returns>The lines, or null for a profession with none</returns>
		internal static string[] ChatOf(Profession profession)
		{
			return(Joined(CityWorkSpeech.ChatOf(profession), WorkChat, profession, (string line) => new[] { line }));
		}

		/// <summary>
		/// Lists the talks a viking of the city starts about its work
		/// </summary>
		/// <param name="profession">Its profession</param>
		/// <returns>The talks, or null for a profession with none</returns>
		internal static string[][] TalksOf(Profession profession)
		{
			return(Joined(CityWorkSpeech.TalksOf(profession), WorkTalks, profession, (string[] talk) => talk));
		}

		/// <summary>
		/// Joins what's said in any city that suits this one with what's only said here
		/// </summary>
		/// <param name="anywhere">What's said in any city, or null</param>
		/// <param name="here">What's only said here, by profession</param>
		/// <param name="profession">The profession</param>
		/// <param name="linesOf">Gets the lines of one of them</param>
		/// <returns>All of them, or null when there are none</returns>
		private static T[] Joined<T>(T[] anywhere, Dictionary<Profession, T[]> here, Profession profession, System.Func<T, string[]> linesOf)
		{
			List<T> all = new List<T>();
			foreach (T said in anywhere ?? new T[0])
			{
				if (System.Array.TrueForAll(linesOf(said), Suits))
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
		/// Checks whether a line said in any city suits this one
		/// </summary>
		/// <param name="line">The line</param>
		/// <returns>False when it speaks of something the city doesn't have</returns>
		internal static bool Suits(string line)
		{
			return(!System.Array.Exists(NotThere, (string word) => line.IndexOf(word, System.StringComparison.OrdinalIgnoreCase) >= 0));
		}
	}
}
