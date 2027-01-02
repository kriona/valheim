using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// Which of a harbor's quests take its grappling hooks (see VikingGear.HookPrefab), how many it wants and how they
	/// wear. A party moves at the pace of its slowest, so a quest takes a hook for each of its vikings or none at all. The
	/// raids on infested mines come first, then the quests the hooks save the most time
	/// </summary>
	internal static class HookRules
	{
		/// <summary>
		/// How many hooks a new harbor starts with, enough for one raid on an infested mine
		/// </summary>
		internal const int Starting = 4;

		/// <summary>
		/// The least time hooks save a quest for its vikings to fetch them, in seconds - about what the walk to the
		/// chests and back takes
		/// </summary>
		internal const float LeastSaved = 60f;

		/// <summary>
		/// How far a viking gets through the Mistlands on each throw of its hook, in meters
		/// </summary>
		internal const float MetersPerThrow = 20f;

		/// <summary>
		/// The professions whose PC vikings go on quests on foot in the Mistlands (see CityQuests.Goers)
		/// </summary>
		private static readonly CityProfessions.Profession[] Users = { CityProfessions.Profession.Hunter, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Woodcutter, CityProfessions.Profession.Forager };

		/// <summary>
		/// A quest that could take hooks - whether it raids infested mines, how much time they save it, in seconds, and
		/// how many of its vikings have none
		/// </summary>
		internal struct Candidate
		{
			public bool Raid;
			public float Saved;
			public int Lacking;
		}

		/// <summary>
		/// Works out how many hooks a city wants, one for each viking who goes on quests on foot in the Mistlands
		/// </summary>
		/// <param name="kind">The kind of city</param>
		/// <returns>How many, 0 for a city outside the Mistlands</returns>
		internal static int Wanted(CityKind kind)
		{
			if (kind.Id != CityKind.Mistlands.Id)
			{
				return(0);
			}
			int wanted = 0;
			foreach (CityProfessions.Profession profession in Users)
			{
				wanted += kind.CountOf(profession, false);
			}
			return(wanted);
		}

		/// <summary>
		/// Checks whether a quest setting out takes hooks - when they save it LeastSaved, and those in the chests are
		/// enough for all of its vikings without one, once the quests still to set out that need them more have theirs
		/// </summary>
		/// <param name="quest">The quest setting out</param>
		/// <param name="waiting">The quests still to set out</param>
		/// <param name="free">How many hooks the chests hold that no one is on the way to fetch</param>
		/// <returns>True when each of its vikings goes with a hook</returns>
		internal static bool Takes(Candidate quest, List<Candidate> waiting, int free)
		{
			if (quest.Saved < LeastSaved)
			{
				return(false);
			}
			List<Candidate> ahead = waiting.FindAll((Candidate other) => other.Saved >= LeastSaved && Compare(other, quest) < 0);
			ahead.Sort(Compare);
			int left = free;
			foreach (Candidate other in ahead)
			{
				left -= ((other.Lacking <= left) ? other.Lacking : 0);
			}
			return(quest.Lacking <= left);
		}

		/// <summary>
		/// Works out how many vikings raid an infested mine - only as many as there are hooks for while those cover the
		/// raid's own number but not its extras, who bring nothing more home and would leave the whole party without
		/// </summary>
		/// <param name="size">How many could go</param>
		/// <param name="needed">The raid's own number, without extras</param>
		/// <param name="free">How many hooks the chests hold that no one is on the way to fetch</param>
		/// <returns>How many go</returns>
		internal static int Party(int size, int needed, int free)
		{
			return((free >= needed) ? System.Math.Min(size, free) : size);
		}

		/// <summary>
		/// Orders two quests by which needs the hooks more
		/// </summary>
		/// <param name="a">One quest</param>
		/// <param name="b">The other</param>
		/// <returns>Less than zero when a comes first</returns>
		private static int Compare(Candidate a, Candidate b)
		{
			return((a.Raid != b.Raid) ? b.Raid.CompareTo(a.Raid) : b.Saved.CompareTo(a.Saved));
		}

		/// <summary>
		/// Works out how much a trip wears a hook down
		/// </summary>
		/// <param name="meters">How far the trip goes on foot in the Mistlands, in meters</param>
		/// <param name="perThrow">How much a throw wears it down</param>
		/// <returns>The durability it loses</returns>
		internal static float Wear(float meters, float perThrow)
		{
			return((float)System.Math.Ceiling(System.Math.Max(0f, meters) / MetersPerThrow) * perThrow);
		}

		/// <summary>
		/// Counts the hooks out with vikings who have left on a quest
		/// </summary>
		/// <param name="records">The city's quests</param>
		/// <param name="here">The GUIDs of the vikings at home</param>
		/// <returns>How many</returns>
		internal static int Away(List<QuestRecord> records, HashSet<string> here)
		{
			int away = 0;
			foreach (QuestRecord record in records)
			{
				if (record.Phase == QuestPhase.Leaving || record.Phase == QuestPhase.Away)
				{
					away += record.Members.FindAll((string member) => record.HookOf(member) && !here.Contains(member)).Count;
				}
			}
			return(away);
		}
	}
}
