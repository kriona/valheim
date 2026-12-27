namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules for when a living viking may start its next attack
	/// </summary>
	public class SwingRulesTests
	{
		/// <summary>
		/// Checks that an attack waits for its animation until it begins or the attack is over, but not past
		/// AnimationWaitMost
		/// </summary>
		/// <param name="done">Whether the attack is over</param>
		/// <param name="begun">Whether its animation has begun</param>
		/// <param name="since">How long ago it started, in seconds</param>
		/// <param name="expected">Whether it waits</param>
		[Theory]
		[InlineData(false, false, 0f, true)]
		[InlineData(false, false, 0.25f, true)]
		[InlineData(false, false, 0.54f, true)]
		[InlineData(false, false, SwingRules.AnimationWaitMost, false)]
		[InlineData(false, false, 5f, false)]
		[InlineData(false, true, 0.1f, false)]
		[InlineData(true, false, 0.1f, false)]
		public void WaitsForTheAnimationToBegin(bool done, bool begun, float since, bool expected)
		{
			Assert.Equal(expected, SwingRules.AwaitsAnimation(done, begun, since));
		}
	}
}
