using Xunit;

namespace KrionaDevTools.Tests
{
	/// <summary>
	/// Tests which objects PlanBuild is let select as petrified gammeltrolls and gold veins
	/// </summary>
	public class PetrifiedPiecesTests
	{
		/// <summary>
		/// Checks that the trolls, their parts and the gold veins count, and a living troll and other rocks don't
		/// </summary>
		/// <param name="prefab">The prefab's name</param>
		/// <param name="expected">Whether it counts</param>
		[Theory]
		[InlineData("TrollFrost_Dead", true)]
		[InlineData("TrollFrost_Frac", true)]
		[InlineData("TrollFrost_Frac_legs", true)]
		[InlineData("TrollFrost_Frac_arm", true)]
		[InlineData("goldvein", true)]
		[InlineData("goldvein_frac", true)]
		[InlineData("TrollFrost", false)]
		[InlineData("rock4_copper_frac", false)]
		public void KnowsThePetrifiedPrefabs(string prefab, bool expected)
		{
			Assert.Equal(expected, PetrifiedPieces.IsPetrified(prefab.GetStableHashCode()));
		}
	}
}
