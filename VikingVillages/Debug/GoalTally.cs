using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// How far a village has come toward its goals, counted for the test log's daily line (see GoalLedger) - its wood, the
	/// quality of its PC vikings' gear, who has the pockets, belts and circlets Haldor sells, its coins for them, and what
	/// it works toward
	/// </summary>
	internal class GoalTally
	{
		/// <summary>
		/// How many of the vikings meant to have something have it
		/// </summary>
		internal class Share
		{
			public int Has;
			public int Of;

			/// <summary>
			/// Counts one meant to have it
			/// </summary>
			/// <param name="has">Whether it has it</param>
			public void Add(bool has)
			{
				Of++;
				Has += (has ? 1 : 0);
			}

			/// <summary>
			/// Writes the share
			/// </summary>
			/// <returns>Like "33 of 58"</returns>
			public override string ToString()
			{
				return(Has + " of " + Of);
			}
		}

		/// <summary>
		/// The wood the village has, and how much its chests are meant to keep, or 0 for a village with no such amount
		/// </summary>
		public int Wood;
		public int WoodWanted;

		/// <summary>
		/// How many of the pieces of gear that can be upgraded are at their full quality
		/// </summary>
		public readonly Share Gear = new Share();

		/// <summary>
		/// How many of those pieces are at each quality
		/// </summary>
		public readonly SortedDictionary<int, int> Qualities = new SortedDictionary<int, int>();

		/// <summary>
		/// How many pieces were upgraded since the last line
		/// </summary>
		public int Upgraded;

		/// <summary>
		/// How many vikings have each thing Haldor sells them, by what it is, like "wider pockets" - only what a village in
		/// its biome can buy
		/// </summary>
		public readonly List<KeyValuePair<string, Share>> Bought = new List<KeyValuePair<string, Share>>();

		/// <summary>
		/// The coins the village can spend on circlets, belts and pockets
		/// </summary>
		public int Budget;

		/// <summary>
		/// How many vikings were counted, and how many more are away on quests with their gear
		/// </summary>
		public int Vikings;
		public int Away;

		/// <summary>
		/// What the village works toward, like "ArmorLoxChest q2", or "" for nothing, the next step toward it, and how
		/// many game hours this game has seen it be the goal
		/// </summary>
		public string Goal = "";
		public string Step = "";
		public double GoalHours;

		/// <summary>
		/// Counts a piece of gear that can be upgraded
		/// </summary>
		/// <param name="quality">Its quality</param>
		/// <param name="most">The most its quality can be</param>
		public void AddGear(int quality, int most)
		{
			Gear.Add(quality >= most);
			Qualities[quality] = (Qualities.TryGetValue(quality, out int count) ? count : 0) + 1;
		}

		/// <summary>
		/// Describes how far the village has come
		/// </summary>
		/// <param name="waits">Why the village passed over each trip for gear since the last line, by the quest's
		/// name</param>
		/// <returns>Like "wood 1796 of 3900; gear at full quality 12 of 310, by quality q1 280, q2 18, q3 12; upgraded 2;
		/// belts 66 of 66; wider pockets 33 of 58; coins to spend 18245; Vikings 62, away 4; goal ArmorLoxChest q2 for 26
		/// hours, next Ready; waiting: BuyWiderPockets as the city is low on food"</returns>
		public string Describe(SortedDictionary<string, string> waits)
		{
			List<string> parts = new List<string> { "wood " + Wood + ((WoodWanted > 0) ? " of " + WoodWanted : "") };
			List<string> qualities = new List<string>();
			foreach (KeyValuePair<int, int> quality in Qualities)
			{
				qualities.Add("q" + quality.Key + " " + quality.Value);
			}
			parts.Add("gear at full quality " + Gear + ((qualities.Count > 0) ? ", by quality " + string.Join(", ", qualities) : ""));
			parts.Add("upgraded " + Upgraded);
			foreach (KeyValuePair<string, Share> bought in Bought)
			{
				parts.Add(bought.Key + " " + bought.Value);
			}
			parts.Add("coins to spend " + Budget);
			parts.Add("Vikings " + Vikings + ", away " + Away);
			parts.Add((Goal.Length > 0) ? "goal " + Goal + " for " + (int)GoalHours + " hours, next " + ((Step.Length > 0) ? Plain(Step) : "nothing") : "goal none");
			List<string> reasons = new List<string>();
			foreach (KeyValuePair<string, string> wait in waits)
			{
				reasons.Add(wait.Key + " as " + Plain(wait.Value));
			}
			if (reasons.Count > 0)
			{
				parts.Add("waiting: " + string.Join(" | ", reasons));
			}
			return(string.Join("; ", parts));
		}

		/// <summary>
		/// Takes what separates the line's parts out of text put into it
		/// </summary>
		/// <param name="text">The text</param>
		/// <returns>The text, with a comma for each semicolon</returns>
		private static string Plain(string text)
		{
			return(text.Replace(';', ','));
		}
	}
}
