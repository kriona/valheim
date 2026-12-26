using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// Counts why the vikings who go on a quest can't now, as VillageQuests.Plan rules each of them out, for the log's line
	/// on a quest passed over - in a city, only those whose professions go on it. Made only while the test log or debug
	/// mode is on
	/// </summary>
	internal class QuestTally
	{
		/// <summary>
		/// Checks whether a viking is one of those who go on the quest
		/// </summary>
		private readonly System.Predicate<ZDO> meant;

		/// <summary>
		/// Each reason and how many it keeps from going, in the order they came up
		/// </summary>
		private readonly List<KeyValuePair<string, int>> reasons = new List<KeyValuePair<string, int>>();

		/// <summary>
		/// Starts a count
		/// </summary>
		/// <param name="goes">Checks whether a viking is one of those who go on the quest</param>
		public QuestTally(System.Predicate<ZDO> goes)
		{
			meant = goes;
		}

		/// <summary>
		/// Counts a viking who can't go, when it's one of those who go on the quest
		/// </summary>
		/// <param name="viking">Its ZDO</param>
		/// <param name="why">Why it can't, to follow how many, like "too hurt"</param>
		public void Out(ZDO viking, string why)
		{
			if (meant(viking))
			{
				Out(why, 1);
			}
		}

		/// <summary>
		/// Counts vikings among those who go on the quest who can't go now
		/// </summary>
		/// <param name="why">Why they can't, to follow how many, like "on quests"</param>
		/// <param name="count">How many, none for 0</param>
		public void Out(string why, int count)
		{
			if (count <= 0)
			{
				return;
			}
			int index = reasons.FindIndex((KeyValuePair<string, int> reason) => reason.Key == why);
			if (index < 0)
			{
				reasons.Add(new KeyValuePair<string, int>(why, count));
			}
			else
			{
				reasons[index] = new KeyValuePair<string, int>(why, reasons[index].Value + count);
			}
		}

		/// <summary>
		/// Says how many of those who go on the quest are fit to, and why the rest can't
		/// </summary>
		/// <param name="fit">How many are fit to go</param>
		/// <param name="city">Whether it's a city's quest, which goes with its professions</param>
		/// <returns>Like "1 of the 7 whose professions go on it fit to go - 3 on quests, 3 too hurt"</returns>
		public string Describe(int fit, bool city)
		{
			int all = fit;
			foreach (KeyValuePair<string, int> reason in reasons)
			{
				all += reason.Value;
			}
			string text = fit + " of " + (city ? "the " + all + " whose professions go on it" : "its " + all) + " fit to go";
			return((reasons.Count == 0) ? text : text + " - " + string.Join(", ", reasons.ConvertAll((KeyValuePair<string, int> reason) => reason.Value + " " + reason.Key)));
		}
	}
}
