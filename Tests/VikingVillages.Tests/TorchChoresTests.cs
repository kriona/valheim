namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how much fuel the vikings fill a fire with from the chests with Torch Chores, and how often
	/// </summary>
	public class TorchChoresTests
	{
		/// <summary>
		/// Checks that only whole pieces that fit are counted, so none is lost to the game capping the fuel
		/// </summary>
		[Fact]
		public void SpaceCountsWholePiecesThatFit()
		{
			Assert.Equal(10, TorchChores.Space(0f, 10f));
			Assert.Equal(5, TorchChores.Space(4.5f, 10f));
			Assert.Equal(1, TorchChores.Space(9f, 10f));
			Assert.Equal(0, TorchChores.Space(9.5f, 10f));
			Assert.Equal(0, TorchChores.Space(10f, 10f));
		}

		/// <summary>
		/// Checks that a fire holding more than it should, or less than nothing, never takes too much or a negative amount
		/// </summary>
		[Fact]
		public void SpaceNeverGoesNegativeOrPastMax()
		{
			Assert.Equal(0, TorchChores.Space(12f, 10f));
			Assert.Equal(10, TorchChores.Space(-3f, 10f));
		}

		/// <summary>
		/// Checks that an interval shorter than Torch Chores allows is raised to its shortest
		/// </summary>
		[Fact]
		public void IntervalKeepsToShortestAllowed()
		{
			Assert.Equal(TorchChores.MinInterval, TorchChores.IntervalOf(0f));
			Assert.Equal(TorchChores.MinInterval, TorchChores.IntervalOf(-5f));
			Assert.Equal(30f, TorchChores.IntervalOf(30f));
		}
	}
}
