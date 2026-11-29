using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a PC viking says as it trains on its village's training dummy (see VillageLife.TrainJob) - now and then as
	/// it spars hand to hand, as it shoots at it, as it sets about crafting wooden arrows to train with, and to a player
	/// who talks to it while it trains. It holds its tongue while a skill it trains is about to reach a new level, and
	/// for a while after any of its skills has, so its bragging about the new level isn't crowded (see
	/// VikingSpeech.Proud). The lines are in DIALOG.md too
	/// </summary>
	internal static class DummyTrainingSpeech
	{
		/// <summary>
		/// How long a viking goes between lines as it trains, the least and most, in seconds, and how likely it says one
		/// each time
		/// </summary>
		internal const float TalkGapMin = 20f;
		internal const float TalkGapMax = 45f;
		internal const float TalkChance = 0.5f;

		/// <summary>
		/// How far toward its next level a skill it trains is before the viking holds its tongue, as a share, and how long
		/// after any of its skills reached a new level it holds it, in seconds
		/// </summary>
		internal const float AboutToLevel = 0.9f;
		internal const float JustLeveled = 30f;

		/// <summary>
		/// What a viking says now and then as it spars with the dummy hand to hand
		/// </summary>
		internal static readonly string[] SparLines =
		{
			"Again!",
			"Hold still, you bundle of twigs.",
			"Block, strike. Block, strike.",
			"Ha! You felt that one.",
			"Sloppy. Again.",
			"If you were a troll, you'd be on the ground by now.",
			"Feet apart, shield up, just as I was taught.",
			"You hit like a sapling, T.W.I.G."
		};

		/// <summary>
		/// What a viking says now and then as it shoots at the dummy
		/// </summary>
		internal static readonly string[] ShootLines =
		{
			"Breathe, draw, loose.",
			"Right in the straw!",
			"A little higher next time.",
			"Wooden arrows for a wooden foe.",
			"If only greylings stood this still.",
			"Steady hands, steady eye."
		};

		/// <summary>
		/// What a viking says now and then as it sets about crafting wooden arrows to train with
		/// </summary>
		internal static readonly string[] CraftLines =
		{
			"Wooden arrows will do for practice.",
			"No sense wasting good arrows on a dummy.",
			"A few arrows to train with, then to the dummy."
		};

		/// <summary>
		/// What a viking training says to a player who talks to it, with {0} for the player's name and {1} for the skill
		/// it trains (see VikingTrainingSpeech.Phrase)
		/// </summary>
		internal static readonly string[] AnswerLines =
		{
			"Keeping my {1} sharp, {0}.",
			"Want a turn, {0}? T.W.I.G. never tires.",
			"Can't talk long, {0}. This dummy won't beat itself.",
			"Every swing here is one I won't miss out there, {0}.",
			"Just working on my {1}, {0}. It's coming along."
		};

		/// <summary>
		/// Every line, for telling one only PC vikings say (see NPCSpeech.PCOnly) - NPC vikings never train
		/// </summary>
		private static readonly HashSet<string> All = AllLines();

		/// <summary>
		/// Gathers every line into one set
		/// </summary>
		/// <returns>The lines</returns>
		private static HashSet<string> AllLines()
		{
			HashSet<string> all = new HashSet<string>();
			foreach (string[] lines in new[] { SparLines, ShootLines, CraftLines, AnswerLines })
			{
				all.UnionWith(lines);
			}
			return(all);
		}

		/// <summary>
		/// Checks whether a line is one of a viking training on the dummy
		/// </summary>
		/// <param name="line">The line, as it's written</param>
		/// <returns>True when it is</returns>
		internal static bool Has(string line)
		{
			return(line != null && All.Contains(line));
		}

		/// <summary>
		/// Checks whether a viking holds its tongue as it trains - a skill it trains is AboutToLevel of the way to its
		/// next level, or one of its skills reached a new level in the last JustLeveled seconds
		/// </summary>
		/// <param name="progress">How far toward its next level the skill it trains furthest along is, from 0 to 1</param>
		/// <param name="sinceLevelUp">Seconds since one of its skills last reached a new level</param>
		/// <returns>True when it holds its tongue</returns>
		internal static bool HoldsTongue(float progress, float sinceLevelUp)
		{
			return(progress >= AboutToLevel || sinceLevelUp < JustLeveled);
		}

		/// <summary>
		/// Picks a line for a viking as it trains, now and then (see TalkChance)
		/// </summary>
		/// <param name="lines">The lines - SparLines, ShootLines or CraftLines</param>
		/// <returns>The line, or null when it says nothing this time</returns>
		public static string Talk(string[] lines)
		{
			if (Random.value >= TalkChance)
			{
				return(null);
			}
			string line = VikingSpeech.Pick(lines, "");
			return((line.Length > 0) ? line : null);
		}

		/// <summary>
		/// Picks what a viking training says to a player who talks to it
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <param name="skill">The skill it trains</param>
		/// <returns>The line</returns>
		public static string Answer(string player, Skills.SkillType skill)
		{
			return(string.Format(VikingSpeech.Pick(AnswerLines, ""), player, VikingTrainingSpeech.Phrase(skill)));
		}
	}
}
