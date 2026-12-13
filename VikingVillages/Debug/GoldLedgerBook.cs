using System.Collections.Generic;
using System.Text;

namespace VikingVillages
{
	/// <summary>
	/// What a village's coins came in from and went out to over a stretch of a test run, by what moved them and what
	/// for, like "sold to traders" and the item sold (see GoldLedger)
	/// </summary>
	internal class GoldLedgerBook
	{
		/// <summary>
		/// How many of a flow's details are named before the rest are counted as "N more"
		/// </summary>
		internal const int DetailsListed = 6;

		/// <summary>
		/// How many coins came in and went out, by what moved them and then what for
		/// </summary>
		private readonly Dictionary<string, Dictionary<string, int>> coinsIn = new Dictionary<string, Dictionary<string, int>>();
		private readonly Dictionary<string, Dictionary<string, int>> coinsOut = new Dictionary<string, Dictionary<string, int>>();

		/// <summary>
		/// Notes coins coming in or going out
		/// </summary>
		/// <param name="into">True for coming in, false for going out</param>
		/// <param name="flow">What moved them, like "sold to traders"</param>
		/// <param name="detail">What for, like the item sold, or "" for nothing more to say</param>
		/// <param name="amount">How many - nothing is noted for none</param>
		public void Add(bool into, string flow, string detail, int amount)
		{
			if (amount <= 0)
			{
				return;
			}
			Dictionary<string, Dictionary<string, int>> side = (into ? coinsIn : coinsOut);
			if (!side.TryGetValue(flow, out Dictionary<string, int> details))
			{
				details = new Dictionary<string, int>();
				side[flow] = details;
			}
			string key = detail ?? "";
			details[key] = (details.TryGetValue(key, out int had) ? had : 0) + amount;
		}

		/// <summary>
		/// Checks whether nothing has been noted
		/// </summary>
		/// <returns>True when nothing has</returns>
		public bool Empty()
		{
			return(coinsIn.Count == 0 && coinsOut.Count == 0);
		}

		/// <summary>
		/// Adds up the coins that came in or went out
		/// </summary>
		/// <param name="into">True for those that came in, false for those that went out</param>
		/// <returns>How many</returns>
		public int Total(bool into)
		{
			int total = 0;
			foreach (Dictionary<string, int> details in (into ? coinsIn : coinsOut).Values)
			{
				total += Sum(details);
			}
			return(total);
		}

		/// <summary>
		/// Works out how many more coins came in than went out
		/// </summary>
		/// <returns>How many more came in - below 0 when more went out</returns>
		public int Net()
		{
			return(Total(true) - Total(false));
		}

		/// <summary>
		/// Lists the flows of one side with how many coins each moved, most first
		/// </summary>
		/// <param name="into">True for those that brought coins in, false for those that took them out</param>
		/// <returns>Each flow and its coins</returns>
		public List<KeyValuePair<string, int>> Flows(bool into)
		{
			List<KeyValuePair<string, int>> flows = new List<KeyValuePair<string, int>>();
			foreach (KeyValuePair<string, Dictionary<string, int>> flow in (into ? coinsIn : coinsOut))
			{
				flows.Add(new KeyValuePair<string, int>(flow.Key, Sum(flow.Value)));
			}
			SortMostFirst(flows);
			return(flows);
		}

		/// <summary>
		/// Describes what the coins came in from and went out to - each side's total, then each flow with its coins and
		/// what for, most first, then the net
		/// </summary>
		/// <returns>Like "in 1200 - sold to traders 800 (Ruby 600, Amber 200), sold to players 400 (Wood 400); out 300 -
		/// bought from traders 300 (Bread 300); net +900"</returns>
		public string Describe()
		{
			return("in " + DescribeSide(true) + "; out " + DescribeSide(false) + "; net " + Signed(Net()));
		}

