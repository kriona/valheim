using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules behind the kri_vv_undo command - how long its history is, and what it needs back of what taking a
	/// piece down dropped
	/// </summary>
	public class UndoRulesTests
	{
		/// <summary>
		/// Checks that the history keeps only the newest steps, letting go of the oldest first
		/// </summary>
		[Fact]
		public void KeepsTheNewestSteps()
		{
			List<int> history = new List<int>();
			for (int step = 1; step <= UndoRules.MostSteps + 5; step++)
			{
				UndoRules.Push(history, step);
			}
			Assert.Equal(UndoRules.MostSteps, history.Count);
			Assert.Equal(6, history[0]);
			Assert.Equal(UndoRules.MostSteps + 5, history[history.Count - 1]);
		}

		/// <summary>
		/// Checks that counts add up by item, leaving out no item and nothing at all
		/// </summary>
		[Fact]
		public void AddsUpByItem()
		{
			Dictionary<string, int> counts = new Dictionary<string, int>();
			UndoRules.Add(counts, "Wood", 2);
			UndoRules.Add(counts, "Wood", 3);
			UndoRules.Add(counts, "Stone", 0);
			UndoRules.Add(counts, null, 4);
			UndoRules.Add(counts, "", 4);
			Assert.Single(counts);
			Assert.Equal(5, counts["Wood"]);
		}

		/// <summary>
		/// Checks that what's missing leaves out the items there are enough of, and counts the ones not there at all
		/// </summary>
		[Fact]
		public void FindsWhatsMissing()
		{
			Dictionary<string, int> needed = new Dictionary<string, int> { { "Wood", 4 }, { "BronzeNail", 6 }, { "Resin", 2 } };
			Dictionary<string, int> available = new Dictionary<string, int> { { "Wood", 10 }, { "BronzeNail", 4 } };
			Dictionary<string, int> missing = UndoRules.Shortfall(needed, available);
			Assert.Equal(2, missing.Count);
			Assert.Equal(2, missing["BronzeNail"]);
			Assert.Equal(2, missing["Resin"]);
		}

		/// <summary>
		/// Checks that stacks are taken from until what's needed is had, and none past it
		/// </summary>
		[Fact]
		public void TakesOnlyWhatsNeeded()
		{
			Dictionary<string, int> needed = new Dictionary<string, int> { { "Wood", 7 } };
			Assert.Equal(5, UndoRules.Take(needed, "Wood", 5));
			Assert.Equal(2, UndoRules.Take(needed, "Wood", 50));
			Assert.Equal(0, UndoRules.Take(needed, "Wood", 50));
			Assert.Equal(0, UndoRules.Take(needed, "Stone", 50));
			Assert.Equal(0, needed["Wood"]);
		}
	}
}
