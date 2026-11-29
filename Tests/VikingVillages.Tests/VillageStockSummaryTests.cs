using System.Collections.Generic;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the list of a village's stock shown beside its window with Chest Peek installed
	/// </summary>
	public class VillageStockSummaryTests
	{
		/// <summary>
		/// Measures a column as 10 units wide for each character of its longest line, for laying columns out without the
		/// game's text
		/// </summary>
		/// <param name="lines">The column's lines</param>
		/// <returns>Its width</returns>
		private static float WidthOf(List<string> lines)
		{
			int longest = 0;
			foreach (string line in lines)
			{
				longest = System.Math.Max(longest, line.Length);
			}
			return(longest * 10f);
		}

		/// <summary>
		/// Checks that the list has a line per item with its total, sorted by name whatever its case
		/// </summary>
		[Fact]
		public void ListsTotalsByName()
		{
			Dictionary<string, int> totals = new Dictionary<string, int> { { "Wood", 120 }, { "stone", 40 }, { "Flint", 40 }, { "Resin", 5 } };
			List<string> expected = new List<string> { "Flint <color=orange>x40</color>", "Resin <color=orange>x5</color>", "stone <color=orange>x40</color>", "Wood <color=orange>x120</color>" };
			Assert.Equal(expected, VillageStockSummary.Entries(totals));
			Assert.Empty(VillageStockSummary.Entries(new Dictionary<string, int>()));
		}

		/// <summary>
		/// Checks that the lines fill a column to its rows, then go on in the next column
		/// </summary>
		[Fact]
		public void FillsColumnsInTurn()
		{
			List<string> lines = new List<string> { "a", "b", "c", "d", "e" };
			List<List<string>> laid = VillageStockSummary.Arrange(lines, 2, WidthOf, 1000f, 5f);
			Assert.Equal(3, laid.Count);
			Assert.Equal(new List<string> { "a", "b" }, laid[0]);
			Assert.Equal(new List<string> { "c", "d" }, laid[1]);
			Assert.Equal(new List<string> { "e" }, laid[2]);
			Assert.Single(VillageStockSummary.Arrange(lines, 10, WidthOf, 1000f, 5f));
		}

		/// <summary>
		/// Checks that once there's no room for another column, the last line says how many more items there are
		/// </summary>
		[Fact]
		public void SaysHowManyMoreOnlyWhenOutOfRoom()
		{
			List<string> lines = new List<string> { "a", "b", "c", "d", "e", "f", "g" };
			// Each column is 10 wide with a gap of 5, so two fit in 25 and a third doesn't
			List<List<string>> laid = VillageStockSummary.Arrange(lines, 2, WidthOf, 25f, 5f);
			Assert.Equal(2, laid.Count);
			Assert.Equal(new List<string> { "a", "b" }, laid[0]);
			Assert.Equal(new List<string> { "c", VillageStockSummary.MoreLine(4) }, laid[1]);
			Assert.DoesNotContain(VillageStockSummary.Arrange(lines, 2, WidthOf, 1000f, 5f), (List<string> column) => column.Contains(VillageStockSummary.MoreLine(4)));
		}

		/// <summary>
		/// Checks that the first column is kept even when it's wider than the room, and a column holds at least a line
		/// </summary>
		[Fact]
		public void KeepsTheFirstColumn()
		{
			List<string> lines = new List<string> { "a", "b", "c" };
			List<List<string>> laid = VillageStockSummary.Arrange(lines, 0, WidthOf, 1f, 5f);
			Assert.Single(laid);
			Assert.Equal(new List<string> { VillageStockSummary.MoreLine(3) }, laid[0]);
		}
	}
}
