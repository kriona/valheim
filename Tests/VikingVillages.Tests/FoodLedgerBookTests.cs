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

		/// <summary>
		/// Checks that a village whose own work brings in at least what it uses up is self-sustaining, with what it
		/// bought, what else came in and what else went out set apart
		/// </summary>
		[Fact]
		public void OwnWorkCoveringUseIsSelfSustaining()
		{
			FoodLedgerBook book = new FoodLedgerBook();
			book.Add(true, true, "cooked", 20);
			book.Add(true, true, "made into meals", 10);
			book.Add(true, true, "put in by players", 2);
			book.Add(true, false, "eaten", 25);
			book.Add(true, false, "packed for quests", 3);
			book.Add(true, false, "sold to players", 4);
			book.Add(false, true, "picked up from kills", 12);
			book.Add(false, false, "put on to cook", 12);
			Assert.Equal("self-sustaining", book.Verdict());
			Assert.Equal("food made 30, bought 0, other in 2, used 28, other out 4, own net +2; raw made 12, bought 0, other in 0, used 12, other out 0, own net 0 - self-sustaining", book.DescribeSustain());
		}

		/// <summary>
		/// Checks that a village whose own work falls short is kept up by buying when what it bought makes up the rest,
		/// and drawing down its stores of whichever kind it doesn't
		/// </summary>
		[Fact]
		public void ShortfallIsBoughtOrDrawnDown()
		{
			FoodLedgerBook bought = new FoodLedgerBook();
			bought.Add(true, true, "cooked", 10);
			bought.Add(true, true, "bought from the Dvergr envoy", 6);
			bought.Add(true, false, "eaten", 15);
			Assert.Equal("kept up by buying", bought.Verdict());
			FoodLedgerBook drawn = new FoodLedgerBook();
			drawn.Add(true, true, "cooked", 10);
			drawn.Add(true, false, "eaten", 15);
			drawn.Add(false, false, "put on to cook", 10);
			Assert.Equal("drawing down its food and raw food", drawn.Verdict());
			FoodLedgerBook raw = new FoodLedgerBook();
			raw.Add(true, true, "cooked", 10);
			raw.Add(true, false, "eaten", 10);
			raw.Add(false, true, "harvested", 4);
			raw.Add(false, false, "put on to cook", 10);
			Assert.Equal("drawing down its raw food", raw.Verdict());
		}

		/// <summary>
		/// Checks that a city viking eating its own food counts as used up, so a city whose fields fill its chests with
		/// raw onions while its meals run down is drawing down its food
		/// </summary>
		[Fact]
		public void OwnFoodEatenIsUsedUp()
		{
			FoodLedgerBook book = new FoodLedgerBook();
			book.Add(true, true, "cooked", 18);
			book.Add(true, true, "made into meals", 2);
			book.Add(true, false, "eaten", 80);
			book.Add(true, false, "eaten from own food", 183);
			book.Add(false, true, "harvested", 456);
			book.Add(false, false, "used in meals", 30);
			Assert.Equal("drawing down its food", book.Verdict());
			Assert.Equal("food made 20, bought 0, other in 0, used 263, other out 0, own net -243; raw made 456, bought 0, other in 0, used 30, other out 0, own net +426 - drawing down its food", book.DescribeSustain());
		}

		/// <summary>
		/// Checks that a village whose vikings went without meals is never judged self-sustaining or kept up by buying,
		/// while one drawing down its stores is still judged by what fell short
		/// </summary>
		/// <param name="food">The food its own work brought in less what it used up</param>
		/// <param name="raw">The raw food its own work brought in less what it used up</param>
		/// <param name="foodBought">The food with what it bought, less what it used up</param>
		/// <param name="rawBought">The raw food with what it bought, less what it used up</param>
		/// <param name="goneWithout">How many meals its vikings went without</param>
		/// <param name="expected">The verdict</param>
		[Theory]
		[InlineData(2, 5, 2, 5, 0, "self-sustaining")]
		[InlineData(2, 5, 2, 5, 12, "going without meals")]
		[InlineData(0, 0, 0, 0, 1, "going without meals")]
		[InlineData(-3, 5, 4, 5, 0, "kept up by buying")]
		[InlineData(-3, 5, 4, 5, 7, "going without meals")]
		[InlineData(-3, 5, -1, 5, 7, "drawing down its food")]
		[InlineData(-3, -2, -1, -2, 7, "drawing down its food and raw food")]
		public void GoingWithoutIsNeverSelfSustaining(int food, int raw, int foodBought, int rawBought, int goneWithout, string expected)
		{
			Assert.Equal(expected, FoodLedgerBook.Judge(food, raw, foodBought, rawBought, goneWithout));
		}

		/// <summary>
		/// Checks that the meals gone without add up on the book, show in its verdict, and are forgotten with the rest
		/// </summary>
		[Fact]
		public void MealsGoneWithoutAddUpAndClear()
		{
			FoodLedgerBook book = new FoodLedgerBook();
			book.Add(true, true, "cooked", 10);
			book.Add(true, false, "eaten", 4);
			book.AddGoneWithout(2);
			book.AddGoneWithout(0);
			book.AddGoneWithout(3);
			Assert.Equal(5, book.GoneWithout);
			Assert.Equal("going without meals", book.Verdict());
			book.Clear();
			Assert.Equal(0, book.GoneWithout);
			Assert.True(book.Empty());
			book.AddGoneWithout(1);
			Assert.False(book.Empty());
		}
	}
}
