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
		/// How many meals the vikings went without for want of food (see VillageLife.NoteMealsWithout)
		/// </summary>
		public int GoneWithout { get; private set; }

		/// <summary>
		/// Notes meals the vikings went without for want of food
		/// </summary>
		/// <param name="meals">How many - nothing is noted for none</param>
		public void AddGoneWithout(int meals)
		{
			if (meals > 0)
			{
				GoneWithout += meals;
			}
		}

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
			return(foodIn.Count == 0 && foodOut.Count == 0 && rawIn.Count == 0 && rawOut.Count == 0 && GoneWithout == 0);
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
		/// What brings food and raw food in from the vikings' own work - cooking, the cauldron, the fields, gathering,
		/// hunting and slaughtering, and quests
		/// </summary>
		internal static readonly string[] MadeFlows = { "cooked", "made into meals", "harvested", "gathered", "picked up from kills", "brought home from quests" };

		/// <summary>
		/// What brings food and raw food in by buying it
		/// </summary>
		internal static readonly string[] BoughtFlows = { "bought from traders", "bought from players", "bought from the Dvergr envoy" };

		/// <summary>
		/// What takes food and raw food out by the vikings using it up - eating, from the chests or a city viking's own
		/// food, cooking, the cauldron, the hens and the food packed for quests
		/// </summary>
		internal static readonly string[] UsedFlows = { "eaten", "eaten from own food", "put on to cook", "used in meals", "fed to the hens", "packed for quests" };

		/// <summary>
		/// Describes whether the village kept itself fed - what its own work brought in, what was bought, what else came
		/// in, what it used up and what else went out, for food and then raw food, then each one's own net, what its
		/// own work brought in less what it used up, and the verdict (see Verdict)
		/// </summary>
		/// <returns>Like "food made 30, bought 0, other in 2, used 28, other out 0, own net +2; raw made 10, bought 0,
		/// other in 0, used 14, other out 0, own net -4 - drawing down its raw food"</returns>
		public string DescribeSustain()
		{
			return(DescribeSustainKind("food", foodIn, foodOut) + "; " + DescribeSustainKind("raw", rawIn, rawOut) + " - " + Verdict());
		}

		/// <summary>
		/// Judges whether the village kept itself fed (see Judge)
		/// </summary>
		/// <returns>"self-sustaining", "kept up by buying", "going without meals", or like "drawing down its food"</returns>
		public string Verdict()
		{
			int food = Sum(foodIn, MadeFlows) - Sum(foodOut, UsedFlows);
			int raw = Sum(rawIn, MadeFlows) - Sum(rawOut, UsedFlows);
			return(Judge(food, raw, food + Sum(foodIn, BoughtFlows), raw + Sum(rawIn, BoughtFlows), GoneWithout));
		}

		/// <summary>
		/// Judges whether a village kept itself fed - self-sustaining when its own work brought in at least as much food
		/// and raw food as it used up, kept up by buying when what it bought made up the rest, and otherwise drawing down
		/// its stores of whichever fell short. A village whose vikings went without meals is never judged self-sustaining
		/// or kept up by buying, since it used up less only by eating less
		/// </summary>
		/// <param name="food">The food its own work brought in less what it used up</param>
		/// <param name="raw">The raw food its own work brought in less what it used up</param>
		/// <param name="foodBought">The food its own work and buying brought in less what it used up</param>
		/// <param name="rawBought">The raw food its own work and buying brought in less what it used up</param>
		/// <param name="goneWithout">How many meals its vikings went without for want of food</param>
		/// <returns>"self-sustaining", "kept up by buying", "going without meals", or like "drawing down its food"</returns>
		internal static string Judge(int food, int raw, int foodBought, int rawBought, int goneWithout)
		{
			if (food >= 0 && raw >= 0)
			{
				return((goneWithout > 0) ? "going without meals" : "self-sustaining");
			}
			if (foodBought >= 0 && rawBought >= 0)
			{
				return((goneWithout > 0) ? "going without meals" : "kept up by buying");
			}
			if (foodBought < 0 && rawBought < 0)
			{
				return("drawing down its food and raw food");
			}
			return((foodBought < 0) ? "drawing down its food" : "drawing down its raw food");
		}

		/// <summary>
		/// Describes whether the village kept itself fed with one kind (see DescribeSustain)
		/// </summary>
		/// <param name="kind">The kind's name</param>
		/// <param name="into">What came in, by what moved it</param>
		/// <param name="outOf">What went out, by what moved it</param>
		/// <returns>Like "food made 30, bought 0, other in 2, used 28, other out 0, own net +2"</returns>
		private static string DescribeSustainKind(string kind, Dictionary<string, int> into, Dictionary<string, int> outOf)
		{
			int made = Sum(into, MadeFlows);
			int bought = Sum(into, BoughtFlows);
			int used = Sum(outOf, UsedFlows);
			int own = made - used;
			return(kind + " made " + made + ", bought " + bought + ", other in " + (Total(into) - made - bought) + ", used " + used + ", other out " + (Total(outOf) - used) + ", own net " + ((own > 0) ? "+" : "") + own);
		}

		/// <summary>
		/// Adds up what some flows moved
		/// </summary>
		/// <param name="flows">How much each flow moved</param>
		/// <param name="names">The flows to add up</param>
		/// <returns>The total</returns>
		private static int Sum(Dictionary<string, int> flows, string[] names)
		{
			int total = 0;
			foreach (string name in names)
			{
				total += (flows.TryGetValue(name, out int amount) ? amount : 0);
			}
			return(total);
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
			GoneWithout = 0;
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
