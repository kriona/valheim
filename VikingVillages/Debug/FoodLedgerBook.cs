using System.Collections.Generic;
using System.Text;

namespace VikingVillages
{
	/// <summary>
	/// What a village's food and raw food came in from and went out to over a stretch of a test run, by what moved it
	/// (see FoodLedger)
	/// </summary>
	internal class FoodLedgerBook
	{
		/// <summary>
		/// How much food and raw food came in and went out, by what moved it
		/// </summary>
		private readonly Dictionary<string, int> foodIn = new Dictionary<string, int>();
		private readonly Dictionary<string, int> foodOut = new Dictionary<string, int>();
		private readonly Dictionary<string, int> rawIn = new Dictionary<string, int>();
		private readonly Dictionary<string, int> rawOut = new Dictionary<string, int>();

		/// <summary>
		/// Notes food or raw food coming in or going out
		/// </summary>
		/// <param name="food">True for food, false for raw food</param>
		/// <param name="into">True for coming in, false for going out</param>
		/// <param name="flow">What moved it, like "cooked" or "eaten"</param>
		/// <param name="amount">How much - nothing is noted for none</param>
		public void Add(bool food, bool into, string flow, int amount)
		{
			if (amount <= 0)
			{
				return;
			}
			Dictionary<string, int> side = (food ? (into ? foodIn : foodOut) : (into ? rawIn : rawOut));
			side[flow] = (side.TryGetValue(flow, out int had) ? had : 0) + amount;
		}

		/// <summary>
		/// Checks whether nothing has been noted
		/// </summary>
		/// <returns>True when nothing has</returns>
		public bool Empty()
		{
			return(foodIn.Count == 0 && foodOut.Count == 0 && rawIn.Count == 0 && rawOut.Count == 0);
		}

		/// <summary>
		/// Works out how much more food or raw food came in than went out
		/// </summary>
		/// <param name="food">True for food, false for raw food</param>
		/// <returns>How much more came in - below 0 when more went out</returns>
		public int Net(bool food)
		{
			return(Total(food ? foodIn : rawIn) - Total(food ? foodOut : rawOut));
		}

		/// <summary>
		/// Describes what came in and went out, like "food +12 (cooked 8, gathered 4), -9 (eaten 9), net +3; raw +10
		/// (looted 10), -6 (put on to cook 6), net +4"
		/// </summary>
		/// <returns>The description</returns>
		public string Describe()
		{
			return(DescribeKind("food", foodIn, foodOut) + "; " + DescribeKind("raw", rawIn, rawOut));
		}

		/// <summary>
		/// Forgets everything noted
		/// </summary>
		public void Clear()
		{
			foodIn.Clear();
			foodOut.Clear();
			rawIn.Clear();
			rawOut.Clear();
		}

		/// <summary>
		/// Describes what came in and went out of one kind
		/// </summary>
		/// <param name="kind">The kind's name</param>
		/// <param name="into">What came in, by what moved it</param>
		/// <param name="outOf">What went out, by what moved it</param>
		/// <returns>The description</returns>
		private static string DescribeKind(string kind, Dictionary<string, int> into, Dictionary<string, int> outOf)
		{
			if (into.Count == 0 && outOf.Count == 0)
			{
				return(kind + " nothing in or out");
			}
			int net = Total(into) - Total(outOf);
			return(kind + " +" + Total(into) + DescribeFlows(into) + ", -" + Total(outOf) + DescribeFlows(outOf) + ", net " + ((net > 0) ? "+" : "") + net);
		}

		/// <summary>
		/// Describes what moved an amount, most first
		/// </summary>
		/// <param name="flows">How much each moved</param>
		/// <returns>Like " (cooked 8, gathered 4)", or nothing when none did</returns>
		private static string DescribeFlows(Dictionary<string, int> flows)
		{
			if (flows.Count == 0)
			{
				return("");
			}
			List<KeyValuePair<string, int>> sorted = new List<KeyValuePair<string, int>>(flows);
			sorted.Sort((KeyValuePair<string, int> a, KeyValuePair<string, int> b) => ((a.Value != b.Value) ? b.Value.CompareTo(a.Value) : string.CompareOrdinal(a.Key, b.Key)));
			StringBuilder text = new StringBuilder(" (");
			for (int i = 0; i < sorted.Count; i++)
			{
				text.Append(((i > 0) ? ", " : "") + sorted[i].Key + " " + sorted[i].Value);
			}
			return(text.Append(")").ToString());
		}

		/// <summary>
		/// Adds up what moved
		/// </summary>
		/// <param name="flows">How much each moved</param>
		/// <returns>The total</returns>
		private static int Total(Dictionary<string, int> flows)
		{
			int total = 0;
			foreach (int amount in flows.Values)
			{
				total += amount;
			}
			return(total);
		}
	}
}
