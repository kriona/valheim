using System.Collections.Generic;
using Profession = VikingVillages.CityProfessions.Profession;

namespace VikingVillages
{
	/// <summary>
	/// What the vikings of a Deep North city say of their work and of living there, to players and to each other (see
	/// CityKind.DeepNorth) - the lines of CityWorkSpeech less those about what the city doesn't have, like lox, onions and
	/// summer, with more about what it does. They're said as often as an Ashlands city's (see AshlandsCitySpeech)
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them. "{0}" is the player's name, and
	/// "{name}" the viking spoken to in a talk. Those about fighting and adventuring are in NPCSpeech.PCOnlyLines too
	/// </remarks>
	internal static class DeepNorthCitySpeech
	{
		/// <summary>
		/// The words that leave a line or talk of CityWorkSpeech out - of food, drink, creatures and places the city doesn't
		/// have, and of having more than one Farmer
		/// </summary>
		private static readonly string[] NotThere = { "lox", "barley", "onion", "soup", "cloudberries", "bees", "bloodbag", "barrels", "bread", "windmills", "crypts", "deathsquitos", "Farmers", "summer" };

		/// <summary>
		/// What a viking says to a player about its work there, by its profession, besides what's left of
		/// CityWorkSpeech.Chat
		/// </summary>
		internal static readonly Dictionary<Profession, string[]> WorkChat = new Dictionary<Profession, string[]>
		{
			{
				Profession.Watch, new[]
				{
					"Snow as far as I can see, {0}. The moment something moves out there, I know about it.",
					"The jotnar are bigger than our gate, {0}. We keep it shut, and we keep our bows strung."
				}
			},
			{
				Profession.Hunter, new[]
				{
					"A moose doesn't look fast, {0}. Then it's coming at you, and you think again.",
					"Seals are easy to find, {0}. Keeping your footing on the ice is the hard part."
				}
			},
			{
				Profession.Adventurer, new[]
				{
					"I've walked the halls of Mörkhalla, {0}. I still check behind me when I open a door.",
					"The Elaking have lovely hair, {0}. They don't like parting with it."
				}
			},
			{ Profession.Woodcutter, new[] { "The trees here are frozen right through, {0}. My axe rings like a bell." } },
			{
				Profession.FarmGuard, new[]
				{
					"Our farm's in the Meadows, {0}. I leave in a fur cape and come home with a sunburn.",
					"I fight jotnar with the rest of them, {0}, and then I spend my days chasing boars off the kale.",
					"I help with the planting too, {0}. Nobody tells you how heavy a seed bag gets."
				}
			},
			{
				Profession.Forager, new[]
				{
					"Lingonberries, {0}. They're the only thing out here with any color in it.",
					"I find the lingonberries by digging, {0}. When I can't feel my fingers, I'm close."
				}
			},
			{
				Profession.Farmer, new[]
				{
					"Nothing I plant will grow in this ground, {0}, so I walk through a portal and plant it in the Meadows.",
					"Poteitr, oats and kale, {0}. Between them, they feed the whole city.",
					"I come home from the Meadows with mud on my boots, {0}. Everyone else has snow."
				}
			},
			{ Profession.MaintenanceWorker, new[] { "The dome keeps the snow off our roofs, {0}. I keep the dome fed." } },
			{
				Profession.Baker, new[]
				{
					"Oat flour, moose meat and lingonberries, {0}. It sounds odd, until you smell it baking.",
					"I've the warmest job in the city, {0}. Everyone finds a reason to visit my ovens."
				}
			},
			{
				Profession.Brewer, new[]
				{
					"Leave a mead outside here, {0}, and you'll have to chew it.",
					"My fermenters never get too hot, {0}. It's about the only good thing I'll say for the cold."
				}
			},
			{
				Profession.Chef, new[]
				{
					"Moose for breakfast, moose for supper, {0}. I've learned forty ways to cook it, and they all taste of moose.",
					"The poteitr comes through a portal, {0}, and it's still warm from the sun when it gets to me.",
					"Seal blubber spits when it cooks, {0}. I've the scars to prove it."
				}
			},
			{ Profession.Smith, new[] { "Put your hand near the anvil, {0}, never on it. In this cold, it won't let go." } }
		};

