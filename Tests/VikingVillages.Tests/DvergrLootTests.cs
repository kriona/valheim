using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a dvergr viking takes gear lying on the ground
	/// </summary>
	public class DvergrLootTests
	{
		/// <summary>
		/// Checks that what a kill dropped is taken once it has settled, and what a player dropped only after a while longer
		/// </summary>
		/// <param name="lain">How long it has lain, in seconds</param>
		/// <param name="fromPlayer">Whether a player dropped it</param>
		/// <param name="expected">Whether it's taken</param>
		[Theory]
		[InlineData(1f, false, false)]
		[InlineData(2f, false, true)]
		[InlineData(2f, true, false)]
		[InlineData(29f, true, false)]
		[InlineData(30f, true, true)]
		public void LeavesPlayersDropsAWhileLonger(float lain, bool fromPlayer, bool expected)
		{
			Assert.Equal(expected, DvergrLife.Settled(lain, fromPlayer));
		}
	}
}
