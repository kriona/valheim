using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules behind the kri_vv_undo and kri_vv_redo console commands (see UndoHistory) - how long their lists are,
	/// and what they need back of what taking a piece down dropped
	/// </summary>
	internal static class UndoRules
	{
		/// <summary>
		/// How many of the player's last placements and removals can be undone, and how many undone can be redone
		/// </summary>
		internal const int MostSteps = 20;

		/// <summary>
		/// Adds a step to the end of a history, letting go of the oldest once it holds more than MostSteps
		/// </summary>
		/// <typeparam name="T">What a step is</typeparam>
		/// <param name="history">The history, oldest first</param>
		/// <param name="step">The step</param>
		internal static void Push<T>(List<T> history, T step)
		{
			history.Add(step);
			while (history.Count > MostSteps)
			{
				history.RemoveAt(0);
			}
		}

		/// <summary>
		/// Adds to the count of an item, by its prefab
		/// </summary>
		/// <param name="counts">The counts, by prefab</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many more</param>
		internal static void Add(Dictionary<string, int> counts, string prefab, int count)
		{
			if (string.IsNullOrEmpty(prefab) || count <= 0)
			{
				return;
			}
			counts.TryGetValue(prefab, out int had);
			counts[prefab] = had + count;
		}

		/// <summary>
		/// Works out what's missing of what's needed, from what's to be had
		/// </summary>
		/// <param name="needed">How many of each item are needed, by prefab</param>
		/// <param name="available">How many of each can be had, by prefab</param>
		/// <returns>How many of each are missing, leaving out those there are enough of</returns>
		internal static Dictionary<string, int> Shortfall(Dictionary<string, int> needed, Dictionary<string, int> available)
		{
			Dictionary<string, int> missing = new Dictionary<string, int>();
			foreach (KeyValuePair<string, int> need in needed)
			{
				available.TryGetValue(need.Key, out int have);
				if (need.Value > have)
				{
					missing[need.Key] = need.Value - have;
				}
			}
			return(missing);
		}

		/// <summary>
		/// Takes what's still needed of an item from a stack of it, counting it off what's needed
		/// </summary>
		/// <param name="needed">How many of each item are still needed, by prefab, counted down</param>
		/// <param name="prefab">The stack's item</param>
		/// <param name="stack">How many the stack holds</param>
		/// <returns>How many to take from the stack</returns>
		internal static int Take(Dictionary<string, int> needed, string prefab, int stack)
		{
			if (string.IsNullOrEmpty(prefab) || !needed.TryGetValue(prefab, out int need) || need <= 0 || stack <= 0)
			{
				return(0);
			}
			int taken = Mathf.Min(need, stack);
			needed[prefab] = need - taken;
			return(taken);
		}
	}
}
