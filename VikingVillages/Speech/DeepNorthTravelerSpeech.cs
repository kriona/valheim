using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// What a traveling viking from the Deep North says besides what any traveler does (see TravelerSpeech) - about the
	/// ice, the jotnar and how warm it is everywhere else - and what the village's vikings say about it besides the usual.
	/// A Dvergr from there has its own lines instead (see DeepNorthDvergrSpeech)
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them. The lines are filled in the way any
	/// traveler's are. Its villages go from the Meadows to the Plains, the snowy Mountains among them, so no line says
	/// there's no snow around
	/// </remarks>
	internal static class DeepNorthTravelerSpeech
	{
		/// <summary>
		/// The lines it adds in a village
		/// </summary>
		internal static readonly TravelerSpeech.LineSet VillageOwn = new TravelerSpeech.LineSet
		{
			DayFirstGreetings = new[]
			{
				"Hail, stranger! Down from the Deep North, and sweating already.",
				"Well met! Tell me, is it always this warm here?"
			},
			NightFirstGreetings = new[]
			{
				"Hail, stranger. Where I'm from, a night this short hardly counts."
			},
			DayGreetings = new[]
			{
				"{player}! Still far too warm here, I see.",
				"Hail, {player}! Cold enough for you? Not for me."
			},
			NightGreetings = new[]
			{
				"Evening, {player}. The night's only begun, and it'll be over by morning. Imagine that."
			},
			DayAnswers = new[]
			{
				"You call this cold, {player}? Up north, this is bathing weather.",
				"We ride moose in the Deep North, {player}. They steer themselves, mostly into trees.",
				"The sea freezes at home, {player}. Half my journey was waiting for it to stop.",
				"Never chop a tree in the Deep North until you've watched it stand still for a while.",
				"I felt my ears this morning, {player}. First time in years.",
				"When a jotunn walks by, {player}, the mead jumps out of your cup. I've learned to drink fast."
			},
			NightAnswers = new[]
			{
				"The sun comes up here every single day, {player}? You're spoiled.",
				"Some nights the sky dances green up north. I miss it already.",
				"I've slept in a snowdrift, {player}. A log by the fire is a feast day.",
				"No jotnar stomping about. You can't know how good that quiet is."
			},
			TravelerTalks = new[]
			{
				new[] { "Is it always this warm in {village}, {name}?", "Warm? I'm wearing two cloaks.", "Lend me your shade, then." },
				new[] { "We've trolls up north as tall as towers, {name}.", "What do you do about them?", "We go around." },
				new[] { "Some of our trees walk, {name}.", "Walk? Where to?", "Toward you, mostly." },
				new[] { "Ever ridden a moose, {name}?", "No. What's it like?", "Tall. And not up to you." },
				new[] { "Up north, we cut a hole in the ice to fish, {name}.", "And if the ice breaks?", "Then it's a bigger hole." },
				new[] { "How long are your nights, {name}?", "From dusk till dawn.", "Is that all?" }
			},
			VillagerTalks = new[]
			{
				new[] { "Is it true the sea freezes in the Deep North, {name}?", "Hard enough to walk on. Most days." },
				new[] { "Aren't you hot in all that fur, {name}?", "Boiling. But without it, who'd know where I'm from?" },
				new[] { "What do they eat in the Deep North, {name}?", "Moose. Seal. Then more moose." },
				new[] { "How do you keep warm up north, {name}?", "Good fires and terrible mead." }
			},
			VisitingTalks = new[]
			{
				new[] { "{traveler} says it's warm today.", "In this wind?", "They took their cape off." },
				new[] { "{traveler} came down from the Deep North.", "So that's why they smell of moose." },
				new[] { "The trees walk where {traveler} comes from.", "I'll never look at ours the same way." }
			},
			VisitedTalks = new[]
			{
				new[] { "I've kept an eye on that tree since {traveler} left.", "It's only a tree.", "That's what it wants you to think." }
			},
			VisitingAnswers = new[]
			{
				"{traveler} is from the Deep North, {player}. They think we live in high summer."
			},
			VisitedAnswers = new[]
			{
				"{traveler} went on to {to}, {player}. Sat by our fire all night and complained of the heat."
			},
			FarewellLines = new[]
			{
				"Farewell, {village}! If you ever want to be properly cold, come and see us.",
				"On to {to}. I hope it's cooler there.",
				"Thank you for the fire. I only needed half of it."
			}
		};

		/// <summary>
		/// The lines it adds in a city, which it comes to by the road or sea
		/// </summary>
		internal static readonly TravelerSpeech.LineSet CityOwn = new TravelerSpeech.LineSet
		{
			DayFirstGreetings = new[]
			{
				"Hail, stranger! I've come from the Deep North to see {village}, and to thaw out."
			},
			NightFirstGreetings = new[]
			{
				"Hail, stranger. Take my seat by the hearth. I'm too warm as it is."
			},
			DayGreetings = new[]
			{
				"{player}! I've found the shady side of {village}."
			},
			NightGreetings = new[]
			{
				"{player}! Warm hall, warm mead. I'd have the mead cold if they'd let me."
			},
			DayAnswers = new[]
			{
				"I asked the Baker for something cold, {player}. They gave me yesterday's bread.",
				"The bread's soft here, {player}. Ours could stop an axe.",
				"A jotunn steps over most walls, {player}. It'd think twice about these.",
				"Back home, everyone I know fits around one fire. How do you remember all these names?"
			},
			NightAnswers = new[]
			{
				"They gave me three blankets, {player}. I'm lying on top of all of them.",
				"A whole city, and no jotnar stomping about outside it. I'll sleep like a stone."
			},
			TravelerTalks = new[]
			{
				new[] { "Where do you keep your snow, {name}?", "We don't keep any.", "A whole city, and nobody thought of it." },
				new[] { "Which is your coldest street, {name}?", "The one in the shade of the wall, I suppose.", "Good. That's where I'll be." },
				new[] { "Do your walls ever melt, {name}?", "They're stone.", "Clever." }
			},
			VillagerTalks = new[]
			{
				new[] { "Will you be warm enough upstairs tonight, {name}?", "I'll have the shutters open." },
				new[] { "What do you think of our walls, {name}?", "Fine ones. At home we pile up snow and hope." }
			},
			VisitingTalks = new[]
			{
				new[] { "{traveler} asked the tavern for ice in their mead.", "Ice? Where would they get ice?", "That's what the tavern said." }
			},
			VisitedTalks = new[]
			{
				new[] { "{traveler} slept with the shutters open.", "So that's where the draft came from." }
			},
			VisitingAnswers = new[]
			{
				"{traveler} is here from the Deep North, {player}. Look for them wherever it's draftiest."
			},
			VisitedAnswers = new[]
			{
				"{traveler} asked the tavern to let the hearth go out, {player}. We were glad to have them, but no."
			},
			FarewellLines = new[]
			{
				"Farewell, {village}! I'll tell them up north that walls can be made of stone.",
				"Thank you for the bed. And the draft."
			}
		};

		/// <summary>
		/// What it adds as it trades its food at a village chest
		/// </summary>
		internal static readonly string[] OwnTradeLines =
		{
			"A taste of the Deep North. Warm it up first. No, warmer.",
			"This kept all the way from the Deep North. Everything keeps up there."
		};

		/// <summary>
		/// The talks a city's Jarl welcomes it with besides a traveler's, the Jarl first
		/// </summary>
		internal static readonly string[][] OwnJarlWelcomes =
		{
			new[] { "All the way from {home}, {name}? Come in and get warm.", "I've been warm since I left, Jarl.", "Then come in and get fed." },
			new[] { "What news from the ice, {name}?", "It's still there, Jarl.", "Then all is well. Welcome to {village}." }
		};

		/// <summary>
		/// Everything it says and is talked about with, any traveler's lines and its own - in a village, in a city, as it
		/// trades its food, and welcomed by a city's Jarl
		/// </summary>
		internal static readonly TravelerSpeech.LineSet VillageLines = Joined(TravelerSpeech.VillageLines, VillageOwn);
		internal static readonly TravelerSpeech.LineSet CityLines = Joined(TravelerSpeech.CityRoadLines, CityOwn);
		internal static readonly string[] TradeLines = Joined(TravelerSpeech.TradeLines, OwnTradeLines);
		internal static readonly string[][] JarlWelcomes = Joined(TravelerSpeech.JarlRoadWelcomes, OwnJarlWelcomes);

		/// <summary>
		/// Checks whether a traveler's biome is the Deep North
		/// </summary>
		/// <param name="origin">The biome, by its index in VikingGear's tables, or -1</param>
		/// <returns>True when it is</returns>
		internal static bool From(int origin)
		{
			return(origin >= 0 && origin == VikingGear.IndexOf(Heightmap.Biome.DeepNorth));
		}

		/// <summary>
		/// Joins two lists into a new one
		/// </summary>
		/// <param name="first">The first list</param>
		/// <param name="second">The list that follows it</param>
		/// <returns>The new list</returns>
		private static T[] Joined<T>(T[] first, T[] second)
		{
			T[] joined = new T[first.Length + second.Length];
			first.CopyTo(joined, 0);
			second.CopyTo(joined, first.Length);
			return(joined);
		}

		/// <summary>
		/// Joins two sets of a traveler's lines, list by list
		/// </summary>
		/// <param name="usual">Any traveler's lines</param>
		/// <param name="own">The lines added to them</param>
		/// <returns>The new set</returns>
		private static TravelerSpeech.LineSet Joined(TravelerSpeech.LineSet usual, TravelerSpeech.LineSet own)
		{
			return(new TravelerSpeech.LineSet
			{
				DayFirstGreetings = Joined(usual.DayFirstGreetings, own.DayFirstGreetings),
				NightFirstGreetings = Joined(usual.NightFirstGreetings, own.NightFirstGreetings),
				DayGreetings = Joined(usual.DayGreetings, own.DayGreetings),
				NightGreetings = Joined(usual.NightGreetings, own.NightGreetings),
				DayAnswers = Joined(usual.DayAnswers, own.DayAnswers),
				NightAnswers = Joined(usual.NightAnswers, own.NightAnswers),
				TravelerTalks = Joined(usual.TravelerTalks, own.TravelerTalks),
				VillagerTalks = Joined(usual.VillagerTalks, own.VillagerTalks),
				VisitingTalks = Joined(usual.VisitingTalks, own.VisitingTalks),
				VisitedTalks = Joined(usual.VisitedTalks, own.VisitedTalks),
				VisitingAnswers = Joined(usual.VisitingAnswers, own.VisitingAnswers),
				VisitedAnswers = Joined(usual.VisitedAnswers, own.VisitedAnswers),
				FarewellLines = Joined(usual.FarewellLines, own.FarewellLines)
			});
		}
	}
}