		/// <summary>
		/// Describes one side of the coins - its total, then each flow with its coins and its details, most first
		/// </summary>
		/// <param name="into">True for the coins that came in, false for those that went out</param>
		/// <returns>Like "1200 - sold to traders 800 (Ruby 600, Amber 200), sold to players 400 (Wood 400)", or "0"</returns>
		private string DescribeSide(bool into)
		{
			Dictionary<string, Dictionary<string, int>> side = (into ? coinsIn : coinsOut);
			List<string> parts = new List<string>();
			foreach (KeyValuePair<string, int> flow in Flows(into))
			{
				parts.Add(flow.Key + " " + flow.Value + DescribeDetails(side[flow.Key]));
			}
			return(Total(into) + ((parts.Count > 0) ? " - " + string.Join(", ", parts) : ""));
		}

		/// <summary>
		/// Describes what a flow's coins were for, most first, naming up to DetailsListed of them
		/// </summary>
		/// <param name="details">The coins of each detail, "" for those with nothing more to say</param>
		/// <returns>Like " (Ruby 600, Amber 200, 2 more 40)", or "" when there's nothing more to say</returns>
		internal static string DescribeDetails(Dictionary<string, int> details)
		{
			List<KeyValuePair<string, int>> named = new List<KeyValuePair<string, int>>();
			foreach (KeyValuePair<string, int> detail in details)
			{
				if (detail.Key.Length > 0)
				{
					named.Add(detail);
				}
			}
			if (named.Count == 0)
			{
				return("");
			}
			SortMostFirst(named);
			StringBuilder text = new StringBuilder(" (");
			int rest = 0;
			for (int i = 0; i < named.Count; i++)
			{
				if (i < DetailsListed)
				{
					text.Append(((i > 0) ? ", " : "") + named[i].Key + " " + named[i].Value);
				}
				else
				{
					rest += named[i].Value;
				}
			}
			if (named.Count > DetailsListed)
			{
				text.Append(", " + (named.Count - DetailsListed) + " more " + rest);
			}
			if (details.TryGetValue("", out int plain))
			{
				text.Append(", other " + plain);
			}
			return(text.Append(")").ToString());
		}

		/// <summary>
		/// Describes the coins a village holds against the coins noted moving - how many it holds, how that changed since
		/// the last count, and how much of the change the noted flows don't account for
		/// </summary>
		/// <param name="net">How many more coins were noted coming in than going out since the last count</param>
		/// <param name="before">How many it held at the last count, or below 0 when there was none</param>
		/// <param name="now">How many it holds, or below 0 when it isn't loaded to count</param>
		/// <returns>Like "coins now 1500, +900 since the last count, not noted 0", or "coins now 1500, the first count"</returns>
		internal static string DescribeCount(int net, int before, int now)
		{
			if (now < 0)
			{
				return("not loaded to count its coins");
			}
			if (before < 0)
			{
				return("coins now " + now + ", the first count");
			}
			int change = now - before;
			return("coins now " + now + ", " + Signed(change) + " since the last count, not noted " + Signed(change - net));
		}

		/// <summary>
		/// Forgets everything noted
		/// </summary>
		public void Clear()
		{
			coinsIn.Clear();
			coinsOut.Clear();
		}

		/// <summary>
		/// Sorts counts most first, then by name, so the same counts always read the same way
		/// </summary>
		/// <param name="counts">The counts</param>
		private static void SortMostFirst(List<KeyValuePair<string, int>> counts)
		{
			counts.Sort((KeyValuePair<string, int> a, KeyValuePair<string, int> b) => ((a.Value != b.Value) ? b.Value.CompareTo(a.Value) : string.CompareOrdinal(a.Key, b.Key)));
		}

		/// <summary>
		/// Adds up the coins of each detail
		/// </summary>
		/// <param name="details">The coins of each</param>
		/// <returns>The total</returns>
		private static int Sum(Dictionary<string, int> details)
		{
			int total = 0;
			foreach (int count in details.Values)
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
