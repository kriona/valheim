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
		/// How many arrows the chests hold at least before the village buys more, and how many sets of food it buys at
		/// most when it's short
		/// </summary>
		internal const int ArrowsLow = 100;
		internal const int FoodSets = 2;

		/// <summary>
		/// Something the village wants to buy - its item, the set it's sold in, what a set costs and weighs, and how many
		/// sets it wants
		/// </summary>
		internal class Want
		{
			public string Prefab;
			public int Set;
			public int Price;
			public float Weight;
			public int Sets;
		}

		/// <summary>
		/// Works out how many sets of an item a village sells - what it holds past what it keeps, in whole sets
		/// </summary>
		/// <param name="held">How many its chests hold</param>
		/// <param name="kept">How many it keeps</param>
		/// <param name="set">How many a set is</param>
		/// <returns>How many sets</returns>
		internal static int SurplusSets(int held, int kept, int set)
		{
			return(Mathf.Max(0, held - Mathf.Max(0, kept)) / Mathf.Max(1, set));
		}

		/// <summary>
		/// Works out how many of an item the village keeps - KeptStacks full stacks of anything, and of a trophy only those
		/// in KeptTrophies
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
			return(KeptStacks * Mathf.Max(1, maxStack));
		}

		/// <summary>
		/// Works out what a village buys - as many sets of each thing it wants, in turn, as the coins pay for and its
		/// viking can carry
		/// </summary>
		/// <param name="wants">What it wants, most wanted first</param>
		/// <param name="coins">The coins it has</param>
		/// <param name="weightRoom">How much more its viking can carry</param>
		/// <returns>How many sets of each it buys, by prefab, in the order it wants them, leaving out what it buys none of</returns>
		internal static List<KeyValuePair<string, int>> Shop(IList<Want> wants, int coins, float weightRoom)
		{
			List<KeyValuePair<string, int>> bought = new List<KeyValuePair<string, int>>();
			foreach (Want want in wants)
			{
				int sets = want.Sets;
				if (want.Price > 0)
				{
					sets = Mathf.Min(sets, coins / want.Price);
				}
				if (want.Weight > 0f)
				{
					sets = Mathf.Min(sets, Mathf.FloorToInt(weightRoom / want.Weight));
				}
				if (sets <= 0)
				{
					continue;
				}
				coins -= sets * want.Price;
				weightRoom -= sets * want.Weight;
				bought.Add(new KeyValuePair<string, int>(want.Prefab, sets));
			}
			return(bought);
		}
	}
}
