using System.Collections.Generic;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a village's coins are added up by what moved them and what for, how that's described for the test log,
	/// and how the coins it holds are set against those noted
	/// </summary>
	public class GoldLedgerBookTests
	{
		/// <summary>
		/// Checks that coins in and out add up by side, with the net between them
		/// </summary>
		[Fact]
		public void TotalsAddUpBySide()
		{
			GoldLedgerBook book = new GoldLedgerBook();
			book.Add(true, "sold to traders", "Ruby", 600);
			book.Add(true, "sold to traders", "Amber", 200);
			book.Add(true, "sold to players", "Wood", 400);
			book.Add(false, "bought from traders", "Bread", 300);
			Assert.Equal(1200, book.Total(true));
			Assert.Equal(300, book.Total(false));
			Assert.Equal(900, book.Net());
		}

		/// <summary>
		/// Checks that nothing is noted for no coins, so a book with only those stays empty
		/// </summary>
		[Fact]
		public void NoCoinsNotesNothing()
		{
			GoldLedgerBook book = new GoldLedgerBook();
			book.Add(true, "sold to traders", "Ruby", 0);
			book.Add(false, "bought from traders", "Bread", -5);
			Assert.True(book.Empty());
		}

		/// <summary>
		/// Checks that the description lists each side's flows most first, each with what it was for, most first
		/// </summary>
		[Fact]
		public void DescriptionListsFlowsMostFirst()
		{
			GoldLedgerBook book = new GoldLedgerBook();
			book.Add(true, "sold to players", "Wood", 400);
			book.Add(true, "sold to traders", "Amber", 200);
			book.Add(true, "sold to traders", "Ruby", 600);
			book.Add(false, "bought from traders", "Bread", 300);
			Assert.Equal("in 1200 - sold to traders 800 (Ruby 600, Amber 200), sold to players 400 (Wood 400); out 300 - bought from traders 300 (Bread 300); net +900", book.Describe());
		}

		/// <summary>
		/// Checks that a side with nothing noted shows as 0, and a flow with nothing more to say shows no details
		/// </summary>
		[Fact]
		public void EmptySideAndPlainFlowRead()
		{
			GoldLedgerBook book = new GoldLedgerBook();
			book.Add(false, "taken by players", "", 50);
			Assert.Equal("in 0; out 50 - taken by players 50; net -50", book.Describe());
		}

		/// <summary>
		/// Checks that only DetailsListed details are named, the rest counted together, with the coins noted with no
		/// detail last
		/// </summary>
		[Fact]
		public void DetailsPastTheListedAreCountedTogether()
		{
			Dictionary<string, int> details = new Dictionary<string, int>();
			for (int i = 1; i <= GoldLedgerBook.DetailsListed + 2; i++)
			{
				details["Item" + i] = i * 10;
			}
			details[""] = 5;
			Assert.Equal(" (Item8 80, Item7 70, Item6 60, Item5 50, Item4 40, Item3 30, 2 more 30, other 5)", GoldLedgerBook.DescribeDetails(details));
		}

		/// <summary>
		/// Checks that the coins held are set against the last count and the noted net, leaving what the noted flows don't
		/// account for
		/// </summary>
		[Fact]
		public void CountSetsTheChangeAgainstTheNoted()
		{
			Assert.Equal("coins now 1500, +900 since the last count, not noted 0", GoldLedgerBook.DescribeCount(900, 600, 1500));
			Assert.Equal("coins now 1000, +400 since the last count, not noted -500", GoldLedgerBook.DescribeCount(900, 600, 1000));
			Assert.Equal("coins now 600, -100 since the last count, not noted +200", GoldLedgerBook.DescribeCount(-300, 700, 600));
		}

		/// <summary>
		/// Checks that the first count and a village not loaded to count say so
		/// </summary>
		[Fact]
		public void FirstAndMissingCountsSaySo()
		{
			Assert.Equal("coins now 1500, the first count", GoldLedgerBook.DescribeCount(900, -1, 1500));
			Assert.Equal("not loaded to count its coins", GoldLedgerBook.DescribeCount(900, 600, -1));
		}

		/// <summary>
		/// Checks that clearing a book forgets what it noted
		/// </summary>
		[Fact]
		public void ClearForgetsEverything()
		{
			GoldLedgerBook book = new GoldLedgerBook();
			book.Add(true, "sold to traders", "Ruby", 600);
			book.Clear();
			Assert.True(book.Empty());
			Assert.Equal(0, book.Net());
		}
	}
}
