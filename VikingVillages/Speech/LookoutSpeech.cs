using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a viking says as it keeps a lookout from its village's tower (see VillageLife.LookoutJob) - now and then,
	/// about what it sees out there or the light going, and to a player who talks to it. The lines are in DIALOG.md too
	/// </summary>
	internal static class LookoutSpeech
	{
		/// <summary>
		/// How long a viking waits after reaching the top before its first line, which it always says, and goes between
		/// lines after, the least and most, in seconds, and how likely it says one each time after the first
		/// </summary>
		internal const float FirstLineMin = 2f;
		internal const float FirstLineMax = 5f;
		internal const float TalkGapMin = 12f;
		internal const float TalkGapMax = 25f;
		internal const float TalkChance = 0.6f;

		/// <summary>
		/// How likely a viking talks about an enemy it sees, an animal it sees, and the light going late in the day,
		/// rather than anything else
		/// </summary>
		internal const float EnemyChance = 0.75f;
		internal const float AnimalChance = 0.4f;
		internal const float EveningChance = 0.35f;

		/// <summary>
		/// What a viking says looking out with nothing in particular in sight
		/// </summary>
		internal static readonly string[] LookLines =
		{
			"All quiet.",
			"Nothing moving out there.",
			"You can see half the world from up here.",
			"The wind's stronger up here.",
			"From up here the village looks so small.",
			"Quiet day. I'll take it.",
			"Good view. I could get used to this.",
			"Is that smoke on the horizon? No, just mist.",
			"Keep watch, they said. Easy enough.",
			"Someone ought to sweep this floor."
		};

		/// <summary>
		/// What a viking says on seeing an enemy out past the village, with {0} for what it is, like "a greydwarf"
		/// </summary>
		internal static readonly string[] EnemyLines =
		{
			"There's {0} out past the fence. Keep your eyes open.",
			"There, {0}. Is it coming this way?",
			"I see {0} out there. Let's hope it keeps its distance.",
			"Eyes up, everyone. There's {0} about."
		};

		/// <summary>
		/// What a viking says on seeing a wild animal out past the village, with {0} for what it is, like "a deer"
		/// </summary>
		internal static readonly string[] AnimalLines =
		{
			"There's {0} out there. Would make a fine supper.",
			"Look at that, {0}, not a care in the world.",
			"I see {0}, minding its own business."
		};

		/// <summary>
		/// What a viking says late in the day
		/// </summary>
		internal static readonly string[] EveningLines =
		{
			"The sun's getting low.",
			"Light's fading. Won't see much longer.",
			"Pretty sky this evening."
		};

		/// <summary>
		/// What a viking keeping a lookout says to a player who talks to it, with {0} for the player's name
		/// </summary>
		internal static readonly string[] AnswerLines =
		{
			"Keeping watch, {0}. Nothing to report.",
			"Come up and have a look, {0}. You can see for miles.",
			"All quiet out there, {0}.",
			"Just having a look around, {0}."
		};

		/// <summary>
		/// What a viking sees from the tower, for what it talks about
		/// </summary>
		internal enum Sight
		{
			Nothing,
			Animal,
			Enemy
		}

		/// <summary>
		/// Picks which lines a viking draws from, by what it sees and the time of day
		/// </summary>
		/// <param name="sight">What it sees</param>
		/// <param name="evening">Whether it's late in the day</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The lines</returns>
		internal static string[] LinesFor(Sight sight, bool evening, float roll)
		{
			if (sight == Sight.Enemy && roll < EnemyChance)
			{
				return(EnemyLines);
			}
			if (sight == Sight.Animal && roll < AnimalChance)
			{
				return(AnimalLines);
			}
			if (evening && roll < EveningChance)
			{
				return(EveningLines);
			}
			return(LookLines);
		}

		/// <summary>
		/// Picks what a viking says as it looks out
		/// </summary>
		/// <param name="sight">What it sees</param>
		/// <param name="seen">The name of what it sees, for an enemy or animal</param>
		/// <param name="evening">Whether it's late in the day</param>
		/// <returns>The line</returns>
		public static string Talk(Sight sight, string seen, bool evening)
		{
			string[] lines = LinesFor(sight, evening, Random.value);
			string line = VikingSpeech.Pick(lines, "");
			return(string.Format(line, Phrase(seen)));
		}

		/// <summary>
		/// Turns the name of a creature into how it's said in the middle of a line - lowercase, the way the game's
		/// common creatures read, after "a", or "an" before a vowel, like "a greydwarf" or "an abomination"
		/// </summary>
		/// <param name="name">The name, as the game shows it</param>
		/// <returns>The name in a line</returns>
		internal static string Phrase(string name)
		{
			if (string.IsNullOrEmpty(name))
			{
				return("");
			}
			string lower = name.ToLowerInvariant();
			return((("aeiou".IndexOf(lower[0]) >= 0) ? "an " : "a ") + lower);
		}

		/// <summary>
		/// Picks what a viking keeping a lookout says to a player who talks to it
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <returns>The line</returns>
		public static string Answer(string player)
		{
			return(string.Format(VikingSpeech.Pick(AnswerLines, ""), player));
		}
	}
}
