using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What a city's married or engaged couple say to each other in a couple's chat (see TalkSession) - in the morning
	/// once they're up, at the tavern in the evening, before going to bed, and in any other talk the two of them have,
	/// the engaged couple about the wedding to come
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them. A talk's lines take turns, the
	/// one who started it first, and "{name}" is the one spoken to
	/// </remarks>
	internal static class CoupleSpeech
	{
		/// <summary>
		/// When a couple's chat is had
		/// </summary>
		internal enum Occasion
		{
			Day,
			Morning,
			Evening,
			Bedtime
		}

		/// <summary>
		/// The share of the times a viking picks someone to talk to, in its free time, that it picks its spouse or the one
		/// it's to wed when they're free and near, and the share of the work checks of an evening at the tavern it starts
		/// a couple's chat when the other is there
		/// </summary>
		internal const float PickChance = 0.5f;
		internal const float TavernChance = 0.1f;

		/// <summary>
		/// What a married couple say through the day
		/// </summary>
		internal static readonly List<string[]> MarriedDay = new List<string[]>
		{
			new[] { "There you are, {name}. I was hoping I'd see you.", "Couldn't keep away, could I?" },
			new[] { "How's your day going, {name}?", "Better now. And yours?", "The same, {name}." },
			new[] { "I saved you something from the Cookhouse, {name}.", "You always know what I like." },
			new[] { "Don't work too hard, {name}.", "Says you. I'll see you tonight." }
		};

		/// <summary>
		/// What a married couple say in the morning, once they're up
		/// </summary>
		internal static readonly List<string[]> MarriedMorning = new List<string[]>
		{
			new[] { "Sleep well, {name}?", "Like a stone. You were snoring again, {name}.", "I was not!" },
			new[] { "Morning, {name}. What's your day looking like?", "Busy. I'll see you tonight, {name}." },
			new[] { "Eat something before you go, {name}.", "I will. You too, {name}." },
			new[] { "Look at that sky, {name}. It'll be a fine day.", "Then let's make the most of it." }
		};

		/// <summary>
		/// What a married couple say at the tavern in the evening
		/// </summary>
		internal static readonly List<string[]> MarriedEvening = new List<string[]>
		{
			new[] { "Long day, {name}?", "Long enough. Better now you're here, {name}." },
			new[] { "Remember the first time we sat together in here, {name}?", "How could I forget? You spilled mead all over me.", "And you married me anyway." },
			new[] { "Another round, {name}?", "Just the one. We've an early start." },
			new[] { "You look tired, {name}.", "I am. But it's a good tired." }
		};

		/// <summary>
		/// What a married couple say before going to bed, just before they kiss
		/// </summary>
		internal static readonly List<string[]> MarriedBedtime = new List<string[]>
		{
			new[] { "Time for bed, {name}.", "Already? Fine. Goodnight, {name}." },
			new[] { "Sleep well, {name}.", "You too. Don't take all the furs this time." },
			new[] { "Another day done, {name}.", "And another tomorrow. Goodnight." }
		};

		/// <summary>
		/// What an engaged couple say through the day, about the wedding to come
		/// </summary>
		internal static readonly List<string[]> EngagedDay = new List<string[]>
		{
			new[] { "Have you thought about your vows, {name}?", "Every day. Have you?", "I've practiced mine on the hens twice already." },
			new[] { "Just think, {name} - soon we'll be wed.", "I think of nothing else." },
			new[] { "Everyone keeps asking about the wedding, {name}.", "Let them ask. I can't stop talking about it either." }
		};

		/// <summary>
		/// What an engaged couple say in the morning, once they're up
		/// </summary>
		internal static readonly List<string[]> EngagedMorning = new List<string[]>
		{
			new[] { "Did you sleep, {name}? I hardly did.", "Not a wink. I kept thinking about the wedding." },
			new[] { "Morning, {name}. One day closer to the wedding.", "I've been counting them too." }
		};

		/// <summary>
		/// What an engaged couple say at the tavern in the evening
		/// </summary>
		internal static readonly List<string[]> EngagedEvening = new List<string[]>
		{
			new[] { "Will you dance with me at the wedding, {name}?", "Every dance, {name}." },
			new[] { "Soon we'll share a roof, {name}.", "And a hearth. I can hardly wait." }
		};

		/// <summary>
		/// What an engaged couple say before going to bed, just before they kiss
		/// </summary>
		internal static readonly List<string[]> EngagedBedtime = new List<string[]>
		{
			new[] { "Goodnight, {name}. One night closer to the wedding.", "Goodnight. Dream of the maypole." },
			new[] { "I wish you didn't have to go, {name}.", "Not long now, and I won't have to." }
		};

		/// <summary>
		/// Picks the talks a couple choose from
		/// </summary>
		/// <param name="engaged">Whether they're engaged rather than married</param>
		/// <param name="occasion">When it's had</param>
		/// <returns>The talks</returns>
		internal static List<string[]> Talks(bool engaged, Occasion occasion)
		{
			switch (occasion)
			{
				case Occasion.Morning:
					return(engaged ? EngagedMorning : MarriedMorning);
				case Occasion.Evening:
					return(engaged ? EngagedEvening : MarriedEvening);
				case Occasion.Bedtime:
					return(engaged ? EngagedBedtime : MarriedBedtime);
				default:
					return(engaged ? EngagedDay : MarriedDay);
			}
		}

		/// <summary>
		/// Works out the occasion of a talk a couple start by chance, by what the one starting it is doing - the morning
		/// while it's getting up, the evening while it's at the tavern, and through the day otherwise
		/// </summary>
		/// <param name="activity">What its city's schedule has it doing, or null</param>
		/// <returns>The occasion</returns>
		internal static Occasion OccasionOf(CitySchedule.Activity? activity)
		{
			if (activity == CitySchedule.Activity.WakeUp)
			{
				return(Occasion.Morning);
			}
			if (activity == CitySchedule.Activity.Tavern)
			{
				return(Occasion.Evening);
			}
			return(Occasion.Day);
		}

		/// <summary>
		/// Checks whether a viking has had a couple's chat on an occasion today (see Mark)
		/// </summary>
		/// <param name="had">The occasions had, a bit each, for the day</param>
		/// <param name="hadDay">The day they're for</param>
		/// <param name="day">Today</param>
		/// <param name="occasion">The occasion</param>
		/// <returns>True when they have</returns>
		internal static bool Had(int had, long hadDay, long day, Occasion occasion)
		{
			return(hadDay == day && (had & (1 << (int)occasion)) != 0);
		}

		/// <summary>
		/// Marks a chat had on an occasion today
		/// </summary>
		/// <param name="had">The occasions had, a bit each, for the day</param>
		/// <param name="hadDay">The day they're for, set to today</param>
		/// <param name="day">Today</param>
		/// <param name="occasion">The occasion</param>
		/// <returns>The occasions had today</returns>
		internal static int Mark(int had, ref long hadDay, long day, Occasion occasion)
		{
			if (hadDay != day)
			{
				had = 0;
				hadDay = day;
			}
			return(had | (1 << (int)occasion));
		}
	}
}
