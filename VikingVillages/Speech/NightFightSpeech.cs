using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a PC viking says about a fight it had in the night (see VillageLife.NoteNightFight) - waking the viking that
	/// takes over its watch, and the next day in its talks, "{enemy}" being what it fought, like "a greydwarf". The
	/// lines are in DIALOG.md too
	/// </summary>
	internal static class NightFightSpeech
	{
		/// <summary>
		/// Where what the viking fought goes in a line
		/// </summary>
		internal const string EnemyToken = "{enemy}";

		/// <summary>
		/// How likely a talk the viking starts the next day is about its fight in the night
		/// </summary>
		internal const float TalkChance = 0.4f;

		/// <summary>
		/// What the night watch says as it wakes the viking taking over, when it fought on its watch, with "{name}" where it
		/// names it - in place of the lines about a quiet watch (see VikingSpeech.WakeRelief)
		/// </summary>
		internal static readonly string[] WakeLines =
		{
			"Wake up, {name}. It wasn't quiet - I had {enemy} at the fence.",
			"Your watch, {name}. Keep your weapon close. I just saw off {enemy}.",
			"Up you get, {name}. Watch the dark - {enemy} came at us on my watch."
		};

		/// <summary>
		/// The talks a viking starts the next day about being woken in the night to fight, a line a turn, the viking that
		/// fought speaking first
		/// </summary>
		internal static readonly string[][] WokenTalks =
		{
			new[] { "Did you hear the fighting last night, {name}?", "I heard something.", "That was me, out of my bed and after {enemy}." },
			new[] { "I'm still tired, {name}. I was up in the middle of the night fighting {enemy}.", "You should sit by the fire a while." },
			new[] { "Last night I woke to {enemy} at the door, {name}.", "Did you get back to sleep?", "Not a wink." }
		};

		/// <summary>
		/// The talks a viking starts the next day about the fight it had on watch, a line a turn, the viking that fought
		/// speaking first
		/// </summary>
		internal static readonly string[][] WatchTalks =
		{
			new[] { "Long watch last night, {name}. I had to fight off {enemy}.", "Glad it was you on watch and not me." },
			new[] { "I didn't sit down once on my watch last night, {name}.", "Trouble?", "I had to see off {enemy}." }
		};

		/// <summary>
		/// Says what a viking fought - a creature as "a greydwarf" or "an abomination", and a player or viking by its name
		/// </summary>
		/// <param name="name">The enemy's name, as it shows</param>
		/// <param name="named">Whether it's a player or a viking, who goes by its own name</param>
		/// <returns>What the viking fought</returns>
		internal static string EnemyPhrase(string name, bool named)
		{
			name = (name ?? "").Trim();
			if (named || name.Length == 0)
			{
				return(name);
			}
			string lower = name.ToLowerInvariant();
			return(("aeiou".IndexOf(lower[0]) >= 0 ? "an " : "a ") + lower);
		}

		/// <summary>
		/// Fills in what the viking fought in a line
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="enemy">What it fought</param>
		/// <returns>The line</returns>
		internal static string Fill(string line, string enemy)
		{
			return(line.Replace(EnemyToken, enemy));
		}

		/// <summary>
		/// Picks what the night watch says as it wakes the viking taking over, when it fought on its watch
		/// </summary>
		/// <param name="enemy">What it fought</param>
		/// <returns>The line, still with "{name}" for the viking it wakes</returns>
		internal static string Wake(string enemy)
		{
			return(Fill(LineMemory.Choose(WakeLines), enemy));
		}

		/// <summary>
		/// Picks a talk the next day about a fight in the night, now and then (see TalkChance)
		/// </summary>
		/// <param name="enemy">What the viking fought, or ""</param>
		/// <param name="woken">Whether it was woken for it, rather than on watch</param>
		/// <param name="roll">A random roll, 0 to 1, for whether it talks about it</param>
		/// <param name="pick">A random roll, 0 to 1, for which talk</param>
		/// <returns>The talk's lines, or null for a talk about anything else</returns>
		internal static string[] Talk(string enemy, bool woken, float roll, float pick)
		{
			if (string.IsNullOrEmpty(enemy) || roll >= TalkChance)
			{
				return(null);
			}
			IList<string[]> talks = RemovedLines.All.Kept(woken ? WokenTalks : WatchTalks);
			if (talks.Count == 0)
			{
				return(null);
			}
			string[] talk = talks[Mathf.Min(talks.Count - 1, (int)(pick * talks.Count))];
			string[] filled = new string[talk.Length];
			for (int i = 0; i < talk.Length; i++)
			{
				filled[i] = Fill(talk[i], enemy);
			}
			return(filled);
		}
	}
}