		/// <summary>
		/// The talks a viking starts about its work there, by its profession, besides what's left of CityWorkSpeech.Talks
		/// </summary>
		internal static readonly Dictionary<Profession, string[][]> WorkTalks = new Dictionary<Profession, string[][]>
		{
			{ Profession.Hunter, new[] { new[] { "A moose looked me in the eye today, {name}.", "What did you do?", "I apologized. Then I ran." } } },
			{ Profession.FarmGuard, new[] { new[] { "It was warm at the farm today, {name}.", "Don't tell me.", "There were butterflies.", "I said don't tell me." } } },
			{ Profession.Forager, new[] { new[] { "My fingers are blue, {name}.", "From the cold?", "From the berries. I think." } } },
			{ Profession.Farmer, new[] { new[] { "My back aches, {name}.", "Is that the kale or the poteitr?", "It's always both." } } },
			{ Profession.Baker, new[] { new[] { "Someone fell asleep by my ovens again, {name}.", "Did you wake them?", "No. I know how cold the beds are." } } },
			{ Profession.Chef, new[] { new[] { "Guess what's for supper, {name}.", "Is it moose?", "You always guess right." } } }
		};

		/// <summary>
		/// What any of the city's vikings says to a player about living there
		/// </summary>
		internal static readonly string[] LifeChat =
		{
			"You get used to the cold, {0}. That's what they told me, and I'm still waiting.",
			"The sky dances at night here, {0}. I've never tired of it.",
			"Close the door behind you, {0}. That's the first thing we teach our children.",
			"If you lose a glove here, {0}, go back for it. I mean it.",
			"There's nothing north of us, {0}. I like to think that means the cold has to stop somewhere.",
			"It's never quite quiet here, {0}. Listen, and you'll hear the ice talking.",
			"The bonfire's the heart of this city, {0}. Come and stand by it a while.",
			"I shoveled my doorstep this morning, {0}. You'd never know it."
		};

		/// <summary>
		/// The talks two of the city's vikings have about living there, a line each in turn
		/// </summary>
		internal static readonly string[][] LifeTalks =
		{
			new[] { "Is it colder today, {name}?", "Than yesterday?", "Than anything." },
			new[] { "What would you do with a warm day, {name}?", "I wouldn't know where to put it." },
			new[] { "Why did anyone build a city here, {name}?", "I heard they stopped to rest.", "And then?", "They froze to the spot." },
			new[] { "There's ice in your eyebrows, {name}.", "I know.", "Shall I get it out?", "Leave it. It keeps the wind off." },
			new[] { "I saw the lights in the sky last night, {name}.", "What color were they?", "Green. Then I couldn't feel my nose, so I went in." },
			new[] { "How many blankets do you sleep under, {name}?", "Five.", "Only five?" }
		};

		/// <summary>
		/// Lists what a viking of the city says to a player about its work
		/// </summary>
		/// <param name="profession">Its profession</param>
		/// <returns>The lines, or null for a profession with none</returns>
		internal static string[] ChatOf(Profession profession)
		{
			return(CityWorkSpeech.Joined(CityWorkSpeech.ChatOf(profession), WorkChat, profession, (string line) => new[] { line }, NotThere));
		}

		/// <summary>
		/// Lists the talks a viking of the city starts about its work
		/// </summary>
		/// <param name="profession">Its profession</param>
		/// <returns>The talks, or null for a profession with none</returns>
		internal static string[][] TalksOf(Profession profession)
		{
			return(CityWorkSpeech.Joined(CityWorkSpeech.TalksOf(profession), WorkTalks, profession, (string[] talk) => talk, NotThere));
		}
	}
}
