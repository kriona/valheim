using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules a village goes by trading with a wandering merchant - how much of an item it sells, and what it buys
	/// with the coins it has and the weight its viking can carry (see JOBS.md)
	/// </summary>
	internal static class TraderVillage
	{
		/// <summary>
		/// How many full stacks of an item the village keeps before selling the rest
		/// </summary>
		internal const int KeptStacks = 2;

		/// <summary>
		/// How many of each trophy the village keeps - only the deer's, which it summons Eikthyr with
		/// </summary>
		internal static readonly Dictionary<string, int> KeptTrophies = new Dictionary<string, int> { { "TrophyDeer", 2 } };

		/// <summary>
		/// How many arrows in the chests or on their way there are enough that the village buys none (see LowOnArrows),
		/// and how many sets of food it buys at most when it's short
		/// </summary>
		internal const int ArrowsLow = 100;
		internal const int FoodSets = 2;

		/// <summary>
		/// Something the village wants to buy - its item, the set it's sold in, what a set costs and weighs, how many sets
		/// it wants, the round it's bought in: 0 to buy all of it before the next, or else bought a set at a time in turn
		/// with the wants beside it of the same round (see Shop) - and whether it may be bought with the coins kept back
		/// (see Shop's reserve), like a city's food
		/// </summary>
		internal class Want
		{
			public string Prefab;
			public int Set;
			public int Price;
			public float Weight;
			public int Sets;
			public int Round;
			public bool Essential;
		}

		/// <summary>
		/// Works out how many of an item a village or city sells - what it holds past what it keeps
		/// </summary>
		/// <param name="held">How many its chests hold</param>
		/// <param name="kept">How many it keeps</param>
		/// <returns>How many</returns>
		internal static int Surplus(int held, int kept)
		{
			return(Mathf.Max(0, held - Mathf.Max(0, kept)));
		}

		/// <summary>
		/// Works out how many of an item a village sells of those it has to sell - only as many as leave its chests what
		/// it holds back (see VillageLife.TradeHolds)
		/// </summary>
		/// <param name="count">How many it has to sell (see Surplus)</param>
		/// <param name="held">How many its chests hold</param>
		/// <param name="hold">How many it holds back</param>
		/// <returns>How many</returns>
		internal static int PastHold(int count, int held, int hold)
		{
			return(Mathf.Min(count, Surplus(held, hold)));
		}

		/// <summary>
		/// Works out how many of a food a village sells of those it has to sell - only as many as leave its chests well
		/// stocked with food, so it doesn't sell food it's soon short of and buys back
		/// </summary>
		/// <param name="count">How many it has to sell (see Surplus)</param>
		/// <param name="spare">How much food of every kind its chests hold past what keeps them well stocked, below 0
		/// when they aren't</param>
		/// <returns>How many</returns>
		internal static int FoodSurplus(int count, int spare)
		{
			return(Mathf.Clamp(spare, 0, Mathf.Max(0, count)));
		}

		/// <summary>
		/// Works out how many of an item the village keeps - KeptStacks full stacks of anything, of a trophy only those in
		/// KeptTrophies, and no idols (see CityTraderDeal.IsIdol)
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="trophy">Whether it's a trophy</param>
		/// <param name="maxStack">How many a stack holds</param>
		/// <returns>How many</returns>
		internal static int Kept(string prefab, bool trophy, int maxStack)
		{
			if (trophy)
			{
				return(KeptTrophies.TryGetValue(prefab, out int kept) ? kept : 0);
			}
			return(CityTraderDeal.IsIdol(prefab) ? 0 : KeptStacks * Mathf.Max(1, maxStack));
		}

		/// <summary>
		/// Checks whether a village is low on arrows - its chests hold fewer than ArrowsLow of every kind together,
		/// counting those its vikings are carrying to them, so a set just bought counts before it's put away
		/// </summary>
		/// <param name="stored">How many arrows its chests hold</param>
		/// <param name="coming">How many of each item are on their way to its chests, by prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool LowOnArrows(int stored, Dictionary<string, int> coming)
		{
			int arrows = stored;
			foreach (KeyValuePair<string, int> item in coming)
			{
				if (item.Key.StartsWith("Arrow"))
				{
					arrows += item.Value;
				}
			}
			return(arrows < ArrowsLow);
		}

		/// <summary>
		/// A set of arrows a merchant has for sale - the arrows, what the set costs, the damage one arrow deals and
		/// whether they're the wooden ones archers train with
		/// </summary>
		internal struct ArrowSet
		{
			public string Prefab;
			public int Price;
			public float Damage;
			public bool Training;
		}

		/// <summary>
		/// Checks whether an archer would use a set of arrows - few enough of the arrows it carries are as good that it
		/// would refill its quiver if they were all it had, so the set is better than those it has enough of, or its
		/// quiver is running short. Wooden arrows it leaves for training when it has any better
		/// </summary>
		/// <param name="set">The set</param>
		/// <param name="quiver">The arrows it carries for its bow, of every kind</param>
		/// <param name="refillAt">How many arrows an archer refills its quiver at, or below</param>
		/// <returns>True when it would</returns>
		internal static bool WouldUse(ArrowSet set, IList<VillageLife.ArrowStack> quiver, int refillAt)
		{
			int asGood = 0;
			foreach (VillageLife.ArrowStack arrows in quiver)
			{
				if (set.Training && arrows.Damage > set.Damage)
				{
					return(false);
				}
				asGood += ((arrows.Damage >= set.Damage) ? arrows.Stack : 0);
			}
			return(asGood <= refillAt);
		}

		/// <summary>
		/// Lists the sets of arrows at least one of a village's archers would use (see WouldUse), going by each archer's
		/// quiver rather than all of them together
		/// </summary>
		/// <param name="sets">The sets the merchant has</param>
		/// <param name="quivers">The arrows each archer carries for its bow, an empty list for one with none</param>
		/// <param name="refillAt">How many arrows an archer refills its quiver at, or below</param>
		/// <returns>The sets, none when there are no archers</returns>
		internal static List<ArrowSet> UsefulArrows(List<ArrowSet> sets, List<List<VillageLife.ArrowStack>> quivers, int refillAt)
		{
			return(sets.FindAll((ArrowSet set) => quivers.Exists((List<VillageLife.ArrowStack> quiver) => WouldUse(set, quiver, refillAt))));
		}

		/// <summary>
		/// Picks the arrows a village buys - of the sets its coins pay for, the ones that deal the most damage, and of
		/// those that deal the same, the cheapest
		/// </summary>
		/// <param name="sets">The sets its archers would use (see UsefulArrows)</param>
		/// <param name="coins">The coins the village has for them</param>
		/// <returns>The arrows' prefab, or null when it can't pay for any</returns>
		internal static string BestArrows(IList<ArrowSet> sets, int coins)
		{
			ArrowSet best = new ArrowSet();
			foreach (ArrowSet set in sets)
			{
				if (set.Price <= coins && (best.Prefab == null || set.Damage > best.Damage || (set.Damage == best.Damage && set.Price < best.Price)))
				{
					best = set;
				}
			}
			return(best.Prefab);
		}

		/// <summary>
		/// Works out the coins a village has left once it has bought what it wants (see Shop)
		/// </summary>
		/// <param name="wants">What it wants, most wanted first</param>
		/// <param name="coins">The coins it has</param>
		/// <param name="weightRoom">How much more its viking can carry</param>
		/// <param name="coinWeight">What each coin its viking brings along to pay with weighs</param>
		/// <returns>The coins</returns>
		internal static int CoinsAfter(List<Want> wants, int coins, float weightRoom, float coinWeight)
		{
			foreach (KeyValuePair<string, int> buy in Shop(wants, coins, weightRoom, 0, coinWeight))
			{
				coins -= buy.Value * wants.Find((Want want) => want.Prefab == buy.Key).Price;
			}
			return(coins);
		}

		/// <summary>
		/// Works out what a village buys - as many sets of each thing it wants, in turn, as the coins pay for and its
		/// viking can carry, except that the wants side by side of the same round past 0 are bought a set of each in
		/// turn, so the coins are spread across them all. Only an essential want is bought with the last of the coins, up
		/// to the reserve. Its viking has room for the coins it spends on top of what they buy, so it can bring back those
		/// for a set the merchant has run out of
		/// </summary>
		/// <param name="wants">What it wants, most wanted first</param>
		/// <param name="coins">The coins it has</param>
		/// <param name="weightRoom">How much more its viking can carry</param>
		/// <param name="reserve">The coins kept back for what's essential (see Want.Essential), 0 for none</param>
		/// <param name="coinWeight">What each coin its viking brings along to pay with weighs, 0 when it brings none</param>
		/// <returns>How many sets of each it buys, by prefab, in the order it wants them, leaving out what it buys none of</returns>
		internal static List<KeyValuePair<string, int>> Shop(IList<Want> wants, int coins, float weightRoom, int reserve = 0, float coinWeight = 0f)
		{
			int[] sets = new int[wants.Count];
			int start = 0;
			while (start < wants.Count)
			{
				int round = wants[start].Round;
				int end = start + 1;
				while (round > 0 && end < wants.Count && wants[end].Round == round)
				{
					end++;
				}
				bool bought = true;
				while (bought)
				{
					bought = false;
					for (int i = start; i < end; i++)
					{
						Want want = wants[i];
						int take = want.Sets - sets[i];
						if (round > 0)
						{
							take = Mathf.Min(take, 1);
						}
						if (want.Price > 0)
						{
							int spendable = (want.Essential ? coins : coins - reserve);
							take = Mathf.Min(take, Mathf.Max(0, spendable) / want.Price);
						}
						float weight = want.Weight + want.Price * coinWeight;
						if (weight > 0f)
						{
							take = Mathf.Min(take, Mathf.FloorToInt(weightRoom / weight));
						}
						if (take <= 0)
						{
							continue;
						}
						sets[i] += take;
						coins -= take * want.Price;
						weightRoom -= take * weight;
						bought = (round > 0);
					}
				}
				start = end;
			}
			List<KeyValuePair<string, int>> shopped = new List<KeyValuePair<string, int>>();
			for (int i = 0; i < wants.Count; i++)
			{
				if (sets[i] > 0)
				{
					shopped.Add(new KeyValuePair<string, int>(wants[i].Prefab, sets[i]));
				}
			}
			return(shopped);
		}
	}
}
