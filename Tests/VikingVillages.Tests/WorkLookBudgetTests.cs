using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the vikings' looks for work are spread over frames (see WorkLookBudget)
	/// </summary>
	public class WorkLookBudgetTests
	{
		/// <summary>
		/// Checks that the first look in a frame goes ahead, however long the looks before it took
		/// </summary>
		[Fact]
		public void FirstLookAlwaysGoes()
		{
			WorkLookBudget budget = new WorkLookBudget(3d, 1f);
			Assert.True(budget.Allows(1, 0f));
			budget.Spend(1, 50d);
			Assert.True(budget.Allows(2, 0f));
		}

		/// <summary>
		/// Checks that looks go ahead while the frame's looks have taken less than the budget, and wait once they reach it
		/// </summary>
		[Fact]
		public void WaitsOnceTheFrameIsSpent()
		{
			WorkLookBudget budget = new WorkLookBudget(3d, 1f);
			budget.Spend(1, 1d);
			Assert.True(budget.Allows(1, 0f));
			budget.Spend(1, 1.5d);
			Assert.True(budget.Allows(1, 0f));
			budget.Spend(1, 0.5d);
			Assert.False(budget.Allows(1, 0f));
		}

		/// <summary>
		/// Checks that one long look keeps the rest of its frame waiting
		/// </summary>
		[Fact]
		public void LongLookFillsTheFrame()
		{
			WorkLookBudget budget = new WorkLookBudget(3d, 1f);
			budget.Spend(1, 15d);
			Assert.False(budget.Allows(1, 0.5f));
		}

		/// <summary>
		/// Checks that a viking that has waited long enough looks even in a spent frame
		/// </summary>
		[Fact]
		public void LongWaitGoesAnyway()
		{
			WorkLookBudget budget = new WorkLookBudget(3d, 1f);
			budget.Spend(1, 15d);
			Assert.True(budget.Allows(1, 1f));
		}

		/// <summary>
		/// Checks that the count starts afresh each frame
		/// </summary>
		[Fact]
		public void StartsAfreshEachFrame()
		{
			WorkLookBudget budget = new WorkLookBudget(3d, 1f);
			budget.Spend(1, 15d);
			Assert.False(budget.Allows(1, 0f));
			Assert.True(budget.Allows(2, 0f));
			budget.Spend(2, 1d);
			Assert.True(budget.Allows(2, 0f));
		}
	}
}
