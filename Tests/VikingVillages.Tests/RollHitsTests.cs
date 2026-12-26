using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests keeping track of the attacks finding what they hit
	/// </summary>
	public class RollHitsTests
	{
		/// <summary>
		/// Checks that an attack started inside another is followed until it's done, then the first again
		/// </summary>
		[Fact]
		public void OneAttackCanStartAnother()
		{
			Assert.False(RollHits.Finding(out Character _, out bool _));
			RollHits.Begin(null, false);
			RollHits.Begin(null, true);
			Assert.True(RollHits.Finding(out Character _, out bool shot));
			Assert.True(shot);
			RollHits.End();
			Assert.True(RollHits.Finding(out Character _, out shot));
			Assert.False(shot);
			RollHits.End();
			RollHits.End();
			Assert.False(RollHits.Finding(out Character _, out bool _));
		}
	}
}
