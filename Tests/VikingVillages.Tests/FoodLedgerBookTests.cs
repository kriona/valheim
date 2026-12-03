using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the test log adds up and describes what a village's food came in from and went out to
	/// </summary>
	public class FoodLedgerBookTests
	{
		/// <summary>
		/// Checks that each kind's flows add up by what moved them, most first, with the net after them
		/// </summary>
		[Fact]
		public void FlowsAddUpMostFirst()
		{
			FoodLedgerBook book = new FoodLedgerBook();
			book.Add(true, true, "gathered", 4);
			book.Add(true, true, "cooked", 5);
			book.Add(true, true, "cooked", 3);
			book.Add(true, false, "eaten", 9);
			book.Add(false, true, "looted", 10);
			book.Add(false, false, "put on to cook", 6);
			Assert.Equal("food +12 (cooked 8, gathered 4), -9 (eaten 9), net +3; raw +10 (looted 10), -6 (put on to cook 6), net +4", book.Describe());
			Assert.Equal(3, book.Net(true));
			Assert.Equal(4, book.Net(false));
		}

		/// <summary>
		/// Checks that a kind with nothing in or out says so, and one that only lost food shows a net below 0
		/// </summary>
		[Fact]
		public void AKindWithNothingSaysSo()
		{
			FoodLedgerBook book = new FoodLedgerBook();
			book.Add(true, false, "packed for quests", 6);
			Assert.Equal("food +0, -6 (packed for quests 6), net -6; raw nothing in or out", book.Describe());
		}

		/// <summary>
		/// Checks that nothing is noted for no amount, and that clearing forgets what was
		/// </summary>
		[Fact]
		public void NothingIsNotedForNoAmount()
		{
			FoodLedgerBook book = new FoodLedgerBook();
			book.Add(true, true, "cooked", 0);
			Assert.True(book.Empty());
			book.Add(true, true, "cooked", 2);
			Assert.False(book.Empty());
			book.Clear();
			Assert.True(book.Empty());
		}

		/// <summary>
		/// Checks that flows of the same amount are told in order of their names
		/// </summary>
		[Fact]
		public void EqualFlowsGoByName()
		{
			FoodLedgerBook book = new FoodLedgerBook();
			book.Add(true, true, "harvested", 2);
			book.Add(true, true, "bought", 2);
			Assert.Equal("food +4 (bought 2, harvested 2), -0, net +4; raw nothing in or out", book.Describe());
		}
	}
}
