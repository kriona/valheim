using System.Collections.Generic;
using System.Text;

namespace VikingVillages
{
	/// <summary>
	/// A village's resources counted for the test log's daily line (see ResourceLedger) - the last count, when it was
	/// taken, and what players moved in or out of the village since, so the change the village made itself shows apart
	/// from theirs
	/// </summary>
	internal class ResourceTally
	{
		/// <summary>
		/// What the village held at the last count, by prefab name, or null before the first
		/// </summary>
		private Dictionary<string, int> last;

		/// <summary>
		/// When the last count was taken, like "day 41 06:00"
		/// </summary>
		private string lastWhen = "";

		/// <summary>
		/// How many of each item players moved into the village since the last count, by prefab name - below 0 for
		/// those they took out
		/// </summary>
		private readonly Dictionary<string, int> playerMoves = new Dictionary<string, int>();

		/// <summary>
		/// The game day of the last count, or below 0 before the first
		/// </summary>
		public int Day = -1;

		/// <summary>
		/// How the village is named in the log
		/// </summary>
		public string Label = "";

		/// <summary>
		/// Notes items a player put into the village or took out of it, once there's a count to set them against
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="amount">How many - above 0 for put in, below 0 for taken out</param>
		public void PlayerMoved(string item, int amount)
		{
			if (last == null || item == null || amount == 0)
			{
				return;
			}
			int moved = (playerMoves.TryGetValue(item, out int had) ? had : 0) + amount;
			if (moved == 0)
			{
				playerMoves.Remove(item);
			}
			else
			{
				playerMoves[item] = moved;
			}
		}

		/// <summary>
		/// Takes a count, describing it against the last one, and starts noting the players' moves again from it
		/// </summary>
		/// <param name="now">What the village holds, by prefab name</param>
		/// <param name="inStations">How much of that is still in its stations, by prefab name</param>
		/// <param name="when">When it's taken, like "day 42 06:01"</param>
		/// <param name="day">The game day it's taken on</param>
		/// <returns>The description (see Describe)</returns>
		public string Count(Dictionary<string, int> now, Dictionary<string, int> inStations, string when, int day)
		{
			string text = when + ", " + ((last != null) ? "since " + lastWhen : "the first count") + " - " + Describe(last, now, playerMoves, inStations);
			last = new Dictionary<string, int>(now);
			lastWhen = when;
			Day = day;
			playerMoves.Clear();
			return(text);
		}

		/// <summary>
		/// Describes what a village holds against what it held before - how many items of how many kinds, how much that
		/// changed and how much of it without what players moved, then every item by prefab name in name order with
		/// how many it has and how that changed, those it ran out of at 0, what players put in and took out, and how much
		/// of what it has is still in its stations
		/// </summary>
		/// <param name="before">What it held at the last count, or null when this is the first</param>
		/// <param name="now">What it holds</param>
		/// <param name="moves">What players moved in since, below 0 for what they took out</param>
		/// <param name="inStations">How much of what it holds is still in its stations, counted as what it will be</param>
		/// <returns>Like "130 items of 2 kinds, +15, +5 without players' moves - Copper 10 (-4), Wood 120 (+19); players
		/// put in Wood 10; still in stations Copper 8"</returns>
		internal static string Describe(Dictionary<string, int> before, Dictionary<string, int> now, Dictionary<string, int> moves, Dictionary<string, int> inStations)
		{
			int total = Sum(now);
			StringBuilder text = new StringBuilder(total + " items of " + now.Count + " kinds");
			if (before != null)
			{
				int change = total - Sum(before);
				int own = change - Sum(moves);
				text.Append(", " + Signed(change) + ", " + Signed(own) + " without players' moves");
			}
			SortedSet<string> names = new SortedSet<string>(now.Keys, System.StringComparer.Ordinal);
			if (before != null)
			{
				names.UnionWith(before.Keys);
			}
			List<string> items = new List<string>();
			foreach (string name in names)
			{
				int has = (now.TryGetValue(name, out int count) ? count : 0);
				int had = ((before != null && before.TryGetValue(name, out int was)) ? was : 0);
				items.Add(name + " " + has + ((before != null && has != had) ? " (" + Signed(has - had) + ")" : ""));
			}
			text.Append(" - " + ((items.Count > 0) ? string.Join(", ", items) : "nothing"));
			string putIn = Amounts(moves, true);
			string tookOut = Amounts(moves, false);
			string unfinished = Amounts(inStations, true);
			if (putIn.Length > 0)
			{
				text.Append("; players put in " + putIn);
			}
			if (tookOut.Length > 0)
			{
				text.Append("; players took " + tookOut);
			}
			if (unfinished.Length > 0)
			{
				text.Append("; still in stations " + unfinished);
			}
			return(text.ToString());
		}

		/// <summary>
		/// Lists the items with an amount above 0, or those with one below 0, in name order
		/// </summary>
		/// <param name="amounts">How many of each item, by prefab name</param>
		/// <param name="above">True for those above 0, false for those below it</param>
		/// <returns>Like "Stone 2, Wood 10", without signs, or "" when there are none</returns>
		private static string Amounts(Dictionary<string, int> amounts, bool above)
		{
			List<string> names = new List<string>();
			foreach (KeyValuePair<string, int> amount in amounts)
			{
				if ((above && amount.Value > 0) || (!above && amount.Value < 0))
				{
					names.Add(amount.Key);
				}
			}
			names.Sort(System.StringComparer.Ordinal);
			List<string> parts = new List<string>();
			foreach (string name in names)
			{
				parts.Add(name + " " + System.Math.Abs(amounts[name]));
			}
			return(string.Join(", ", parts));
		}

		/// <summary>
		/// Adds up the counts of every item
		/// </summary>
		/// <param name="counts">How many of each</param>
		/// <returns>The total</returns>
		private static int Sum(Dictionary<string, int> counts)
		{
			int total = 0;
			foreach (int count in counts.Values)
			{
				total += count;
			}
			return(total);
		}

		/// <summary>
		/// Writes a change with its sign
		/// </summary>
		/// <param name="change">The change</param>
		/// <returns>Like "+3", "-2" or "0"</returns>
		private static string Signed(int change)
		{
			return(((change > 0) ? "+" : "") + change);
		}
	}
}
